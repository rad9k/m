using System.Text.RegularExpressions;
using m0.ZeroTypes;

namespace m0_graph_test_support;

public static class Graph2TextFastComparison
{
    public static void Verify(Graph2TextSample sample, string expected, string actual,
        CodeRepresentationEnum mode = CodeRepresentationEnum.VertexAndManyLines)
    {
        ArgumentNullException.ThrowIfNull(expected);
        ArgumentNullException.ThrowIfNull(actual);
        if (sample != Graph2TextSample.OnlineRetail)
        {
            if (!string.Equals(expected, actual, StringComparison.Ordinal))
                throw new InvalidDataException($"{sample}: generator output mismatch.");
            return;
        }

        // The reference loses local targets when cloning this graph. Compare the
        // complete text around each lost reference, not just the count of lines.
        if (actual.Contains("LINK NOT FOUND", StringComparison.Ordinal))
            throw new InvalidDataException("OnlineRetail: unresolved link.");
        string[] original = expected.Split("\r\n");
        string[] generated = actual.Split("\r\n");
        if (original.Length != generated.Length)
            throw new InvalidDataException($"OnlineRetail: expected {original.Length} lines, got {generated.Length}.");
        for (int i = 0; i < original.Length; i++)
        {
            string after = generated[i];
            if (original[i] == after)
                continue;
            string before = original[i].Replace(@"@Quick\Class\$Inherits\$Empty", "@$Empty");
            if (before == after)
                continue;
            // The shared sentinel is not the same vertex as the literal "$Empty".
            if (before.TrimStart('\t') == "\"$Empty\"" && after == before.Replace("\"$Empty\"", "<@$Empty>"))
                continue;
            // Legacy uses FrontendService's nested Rest import, while Fast writes the exact endpoint meta path.
            const string shortEndpoint = """<@Endpoint :: "$Empty">""";
            const string fullEndpoint = """<@System\Lib\Net\Rest\Endpoint :: "$Empty">""";
            if (before.TrimStart('\t') == shortEndpoint && after == before[..^shortEndpoint.Length] + fullEndpoint)
                continue;
            if (IsFullIsLinkDifference(before, after))
                continue;
            if (before.Contains("@LINK NOT FOUND", StringComparison.Ordinal))
            {
                string prefix = mode switch
                {
                    CodeRepresentationEnum.VertexAndManyLines => "@",
                    CodeRepresentationEnum.LinearizedManyLines => @"@\\",
                    _ => @"@\"
                };
                string pattern = "\\A" + Regex.Escape(before)
                    .Replace(Regex.Escape("@LINK NOT FOUND"), Regex.Escape(prefix) + @"OnlineRetail(?:\\[^\r\n]+)?") + "\\z";
                if (Regex.IsMatch(after, pattern, RegexOptions.NonBacktracking))
                    continue;
            }
            throw new InvalidDataException($"OnlineRetail line {i + 1}: {before} => {after}");
        }
    }

    private static bool IsFullIsLinkDifference(string expected, string actual)
    {
        const string marker = "@$Is :: @";
        int expectedMarker = expected.IndexOf(marker, StringComparison.Ordinal);
        int actualMarker = actual.IndexOf(marker, StringComparison.Ordinal);
        if (expectedMarker < 0 || actualMarker < 0)
            return false;

        return string.Equals(
            expected[..expectedMarker],
            actual[..actualMarker],
            StringComparison.Ordinal);
    }
}
