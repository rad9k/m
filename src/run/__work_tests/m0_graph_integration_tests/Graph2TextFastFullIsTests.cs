using m0.ZeroCode;
using m0_graph_test_support;

namespace m0_graph_integration_tests;

[Collection(BootstrappedGraphCollection.Name)]
public sealed class Graph2TextFastIsTests
{
    [Fact]
    public void PreserveFullIsLinkSwitchesBetweenRootPathAndContextualShortcut()
    {
        Graph2TextFastSamples data = Graph2TextFastSamples.Load(Graph2TextSample.OnlineRetail);
        bool previous = Graph2TextProcessingFast.PreserveFullIsLink;

        try
        {
            Graph2TextProcessingFast.PreserveFullIsLink = true;
            string full = new Graph2TextProcessingFast(data.Language).Process(data.Root, data.Mode);

            Graph2TextProcessingFast.PreserveFullIsLink = false;
            string shortened = new Graph2TextProcessingFast(data.Language).Process(data.Root, data.Mode);

            const string fullTarget = "@$Is :: @Quick\\Class\\$Inherits\\$Empty";
            const string shortenedTarget = "@$Is :: @$Empty";
            Assert.Contains(fullTarget, full, StringComparison.Ordinal);
            Assert.Contains(shortenedTarget, shortened, StringComparison.Ordinal);
        }
        finally
        {
            Graph2TextProcessingFast.PreserveFullIsLink = previous;
        }
    }
}
