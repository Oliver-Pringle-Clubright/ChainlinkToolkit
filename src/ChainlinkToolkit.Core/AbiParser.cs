using System.Text.Json;

namespace ChainlinkToolkit.Core;

public record AbiFunction(
    string Name,
    string StateMutability,
    List<AbiParam> Inputs,
    List<AbiParam> Outputs,
    bool IsReadOnly);

public record AbiParam(string Name, string Type);

public record AbiEvent(string Name, List<AbiParam> Inputs);

public record ParsedAbi(List<AbiFunction> Functions, List<AbiEvent> Events);

public static class AbiParser
{
    public static ParsedAbi Parse(string abiJson)
    {
        var functions = new List<AbiFunction>();
        var events = new List<AbiEvent>();

        using var doc = JsonDocument.Parse(abiJson);
        foreach (var entry in doc.RootElement.EnumerateArray())
        {
            var type = entry.GetProperty("type").GetString() ?? "";

            if (type == "function")
            {
                var name = entry.GetProperty("name").GetString() ?? "";
                var mutability = entry.TryGetProperty("stateMutability", out var sm)
                    ? sm.GetString() ?? "nonpayable"
                    : "nonpayable";

                var inputs = ParseParams(entry, "inputs");
                var outputs = ParseParams(entry, "outputs");
                var isRead = mutability is "view" or "pure";

                functions.Add(new AbiFunction(name, mutability, inputs, outputs, isRead));
            }
            else if (type == "event")
            {
                var name = entry.GetProperty("name").GetString() ?? "";
                var inputs = ParseParams(entry, "inputs");
                events.Add(new AbiEvent(name, inputs));
            }
        }

        functions.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.Ordinal));
        events.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.Ordinal));

        return new ParsedAbi(functions, events);
    }

    public static bool IsValidAbi(string abiJson)
    {
        try
        {
            using var doc = JsonDocument.Parse(abiJson);
            return doc.RootElement.ValueKind == JsonValueKind.Array;
        }
        catch
        {
            return false;
        }
    }

    private static List<AbiParam> ParseParams(JsonElement entry, string property)
    {
        var result = new List<AbiParam>();
        if (!entry.TryGetProperty(property, out var arr)) return result;

        foreach (var param in arr.EnumerateArray())
        {
            var name = param.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "";
            var paramType = param.TryGetProperty("type", out var t) ? t.GetString() ?? "" : "";
            result.Add(new AbiParam(name, paramType));
        }

        return result;
    }
}
