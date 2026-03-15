using System.Text.Json;
using ChainlinkToolkit.Core.Configuration;
using ChainlinkToolkit.Data.Repositories;

namespace ChainlinkToolkit.Data;

/// <summary>
/// Seeds the database with default Chainlink network configurations on first run.
/// Includes mainnet and testnet entries for Ethereum, Polygon, Avalanche, Arbitrum, Base, Optimism, and BSC.
/// </summary>
public static class NetworkSeeder
{
    public static async Task SeedDefaultNetworksAsync(NetworkRepository repo)
    {
        var existing = await repo.GetAllAsync();
        if (existing.Count > 0) return; // Already seeded

        var networks = GetDefaultNetworks();
        foreach (var net in networks)
        {
            await repo.UpsertAsync(net.Name, net.ChainId, net.RpcUrl, JsonSerializer.Serialize(net), true);
        }
    }

    /// <summary>
    /// Loads all enabled networks from the database into ToolkitSettings.Networks
    /// so that EthereumClientManager and services can find them at runtime.
    /// </summary>
    public static async Task HydrateSettingsFromDatabaseAsync(NetworkRepository repo, ToolkitSettings settings)
    {
        var rows = await repo.GetAllAsync();
        settings.Networks.Clear();

        foreach (var row in rows.Where(r => r.IsEnabled))
        {
            if (row.ConfigJson is not null)
            {
                var config = JsonSerializer.Deserialize<NetworkConfig>(row.ConfigJson);
                if (config is not null)
                {
                    // Ensure RpcUrl from the DB row takes precedence (user may have edited it)
                    config.RpcUrl = row.RpcUrl;
                    settings.Networks[row.Name] = config;
                }
            }
        }
    }

