using ChainlinkToolkit.Core;
using FluentAssertions;
using Xunit;

namespace ChainlinkToolkit.Tests.Unit.Core;

public class AbiParserTests
{
    private const string Erc20Abi = """
    [
        {
            "type": "function",
            "name": "totalSupply",
            "inputs": [],
            "outputs": [{"name": "", "type": "uint256"}],
            "stateMutability": "view"
        },
        {
            "type": "function",
            "name": "balanceOf",
            "inputs": [{"name": "account", "type": "address"}],
            "outputs": [{"name": "", "type": "uint256"}],
            "stateMutability": "view"
        },
        {
            "type": "function",
            "name": "transfer",
            "inputs": [
                {"name": "to", "type": "address"},
                {"name": "amount", "type": "uint256"}
            ],
            "outputs": [{"name": "", "type": "bool"}],
            "stateMutability": "nonpayable"
        },
        {
            "type": "function",
            "name": "approve",
            "inputs": [
                {"name": "spender", "type": "address"},
                {"name": "amount", "type": "uint256"}
            ],
            "outputs": [{"name": "", "type": "bool"}],
            "stateMutability": "nonpayable"
        },
        {
            "type": "event",
            "name": "Transfer",
            "inputs": [
                {"name": "from", "type": "address"},
                {"name": "to", "type": "address"},
                {"name": "value", "type": "uint256"}
            ]
        },
        {
            "type": "event",
            "name": "Approval",
            "inputs": [
                {"name": "owner", "type": "address"},
                {"name": "spender", "type": "address"},
                {"name": "value", "type": "uint256"}
            ]
        }
    ]
    """;

    [Fact]
    public void Parse_WithValidErc20Abi_ReturnsFourFunctions()
    {
        var result = AbiParser.Parse(Erc20Abi);

        result.Functions.Should().HaveCount(4);
    }

    [Fact]
    public void Parse_WithValidErc20Abi_ReturnsTwoEvents()
    {
        var result = AbiParser.Parse(Erc20Abi);

        result.Events.Should().HaveCount(2);
    }

    [Fact]
    public void Parse_FunctionsAreSortedByName()
    {
        var result = AbiParser.Parse(Erc20Abi);

        result.Functions.Select(f => f.Name).Should().BeInAscendingOrder();
    }

    [Fact]
    public void Parse_EventsAreSortedByName()
    {
        var result = AbiParser.Parse(Erc20Abi);

        result.Events.Select(e => e.Name).Should().BeInAscendingOrder();
    }

    [Fact]
    public void Parse_ViewFunction_IsMarkedAsReadOnly()
    {
        var result = AbiParser.Parse(Erc20Abi);

        var balanceOf = result.Functions.First(f => f.Name == "balanceOf");
        balanceOf.IsReadOnly.Should().BeTrue();
        balanceOf.StateMutability.Should().Be("view");
    }

    [Fact]
    public void Parse_NonPayableFunction_IsNotReadOnly()
    {
        var result = AbiParser.Parse(Erc20Abi);

        var transfer = result.Functions.First(f => f.Name == "transfer");
        transfer.IsReadOnly.Should().BeFalse();
        transfer.StateMutability.Should().Be("nonpayable");
    }

    [Fact]
    public void Parse_FunctionInputs_AreCorrectlyParsed()
    {
        var result = AbiParser.Parse(Erc20Abi);

        var transfer = result.Functions.First(f => f.Name == "transfer");
        transfer.Inputs.Should().HaveCount(2);
        transfer.Inputs[0].Name.Should().Be("to");
        transfer.Inputs[0].Type.Should().Be("address");
        transfer.Inputs[1].Name.Should().Be("amount");
        transfer.Inputs[1].Type.Should().Be("uint256");
    }

    [Fact]
    public void Parse_FunctionOutputs_AreCorrectlyParsed()
    {
        var result = AbiParser.Parse(Erc20Abi);

        var totalSupply = result.Functions.First(f => f.Name == "totalSupply");
        totalSupply.Outputs.Should().HaveCount(1);
        totalSupply.Outputs[0].Type.Should().Be("uint256");
    }

    [Fact]
    public void Parse_EventInputs_AreCorrectlyParsed()
    {
        var result = AbiParser.Parse(Erc20Abi);

        var transferEvent = result.Events.First(e => e.Name == "Transfer");
        transferEvent.Inputs.Should().HaveCount(3);
        transferEvent.Inputs[0].Name.Should().Be("from");
        transferEvent.Inputs[0].Type.Should().Be("address");
    }

    [Fact]
    public void IsValidAbi_WithValidJsonArray_ReturnsTrue()
    {
        AbiParser.IsValidAbi("[]").Should().BeTrue();
        AbiParser.IsValidAbi(Erc20Abi).Should().BeTrue();
    }

    [Fact]
    public void IsValidAbi_WithJsonObject_ReturnsFalse()
    {
        AbiParser.IsValidAbi("{}").Should().BeFalse();
    }

    [Fact]
    public void IsValidAbi_WithInvalidJson_ReturnsFalse()
    {
        AbiParser.IsValidAbi("not valid json").Should().BeFalse();
    }

    [Fact]
    public void IsValidAbi_WithEmptyString_ReturnsFalse()
    {
        AbiParser.IsValidAbi("").Should().BeFalse();
    }
}
