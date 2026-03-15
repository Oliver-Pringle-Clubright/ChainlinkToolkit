using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;
using Nethereum.Signer;

namespace ChainlinkToolkit.Blockchain.Wallet;

/// <summary>
/// Manages wallet key encryption/decryption using AES-256-CBC with PBKDF2 key derivation.
/// Uses DPAPI on Windows for additional master key protection.
/// </summary>
public sealed class SecureWalletManager : IDisposable
{
    private const int Pbkdf2Iterations = 100_000;
    private const int KeySizeBytes = 32; // AES-256
    private const int IvSizeBytes = 16;  // AES block size
    private const int SaltSizeBytes = 32;

    private readonly ILogger<SecureWalletManager> _logger;
    private bool _disposed;

    public SecureWalletManager(ILogger<SecureWalletManager> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Generates a new Ethereum wallet (address + private key) using Nethereum's EthECKey.
    /// </summary>
    public (string Address, string PrivateKey) GenerateNewWallet()
    {
        ThrowIfDisposed();

        var ecKey = EthECKey.GenerateKey();
        var privateKey = ecKey.GetPrivateKey();
        var address = ecKey.GetPublicAddress();

        _logger.LogInformation("Generated new wallet with address {Address}", address);
        return (address, privateKey);
    }

    /// <summary>
    /// Encrypts a private key using AES-256-CBC with a password-derived key (PBKDF2).
    /// Returns a base64-encoded string containing salt + IV + ciphertext.
    /// On Windows, the result is further protected with DPAPI (CurrentUser scope).
    /// </summary>
    public string EncryptPrivateKey(string privateKey, string password)
    {
        ThrowIfDisposed();
        ArgumentException.ThrowIfNullOrWhiteSpace(privateKey);
        ArgumentException.ThrowIfNullOrWhiteSpace(password);

        var salt = RandomNumberGenerator.GetBytes(SaltSizeBytes);
        var derivedKey = DeriveKey(password, salt);
        var iv = RandomNumberGenerator.GetBytes(IvSizeBytes);

        byte[] encrypted;
        using (var aes = Aes.Create())
        {
            aes.KeySize = 256;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;
            aes.Key = derivedKey;
            aes.IV = iv;

            using var encryptor = aes.CreateEncryptor();
            var plainBytes = Encoding.UTF8.GetBytes(privateKey);
            encrypted = encryptor.TransformFinalBlock(plainBytes, 0, plainBytes.Length);

            // Clear sensitive data from memory
            CryptographicOperations.ZeroMemory(plainBytes);
        }

        CryptographicOperations.ZeroMemory(derivedKey);

        // Combine: salt (32) + IV (16) + ciphertext
        var combined = new byte[SaltSizeBytes + IvSizeBytes + encrypted.Length];
        Buffer.BlockCopy(salt, 0, combined, 0, SaltSizeBytes);
        Buffer.BlockCopy(iv, 0, combined, SaltSizeBytes, IvSizeBytes);
        Buffer.BlockCopy(encrypted, 0, combined, SaltSizeBytes + IvSizeBytes, encrypted.Length);

        // Apply DPAPI protection on Windows
        byte[] protectedData;
        if (OperatingSystem.IsWindows())
        {
            protectedData = ProtectedData.Protect(combined, null, DataProtectionScope.CurrentUser);
        }
        else
        {
            protectedData = combined;
        }

        CryptographicOperations.ZeroMemory(combined);

        _logger.LogDebug("Private key encrypted successfully");
        return Convert.ToBase64String(protectedData);
    }

    /// <summary>
    /// Decrypts a previously encrypted private key using the same password.
    /// </summary>
    public string DecryptPrivateKey(string encryptedKey, string password)
    {
        ThrowIfDisposed();
        ArgumentException.ThrowIfNullOrWhiteSpace(encryptedKey);
        ArgumentException.ThrowIfNullOrWhiteSpace(password);

        var protectedData = Convert.FromBase64String(encryptedKey);

        // Remove DPAPI protection on Windows
        byte[] combined;
        if (OperatingSystem.IsWindows())
        {
            combined = ProtectedData.Unprotect(protectedData, null, DataProtectionScope.CurrentUser);
        }
        else
        {
            combined = protectedData;
        }

        if (combined.Length < SaltSizeBytes + IvSizeBytes + 1)
        {
            throw new CryptographicException("Invalid encrypted key data: too short.");
        }

        // Extract salt, IV, and ciphertext
        var salt = new byte[SaltSizeBytes];
        var iv = new byte[IvSizeBytes];
        var ciphertext = new byte[combined.Length - SaltSizeBytes - IvSizeBytes];

        Buffer.BlockCopy(combined, 0, salt, 0, SaltSizeBytes);
        Buffer.BlockCopy(combined, SaltSizeBytes, iv, 0, IvSizeBytes);
        Buffer.BlockCopy(combined, SaltSizeBytes + IvSizeBytes, ciphertext, 0, ciphertext.Length);

        CryptographicOperations.ZeroMemory(combined);

        var derivedKey = DeriveKey(password, salt);

        byte[] decrypted;
        using (var aes = Aes.Create())
        {
            aes.KeySize = 256;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;
            aes.Key = derivedKey;
            aes.IV = iv;

            using var decryptor = aes.CreateDecryptor();
            decrypted = decryptor.TransformFinalBlock(ciphertext, 0, ciphertext.Length);
        }

        CryptographicOperations.ZeroMemory(derivedKey);

        var privateKey = Encoding.UTF8.GetString(decrypted);
        CryptographicOperations.ZeroMemory(decrypted);

        _logger.LogDebug("Private key decrypted successfully");
        return privateKey;
    }

    private static byte[] DeriveKey(string password, byte[] salt)
    {
        using var pbkdf2 = new Rfc2898DeriveBytes(
            password,
            salt,
            Pbkdf2Iterations,
            HashAlgorithmName.SHA256);
        return pbkdf2.GetBytes(KeySizeBytes);
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _disposed = true;
            _logger.LogDebug("SecureWalletManager disposed");
        }
    }
}
