using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using m0;
using m0.Foundation;
using m0.Graph;
using m0.Graph.ExecutionFlow;
using m0.UIWpf.Controls;
using m0.UIWpf.Dialog;
using m0.UIWpf.Visualisers;
using m0.User.Process.UX;
using m0.ZeroTypes;

namespace m0_desktop_tests;

[Collection(DesktopGraphCollection.Name)]
public sealed class Text2GraphFastVisualiserRefreshTests
{
    [Fact]
    public void ChangingScaleUpdatesTheTreeLayout()
    {
        StaTestHost.Run(() =>
        {
            using var tree = CreateTree();
            var scale = tree.Vertex.Get(false, "Scale:");
            Assert.NotNull(scale);
            var ambient = MinusZero.Instance.GetTopTransaction();
            ExecutionFlowHelper.StartTransaction();
            try
            {
                scale.Value = 125;
                ExecutionFlowHelper.CommitTransaction();
            }
            finally
            {
                if (!ReferenceEquals(ambient, MinusZero.Instance.GetTopTransaction()))
                    ExecutionFlowHelper.RollbackTransaction();
            }

            var transform = Assert.IsType<ScaleTransform>(tree.LayoutTransform);
            Assert.Equal(1.25, transform.ScaleX);
        });
    }

    [Fact]
    public void RunQueryReplacesTheRowsShownInTheResultTree()
    {
        StaTestHost.Run(() =>
        {
            var runtime = MinusZero.Instance;
            using var source = runtime.CreateTempVertex();
            source.AddExternalReference();
            var first = source.AddVertex(runtime.Empty, "First");
            var second = source.AddVertex(runtime.Empty, "Second");
            QueryDialog? dialog = null;
            try
            {
                dialog = new QueryDialog(source);
                var editor = Assert.IsType<CodeControl>(Assert.IsType<Border>(dialog.FindName("ContentHost")).Child);
                var host = Assert.IsAssignableFrom<ContentControl>(dialog.FindName("ResultVisualiserHost"));
                var tree = Assert.IsType<TreeVisualiser>(host.Content);
                var run = Assert.Single(FindButtons(dialog), button => Equals(button.Content, "Run Query"));

                editor.editor.Text = "First";
                run.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Assert.Same(first, GraphUtil.GetQueryOutFirst(tree.Vertex.Get(false, @"BaseEdge:\To:"), null, "First"));
                Assert.Same(first, Assert.Single(ResultRows()));

                editor.editor.Text = "Second";
                run.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Assert.Same(second, Assert.Single(ResultRows()));

                IEnumerable<IVertex> ResultRows() =>
                    tree.Items.Cast<object>().Select(DisplayedTarget).Where(target =>
                        ReferenceEquals(first, target) || ReferenceEquals(second, target));
            }
            finally
            {
                dialog?.RaiseEvent(new RoutedEventArgs(FrameworkElement.UnloadedEvent));
                source.RemoveExternalReference();
            }
        });
    }

    [Fact]
    public void ExecuteDisplaysTheResultOfParsedInstructions()
    {
        StaTestHost.Run(() =>
        {
            var runtime = MinusZero.Instance;
            using var owner = runtime.CreateTempVertex();
            var source = owner.AddVertexAndReturnEdge(runtime.Empty, "Source");
            const string text = "\"Program\"\r\n\tvariable \"Outcome\" @String\r\n\tOutcome = \"Executed\"";
            var errors = runtime.DefaultFormalTextParser.Parse(source, text,
                CodeRepresentationEnum.LinearizedManyLines, out var expression);
            Assert.Empty(errors);
            Assert.NotNull(expression);
            var dialog = new ExecuteDialog(EdgeHelper.CreateTempEdgeVertex(expression));
            try
            {
                var execute = Assert.IsType<Button>(dialog.FindName("ExecuteButton"));
                Assert.True(execute.IsEnabled);
                execute.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

                var host = Assert.IsType<Border>(dialog.FindName("OutputStackContentControl_Border"));
                var tree = Assert.IsType<TreeVisualiser>(host.Child);
                Assert.Contains(tree.Items.Cast<object>(), item => Equals(DisplayedTarget(item).Value, "Executed"));
            }
            finally
            {
                dialog.RaiseEvent(new RoutedEventArgs(FrameworkElement.UnloadedEvent));
            }
        });
    }

    private static TreeVisualiser CreateTree()
    {
        // The helper deliberately skips the initialization notification.
        Interaction.BeginInteractionWithGraph();
        try
        {
            return new TreeVisualiser(null, null, false);
        }
        finally
        {
            Interaction.EndInteractionWithGraph();
        }
    }

    private static IVertex DisplayedTarget(object item) => item switch
    {
        TreeEdgeNode node => node.Edge.To,
        TreeVisualiserViewItem container => (container.Node?.Edge ?? Assert.IsAssignableFrom<IEdge>(container.Tag)).To,
        _ => throw new InvalidOperationException($"Unexpected tree item: {item.GetType()}")
    };

    private static IEnumerable<Button> FindButtons(DependencyObject root)
    {
        if (root is Button button)
            yield return button;

        foreach (var child in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())
            foreach (var descendant in FindButtons(child))
                yield return descendant;
    }
}
