using m0.ZeroCode;
using m0.ZeroTypes;
using m0_graph_test_support;
using Xunit.Abstractions;

namespace m0_graph_integration_tests;

[Collection(BootstrappedGraphCollection.Name)]
public sealed class Graph2TextFastRepresentationTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData(Graph2TextSample.ChordProgressionGenerator)]
    [InlineData(Graph2TextSample.HarmonyMelodyTimeGenerator)]
    [InlineData(Graph2TextSample.SimpleTransformer)]
    [InlineData(Graph2TextSample.OnlineRetail)]
    [InlineData(Graph2TextSample.PerformanceWorkload)]
    public void ChangingRepresentationPreservesTheOutputContract(Graph2TextSample sample)
    {
        var data = Graph2TextFastSamples.Load(sample);
        var original = new Graph2TextProcessing(data.Language);
        var fast = new Graph2TextProcessingFast(data.Language);
        var differences = new List<string>();
        foreach (var mode in Enum.GetValues<CodeRepresentationEnum>().Prepend(data.Mode).Distinct())
        {
            output.WriteLine(mode.ToString());
            string actual = fast.Process(data.Root, mode);
            string expected = original.Process(data.Root, mode);
            Assert.NotNull(expected);
            Assert.NotNull(actual);
            try
            {
                Graph2TextFastComparison.Verify(sample, expected, actual, mode);
            }
            catch (InvalidDataException ex)
            {
                differences.Add($"{mode}: {ex.Message}");
            }
        }
        Assert.Empty(differences);
    }
}