    private static List<NetworkConfig> GetDefaultNetworks() => new()
    {
        // ── Testnets ──────────────────────────────────────────────────────

        new()
        {
            Name = "Ethereum Sepolia", ChainId = 11155111, IsTestnet = true,
            RpcUrl = "https://ethereum-sepolia-rpc.publicnode.com",
            ExplorerUrl = "https://sepolia.etherscan.io",
            BlockExplorerApiUrl = "https://api-sepolia.etherscan.io/api",
            CcipChainSelector = 16015286601757825753,
            LinkTokenAddress = "0x779877A7B0D9E8603169DdbD7836e478b4624789",
            VrfCoordinatorAddress = "0x9DdfaCa8183c41ad55329BdeeD9F6A8d53168B1B",
            CcipRouterAddress = "0x0BF3dE8c5D3e8A2B34D2BEeB17ABfCeBaf363A59",
            FunctionsRouterAddress = "0xb83E47C2bC239B3bf370bc41e1459A34b41238D0",
            FunctionsDonId = "fun-ethereum-sepolia-1",
            AutomationRegistryAddress = "0x86EFBD0b6736Bed994962f9797049422A3A8E8Ad",
            PriceFeeds = new()
            {
                ["ETH/USD"] = "0x694AA1769357215DE4FAC081bf1f309aDC325306",
                ["BTC/USD"] = "0x1b44F3514812d835EB1BDB0acB33d3fA3351Ee43",
                ["LINK/USD"] = "0xc59E3633BAAC79493d908e63626716e204A45EdF"
            },
            Tokens = new()
            {
                ["LINK"] = "0x779877A7B0D9E8603169DdbD7836e478b4624789",
                ["WETH"] = "0x7b79995e5f793A07Bc00c21412e50Ecae098E7f9"
            }
        },
        new()
        {
            Name = "Polygon Amoy", ChainId = 80002, IsTestnet = true,
            RpcUrl = "https://rpc-amoy.polygon.technology",
            ExplorerUrl = "https://amoy.polygonscan.com",
            BlockExplorerApiUrl = "https://api-amoy.polygonscan.com/api",
            NativeCurrencySymbol = "MATIC",
            NativeCurrencyName = "MATIC",
            CcipChainSelector = 16281711391670634445,
            LinkTokenAddress = "0x0Fd9e8d3aF1aaee056EB9e802c3A762a667b1904",
            VrfCoordinatorAddress = "0x343300b5d84D444B2ADc9116FEF1bED02BE49Cf2",
            CcipRouterAddress = "0x9C32fCB86BF0f4a1A8921a9Fe46de3198bb884B2",
            FunctionsRouterAddress = "0xC22a79eBA640940ABB6dF0f7982cc119578E11De",
            FunctionsDonId = "fun-polygon-amoy-1",
            PriceFeeds = new()
            {
                ["MATIC/USD"] = "0xd0D5e3DB44DE05E9F294BB0a3bEEaF030DE24Ada"
            },
            Tokens = new()
            {
                ["LINK"] = "0x0Fd9e8d3aF1aaee056EB9e802c3A762a667b1904"
            }
        },
        new()
        {
            Name = "Avalanche Fuji", ChainId = 43113, IsTestnet = true,
            RpcUrl = "https://api.avax-test.network/ext/bc/C/rpc",
            ExplorerUrl = "https://testnet.snowtrace.io",
            BlockExplorerApiUrl = "https://api-testnet.snowtrace.io/api",
            NativeCurrencySymbol = "AVAX",
            NativeCurrencyName = "AVAX",
            CcipChainSelector = 14767482510784806043,
            LinkTokenAddress = "0x0b9d5D9136855f6FEc3c0993feE6E9CE8a297846",
            CcipRouterAddress = "0xF694E193200268f9a4868e4Aa017A0118C9a8177",
            VrfCoordinatorAddress = "0x5C210eF41CD1a72de73bF76eC39637bB0d3d7BEE",
            FunctionsRouterAddress = "0xA9d587a00A31A52Ed70D6026794a8FC5E2F5dCb0",
            FunctionsDonId = "fun-avalanche-fuji-1",
            PriceFeeds = new()
            {
                ["AVAX/USD"] = "0x5498BB86BC934c8D34FDA08E81D444153d0D06aD"
            },
            Tokens = new()
            {
                ["LINK"] = "0x0b9d5D9136855f6FEc3c0993feE6E9CE8a297846"
            }
        },
        new()
        {
            Name = "Arbitrum Sepolia", ChainId = 421614, IsTestnet = true,
            RpcUrl = "https://sepolia-rollup.arbitrum.io/rpc",
            ExplorerUrl = "https://sepolia.arbiscan.io",
            BlockExplorerApiUrl = "https://api-sepolia.arbiscan.io/api",
            CcipChainSelector = 3478487238524512106,
            LinkTokenAddress = "0xb1D4538B4571d411F07960EF2838Ce337FE1E80E",
            VrfCoordinatorAddress = "0x5CE8D5A2BC84beb22a398CCA51996F7930313D61",
            CcipRouterAddress = "0x2a9C5afB0d0e4BAb2BCdaE109EC4b0c4Be15a165",
            FunctionsRouterAddress = "0x234a5fb5Bd614a7AA2FfAB244D603abFA0Ac5C5C",
            FunctionsDonId = "fun-arbitrum-sepolia-1",
            PriceFeeds = new()
            {
                ["ETH/USD"] = "0xd30e2101a97dcbAeBCBC04F14C3f624E67A35165"
            },
            Tokens = new()
            {
                ["LINK"] = "0xb1D4538B4571d411F07960EF2838Ce337FE1E80E"
            }
        },
        new()
        {
            Name = "Base Sepolia", ChainId = 84532, IsTestnet = true,
            RpcUrl = "https://sepolia.base.org",
            ExplorerUrl = "https://sepolia.basescan.org",
            BlockExplorerApiUrl = "https://api-sepolia.basescan.org/api",
            CcipChainSelector = 10344971235874465080,
            LinkTokenAddress = "0xE4aB69C077896252FAFBD49EFD26B5D171A32410",
            VrfCoordinatorAddress = "0x5C210eF41CD1a72de73bF76eC39637bB0d3d7BEE",
            CcipRouterAddress = "0xD3b06cEbF099CE7DA4AcCf578aaebFDBd6e88a93",
            FunctionsRouterAddress = "0xf9B8fc078197181C841c296C876945aaa425B278",
            FunctionsDonId = "fun-base-sepolia-1",
            PriceFeeds = new()
            {
                ["ETH/USD"] = "0x4aDC67696bA383F43DD60A9e78F2C97Fbbfc7cb1"
            },
            Tokens = new()
            {
                ["LINK"] = "0xE4aB69C077896252FAFBD49EFD26B5D171A32410"
            }
        },
        new()
        {
            Name = "Optimism Sepolia", ChainId = 11155420, IsTestnet = true,
            RpcUrl = "https://sepolia.optimism.io",
            ExplorerUrl = "https://sepolia-optimism.etherscan.io",
            BlockExplorerApiUrl = "https://api-sepolia-optimistic.etherscan.io/api",
            CcipChainSelector = 5224473277236331295,
            LinkTokenAddress = "0xE4aB69C077896252FAFBD49EFD26B5D171A32410",
            VrfCoordinatorAddress = "0x02667f44a6a44E4BDddCF80e724512Ad3426B17d",
            CcipRouterAddress = "0x114A20A10b43D4115e5aeef7345a1A71d2a60C57",
            FunctionsRouterAddress = "0xC17094E3A1348E5C7544D4fF8A36c28f2C6AAE28",
            FunctionsDonId = "fun-optimism-sepolia-1",
            PriceFeeds = new()
            {
                ["ETH/USD"] = "0x61Ec26aA57019C486B10502285c5A3D4A4750AD7"
            },
            Tokens = new()
            {
                ["LINK"] = "0xE4aB69C077896252FAFBD49EFD26B5D171A32410"
            }
        },

        new()
        {
            Name = "BSC Testnet", ChainId = 97, IsTestnet = true,
            RpcUrl = "https://data-seed-prebsc-1-s1.bnbchain.org:8545",
            ExplorerUrl = "https://testnet.bscscan.com",
            BlockExplorerApiUrl = "https://api-testnet.bscscan.com/api",
            NativeCurrencySymbol = "BNB",
            NativeCurrencyName = "BNB",
            CcipChainSelector = 13264668187771770619,
            LinkTokenAddress = "0x84b9B910527Ad5C03A9Ca831909E21e236EA7b06",
            VrfCoordinatorAddress = "0xDA3b641D438362C440Ac5458c57e00a712b66700",
            PriceFeeds = new()
            {
                ["BNB/USD"] = "0x2514895c72f50D8bd4B4F9b1110F0D6bD2c97526"
            },
            Tokens = new()
            {
                ["LINK"] = "0x84b9B910527Ad5C03A9Ca831909E21e236EA7b06"
            }
        },

        // ── Mainnets ──────────────────────────────────────────────────────

        new()
        {
            Name = "Ethereum", ChainId = 1, IsTestnet = false,
            RpcUrl = "https://eth.llamarpc.com",
            ExplorerUrl = "https://etherscan.io",
            BlockExplorerApiUrl = "https://api.etherscan.io/api",
            CcipChainSelector = 5009297550715157269,
            LinkTokenAddress = "0x514910771AF9Ca656af840dff83E8264EcF986CA",
            VrfCoordinatorAddress = "0xD7f86b4b8Cae7D942340FF628F82735b7a20893a",
            CcipRouterAddress = "0x80226fc0Ee2b096224EeAc085Bb9a8cba1146f7D",
            FunctionsRouterAddress = "0x65Dcc24F8ff9e51F10DCc7Ed1e4e2A61e6E14bd6",
            FunctionsDonId = "fun-ethereum-mainnet-1",
            AutomationRegistryAddress = "0x6593c7De001fC8542bB1703532EE1E5aA0D458fD",
            PriceFeeds = new()
            {
                ["ETH/USD"] = "0x5f4eC3Df9cbd43714FE2740f5E3616155c5b8419",
                ["BTC/USD"] = "0xF4030086522a5bEEa4988F8cA5B36dbC97BeE88c",
                ["LINK/USD"] = "0x2c1d072e956AFFC0D435Cb7AC38EF18d24d9127c",
                ["USDC/USD"] = "0x8fFfFfd4AfB6115b954Bd326cbe7B4BA576818f6"
            },
            Tokens = new()
            {
                ["LINK"] = "0x514910771AF9Ca656af840dff83E8264EcF986CA",
                ["WETH"] = "0xC02aaA39b223FE8D0A0e5C4F27eAD9083C756Cc2",
                ["USDC"] = "0xA0b86991c6218b36c1d19D4a2e9Eb0cE3606eB48"
            }
        },
        new()
        {
            Name = "Polygon", ChainId = 137, IsTestnet = false,
            RpcUrl = "https://polygon-rpc.com",
            ExplorerUrl = "https://polygonscan.com",
            BlockExplorerApiUrl = "https://api.polygonscan.com/api",
            NativeCurrencySymbol = "MATIC",
            NativeCurrencyName = "MATIC",
            CcipChainSelector = 4051577828743386545,
            LinkTokenAddress = "0xb0897686c545045aFc77CF20eC7A532E3120E0F1",
            VrfCoordinatorAddress = "0xec0Ed46f36576541C75739E915ADbCb3DE24bD77",
            CcipRouterAddress = "0x849c5ED5a80F5B408Dd4969b78c2C8fdf0565Bfe",
            FunctionsRouterAddress = "0xdc2AAF042Aeff2E68B3e8E33F19e4B9fA7C73F10",
            FunctionsDonId = "fun-polygon-mainnet-1",
            PriceFeeds = new()
            {
                ["MATIC/USD"] = "0xAB594600376Ec9fD91F8e8dC1237C684545d1AeF",
                ["ETH/USD"] = "0xF9680D99D6C9589e2a93a78A04A279e509205945"
            },
            Tokens = new()
            {
                ["LINK"] = "0xb0897686c545045aFc77CF20eC7A532E3120E0F1"
            }
        },
        new()
        {
            Name = "Avalanche", ChainId = 43114, IsTestnet = false,
            RpcUrl = "https://api.avax.network/ext/bc/C/rpc",
            ExplorerUrl = "https://snowtrace.io",
            BlockExplorerApiUrl = "https://api.snowtrace.io/api",
            NativeCurrencySymbol = "AVAX",
            NativeCurrencyName = "AVAX",
            CcipChainSelector = 6433500567565415381,
            LinkTokenAddress = "0x5947BB275c521040051D82396192181b413227A3",
            CcipRouterAddress = "0xF4c7E640EdA248ef95972845a62bdC74237805dB",
            VrfCoordinatorAddress = "0xE40895D055bccd2053dD0638C9695E326152b1A4",
            FunctionsRouterAddress = "0x9f82a6A0758517FD0AfA463820F586999AF314a0",
            FunctionsDonId = "fun-avalanche-mainnet-1",
            PriceFeeds = new()
            {
                ["AVAX/USD"] = "0x0A77230d17318075983913bC2145DB16C7366156"
            },
            Tokens = new()
            {
                ["LINK"] = "0x5947BB275c521040051D82396192181b413227A3"
            }
        },
        new()
        {
            Name = "Arbitrum One", ChainId = 42161, IsTestnet = false,
            RpcUrl = "https://arb1.arbitrum.io/rpc",
            ExplorerUrl = "https://arbiscan.io",
            BlockExplorerApiUrl = "https://api.arbiscan.io/api",
            CcipChainSelector = 4949039107694359620,
            LinkTokenAddress = "0xf97f4df75117a78c1A5a0DBb814Af92458539FB4",
            VrfCoordinatorAddress = "0x3C0Ca683b403E37668AE3DC4FB62F4B29B6f7a3e",
            CcipRouterAddress = "0x141fa059441E0ca23ce184B6A78bafD2A517DdE8",
            FunctionsRouterAddress = "0x97083e831f8f0638855e2a515c90edcf158df238",
            FunctionsDonId = "fun-arbitrum-mainnet-1",
            PriceFeeds = new()
            {
                ["ETH/USD"] = "0x639Fe6ab55C921f74e7fac1ee960C0B6293ba612",
                ["ARB/USD"] = "0xb2A824043730FE05F3DA2efaFa1CBbe83fa548D6"
            },
            Tokens = new()
            {
                ["LINK"] = "0xf97f4df75117a78c1A5a0DBb814Af92458539FB4"
            }
        },
        new()
        {
            Name = "Base", ChainId = 8453, IsTestnet = false,
            RpcUrl = "https://mainnet.base.org",
            ExplorerUrl = "https://basescan.org",
            BlockExplorerApiUrl = "https://api.basescan.org/api",
            CcipChainSelector = 15971525489660198786,
            LinkTokenAddress = "0x88Fb150BDc53A65fe94Dea0c9BA0a6dAf8C6e196",
            VrfCoordinatorAddress = "0xd5D517aBE5cF79B7e95eC98dB0f0277788aFF634",
            CcipRouterAddress = "0x881e3A65B4d4a04310c4f4b2B1b7E9528b73e2F6",
            FunctionsRouterAddress = "0xf9b8fc078197181c841c296c876945aaa425b278",
            FunctionsDonId = "fun-base-mainnet-1",
            PriceFeeds = new()
            {
                ["ETH/USD"] = "0x71041dddad3595F9CEd3DcCFBe3D1F4b0a16Bb70"
            },
            Tokens = new()
            {
                ["LINK"] = "0x88Fb150BDc53A65fe94Dea0c9BA0a6dAf8C6e196"
            }
        },
        new()
        {
            Name = "Optimism", ChainId = 10, IsTestnet = false,
            RpcUrl = "https://mainnet.optimism.io",
            ExplorerUrl = "https://optimistic.etherscan.io",
            BlockExplorerApiUrl = "https://api-optimistic.etherscan.io/api",
            CcipChainSelector = 3734403246176062136,
            LinkTokenAddress = "0x350a791Bfc2C21F9Ed5d10980Dad2e2638ffa7f6",
            VrfCoordinatorAddress = "0x5FE58960F730153eb5A84a47C51BD4E58302E1c8",
            CcipRouterAddress = "0x3206695CaE29952f4b0c22a169725a865bc8Ce0f",
            FunctionsRouterAddress = "0xaA8AaA682C9eF150C0C8E96a8D60945BCB21faad",
            FunctionsDonId = "fun-optimism-mainnet-1",
            PriceFeeds = new()
            {
                ["ETH/USD"] = "0x13e3Ee699D1909E989722E753853AE30b17e08c5",
                ["OP/USD"] = "0x0D276FC14719f9292D5C1eA2198673d1f4269246"
            },
            Tokens = new()
            {
                ["LINK"] = "0x350a791Bfc2C21F9Ed5d10980Dad2e2638ffa7f6"
            }
        },
        new()
        {
            Name = "BSC", ChainId = 56, IsTestnet = false,
            RpcUrl = "https://bsc-dataseed.bnbchain.org",
            ExplorerUrl = "https://bscscan.com",
            BlockExplorerApiUrl = "https://api.bscscan.com/api",
            NativeCurrencySymbol = "BNB",
            NativeCurrencyName = "BNB",
            CcipChainSelector = 11839275860321930568,
            LinkTokenAddress = "0x404460C6A5EdE2D891e8297795264fDe62ADBB75",
            VrfCoordinatorAddress = "0xd691f04bc0C9a24Edb78af9E005Cf85768F694C9",
            CcipRouterAddress = "0x34B03Cb9086d7D758AC55af71584F81A598759FE",
            AutomationRegistryAddress = "0x02777053d6764996e594c3E88AF1D58D5363a2e6",
            PriceFeeds = new()
            {
                ["BNB/USD"] = "0x0567F2323251f0Aab15c8dFb1967E4e8A7D42aeE",
                ["BTC/USD"] = "0x264990fbd0A4796A3E3d8E37C4d5F87a3aCa5Ebf",
                ["ETH/USD"] = "0x9ef1B8c0E4F7dc8bF5719Ea496883DC6401d5b2e",
                ["LINK/USD"] = "0xca236E327F629f9Fc2c30A4E95775EbF0B89fAC8"
            },
            Tokens = new()
            {
                ["LINK"] = "0x404460C6A5EdE2D891e8297795264fDe62ADBB75"
            }
        }
    };
}
