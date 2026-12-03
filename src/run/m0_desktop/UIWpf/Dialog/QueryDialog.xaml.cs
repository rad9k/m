using m0.Foundation;
using m0.Graph;
using m0.UIWpf.Controls;
using m0.UIWpf.Foundation;
using m0.UIWpf.Visualisers;
using m0.UIWpf.Visualisers.Helper;
using m0.User.Process.UX;
using m0.ZeroTypes;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace m0.UIWpf.Dialog
{
    /// <summary>
    /// Interaction logic for QueryDialog.xaml
    /// </summary>
    public partial class QueryDialog : UserControl, IHasScrollViewer
    {
        private const string ResultVisualiserQuery = @"System\Meta\Visualiser\Class:{$Inherits:ShowesOutEdges,BaseEdgeTarget:Any}";
        private const string DefaultResultVisualiserClassQuery = @"System\Meta\Visualiser\Tree";

        IVertex baseVertex;
        CodeControl codeControl;
        IVertex queryEditorVertex;

        IVertex queryResultVertex;
        IVertex resultVisualiserClass;
        IVertex resultVisualiserInstance;
        bool resultVisualiserReleased;

        public override string ToString()
        {
            return "Query";
        }

        public ScrollViewer GetScrollViewer()
        {
            return ResultGraphScrollViewer;
        }

        public QueryDialog(IVertex baseVertex)
        {
            InitializeComponent();

            MinusZero z = MinusZero.Instance;

            this.baseVertex = baseVertex;

            queryEditorVertex = z.CreateTempVertex();
            codeControl = new CodeControl(queryEditorVertex, true);
            codeControl.GenerateAfterParse = false;
            ContentHost.Child = codeControl;

            queryResultVertex = z.Empty;

            ////////////////////////////////////////
            Interaction.BeginInteractionWithGraph();
            ////////////////////////////////////////     

            GraphUtil.ReplaceEdge(this.Queries.Vertex.Get(false, "BaseEdge:"), "To", z.Root.Get(false, @"Home:\CurrentUser:\QueriesRoot:"));

            ////////////////////////////////////////
            Interaction.EndInteractionWithGraph();
            ////////////////////////////////////////
            
            ////////////////////////////////////////
            Interaction.BeginInteractionWithGraph();
            ////////////////////////////////////////     

            GraphUtil.ReplaceEdge(this.Queries.Vertex.Get(false, "BaseEdge:"), "To", z.Root.Get(false, @"Home:\CurrentUser:\QueriesRoot:"));

            ////////////////////////////////////////
            Interaction.EndInteractionWithGraph();
            ////////////////////////////////////////

            this.Queries.SelectedEdgesChange += Queries_SelectedEdgesChange;

            SetResultVisualiserSelector();
            AddResultVisualiserEventHandlers();
            RecreateResultVisualiser();

            this.Loaded += new RoutedEventHandler(OnLoad);
            this.Unloaded += QueryDialog_Unloaded;
        }

        void OnLoad(object sender, RoutedEventArgs e)
        {
            codeControl.editor.Focus();
            ApplyResultVisualiserViewportSize();
        }

        private void QueryDialog_Unloaded(object sender, RoutedEventArgs e)
        {
            if (resultVisualiserReleased)
                return;

            resultVisualiserReleased = true;

            Interaction.BeginInteractionWithGraph();

            try
            {
                DisposeResultVisualiser();
            }
            finally
            {
                Interaction.EndInteractionWithGraph();
            }
        }

        private void Run_Click(object sender, RoutedEventArgs e)
        {
            e.Handled = true;

            MinusZero z = MinusZero.Instance;

            ////////////////////////////////////////
            Interaction.BeginInteractionWithGraph();
            ////////////////////////////////////////            

            IVertex res = baseVertex.GetAll(false, codeControl.editor.Text);

            if (res == null)
                queryResultVertex = z.Empty;
            else
                queryResultVertex = res;

            ReplaceResultVisualiserBaseEdgeTo(queryResultVertex);
            UnselectAllInResultVisualiser();

            ////////////////////////////////////////
            Interaction.EndInteractionWithGraph();
            ////////////////////////////////////////

            BottomTabs.SelectedItem = ResoultTab;
        }

        private void Select_Click(object sender, RoutedEventArgs e)
        {
            SelectAllInResultVisualiser();

            BottomTabs.SelectedItem = ResoultTab;
        }

        private void Unselect_Click(object sender, RoutedEventArgs e)
        {
            UnselectAllInResultVisualiser();

            BottomTabs.SelectedItem = ResoultTab;
        }

        private void Copy_Click(object sender, RoutedEventArgs e)
        {
            MinusZero z = MinusZero.Instance;

            if (codeControl.editor.Text != "")
            {

                ////////////////////////////////////////
                Interaction.BeginInteractionWithGraph();
                ////////////////////////////////////////
                
                z.Root.Get(false, @"Home:\CurrentUser:\QueriesRoot:").AddVertex(null, codeControl.editor.Text);

                ////////////////////////////////////////
                Interaction.EndInteractionWithGraph();
                ////////////////////////////////////////
            }
        }

        private void Queries_SelectedEdgesChange()
        {
            IVertex selectedQuery = Queries.Vertex.Get(false, @"SelectedEdges:\\To:");

            if (selectedQuery != null)
            {
                codeControl.editor.Text = selectedQuery.Value?.ToString() ?? "";
            }
        }

        private void SetResultVisualiserSelector()
        {
            IVertex defaultVisualiserClass = MinusZero.Instance.Root.Get(false, DefaultResultVisualiserClassQuery);
            resultVisualiserClass = defaultVisualiserClass;

            IList<IVertex> visualisers = GetQueryToVertexes(ResultVisualiserQuery);
            ResultVisualiserSelector.ItemsSource = visualisers;

            IVertex selectedVisualiser = null;

            foreach (IVertex visualiser in visualisers)
            {
                if (visualiser == defaultVisualiserClass)
                {
                    selectedVisualiser = visualiser;
                    break;
                }
            }

            if (selectedVisualiser != null)
                ResultVisualiserSelector.SelectedItem = selectedVisualiser;
            else if (visualisers.Count > 0)
                ResultVisualiserSelector.SelectedIndex = 0;

            if (ResultVisualiserSelector.SelectedItem is IVertex selectedClass)
                resultVisualiserClass = selectedClass;
        }

        private void AddResultVisualiserEventHandlers()
        {
            ResultVisualiserSelector.SelectionChanged += ResultVisualiserSelector_SelectionChanged;
            ResultVisualiserExpander.Expanded += ResultVisualiserExpander_Expanded;
            ResultVisualiserExpander.Collapsed += ResultVisualiserExpander_Collapsed;
        }

        private void ResultVisualiserSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            resultVisualiserClass = ResultVisualiserSelector.SelectedItem as IVertex;
            RecreateResultVisualiser();
        }

        private void ResultVisualiserExpander_Expanded(object sender, RoutedEventArgs e)
        {
            ResultVisualiserSelector.IsHitTestVisible = true;
            AnimateResultVisualiserSelector(1);
        }

        private void ResultVisualiserExpander_Collapsed(object sender, RoutedEventArgs e)
        {
            ResultVisualiserSelector.IsHitTestVisible = false;
            AnimateResultVisualiserSelector(0);
        }

        private void AnimateResultVisualiserSelector(double opacity)
        {
            DoubleAnimation animation = new DoubleAnimation(opacity, new Duration(System.TimeSpan.FromMilliseconds(200)));
            ResultVisualiserSelector.BeginAnimation(OpacityProperty, animation);
        }

        private void ResultVisualiserHost_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            ApplyResultVisualiserViewportSize();
        }

        private void RecreateResultVisualiser()
        {
            if (resultVisualiserReleased)
                return;

            Interaction.BeginInteractionWithGraph();

            try
            {
                DisposeResultVisualiser();

                if (resultVisualiserClass == null)
                    return;

                MinusZero.Instance.Log(1, "QueryDialog.RecreateResultVisualiser", DescribeResultVisualiserClass());

                IPlatformClass visualiser = PlatformClass.CreatePlatformObject(resultVisualiserClass, null as IVertex);
                IVisualiser visualiserAsVisualiser = visualiser as IVisualiser;

                if (visualiserAsVisualiser != null)
                {
                    ReplaceResultVisualiserBaseEdgeTo(queryResultVertex, visualiserAsVisualiser);
                    visualiserAsVisualiser.BaseEdgeToUpdated();
                }

                resultVisualiserInstance = visualiser.Vertex;

                if (visualiser is UIElement element)
                    element.ClipToBounds = true;

                PlaceResultVisualiser(visualiser);
                SetResultWrapVisualiser(resultVisualiserInstance);
                ApplyResultVisualiserViewportSize();
            }
            finally
            {
                Interaction.EndInteractionWithGraph();
            }
        }

        private void DisposeResultVisualiser()
        {
            if (resultVisualiserInstance != null)
            {
                string disposedName = resultVisualiserInstance.Value == null
                    ? "(none)"
                    : resultVisualiserInstance.Value.ToString();
                MinusZero.Instance.Log(1, "QueryDialog.DisposeResultVisualiser", disposedName);
            }

            DisposeHostContent(ResultWrapVisualiserHost);
            DisposeHostContent(ResultVisualiserHost);
            DisposeHostContent(ResultGraphVisualiserHost);
            ResultGraphScrollViewer.Visibility = Visibility.Collapsed;
            ResultVisualiserHost.Visibility = Visibility.Visible;

            if (resultVisualiserInstance != null)
            {
                resultVisualiserInstance.Dispose();
                resultVisualiserInstance = null;
            }
        }

        private void SetResultWrapVisualiser(IVertex visualiserInstance)
        {
            DisposeHostContent(ResultWrapVisualiserHost);

            if (visualiserInstance == null)
                return;

            IVertex baseEdgeVertex = EdgeHelper.CreateTempEdgeVertex(null, null, visualiserInstance);
            WrapVisualiser wrapVisualiser = new WrapVisualiser(baseEdgeVertex, 0.6, visualiserInstance, true);
            wrapVisualiser.Background = (Brush)wrapVisualiser.FindResource("0VeryLightGrayBrush");
            wrapVisualiser.ClipToBounds = true;
            wrapVisualiser.HorizontalAlignment = HorizontalAlignment.Left;
            ResultWrapVisualiserHost.Content = wrapVisualiser;
        }

        private static void DisposeHostContent(ContentControl host)
        {
            if (host == null)
                return;

            if (host.Content is IDisposable disposableContent)
                disposableContent.Dispose();

            host.Content = null;
        }

        private void ReplaceResultVisualiserBaseEdgeTo(IVertex resultVertex)
        {
            ReplaceResultVisualiserBaseEdgeTo(resultVertex, GetResultVisualiser());
        }

        private static void ReplaceResultVisualiserBaseEdgeTo(IVertex resultVertex, IVisualiser visualiser)
        {
            if (visualiser == null || visualiser.Vertex == null || resultVertex == null)
                return;

            IVertex baseEdge = visualiser.Vertex.Get(false, "BaseEdge:");

            if (baseEdge == null)
                return;

            GraphUtil.ReplaceEdge(baseEdge, "To", resultVertex);
        }

        private void SelectAllInResultVisualiser()
        {
            IVisualiser visualiser = GetResultVisualiser();

            if (!ResultVisualiserSupportsSelection(visualiser))
                return;

            TreeVisualiser treeVisualiser = visualiser as TreeVisualiser;

            if (treeVisualiser != null)
            {
                treeVisualiser.SelectAllInBaseEdge();
                return;
            }

            ((IHasSelectableEdges)visualiser).UnselectAllSelectedEdges();

            IVertex selectedEdges = visualiser.Vertex.Get(false, "SelectedEdges:");
            IVertex baseEdgeTo = visualiser.Vertex.Get(false, @"BaseEdge:\To:");

            if (selectedEdges == null)
                return;

            Interaction.BeginInteractionWithGraph();

            try
            {
                GraphUtil.RemoveAllEdges_WhereEdgeIsEdge(selectedEdges);

                if (baseEdgeTo != null)
                {
                    foreach (IEdge edge in VisualiserUtil.FilterEdges(baseEdgeTo, visualiser.Vertex))
                        EdgeHelper.AddEdgeVertex(selectedEdges, edge);
                }
            }
            finally
            {
                Interaction.EndInteractionWithGraph();
            }

            IListVisualiser listVisualiser = visualiser as IListVisualiser;

            if (listVisualiser != null)
                listVisualiser.SelectedVerticesUpdated();
        }

        private void UnselectAllInResultVisualiser()
        {
            IVisualiser visualiser = GetResultVisualiser();

            if (!ResultVisualiserSupportsSelection(visualiser))
                return;

            ((IHasSelectableEdges)visualiser).UnselectAllSelectedEdges();
        }

        private static bool ResultVisualiserSupportsSelection(IVisualiser visualiser)
        {
            if (visualiser == null || visualiser.SelectionProhibited || visualiser.Vertex == null)
                return false;

            if (!(visualiser is IHasSelectableEdges))
                return false;

            return visualiser.Vertex.Get(false, "SelectedEdges:") != null;
        }

        private void PlaceResultVisualiser(object visualiser)
        {
            if (visualiser is GraphVisualiser)
            {
                ResultVisualiserHost.Visibility = Visibility.Collapsed;
                ResultGraphScrollViewer.Visibility = Visibility.Visible;
                ResultGraphVisualiserHost.Content = visualiser;
                RegisterGraphVisualiserLoadedViewportRefresh(visualiser);
                return;
            }

            ResultGraphScrollViewer.Visibility = Visibility.Collapsed;
            ResultVisualiserHost.Visibility = Visibility.Visible;
            ResultVisualiserHost.Content = visualiser;
        }

        private void RegisterGraphVisualiserLoadedViewportRefresh(object visualiser)
        {
            FrameworkElement frameworkElement = visualiser as FrameworkElement;

            if (frameworkElement == null)
                return;

            if (frameworkElement.IsLoaded)
            {
                ApplyResultVisualiserViewportSize();
                return;
            }

            RoutedEventHandler loadedHandler = null;
            loadedHandler = delegate
            {
                frameworkElement.Loaded -= loadedHandler;
                ApplyResultVisualiserViewportSize();
            };
            frameworkElement.Loaded += loadedHandler;
        }

        private object GetResultVisualiserContent()
        {
            if (ResultGraphVisualiserHost != null && ResultGraphVisualiserHost.Content != null)
                return ResultGraphVisualiserHost.Content;

            if (ResultVisualiserHost == null)
                return null;

            return ResultVisualiserHost.Content;
        }

        private IVisualiser GetResultVisualiser()
        {
            return GetResultVisualiserContent() as IVisualiser;
        }

        private void ApplyResultVisualiserViewportSize()
        {
            object visualiser = GetResultVisualiserContent();
            FrameworkElement frameworkElement = visualiser as FrameworkElement;

            if (frameworkElement == null)
                return;

            double viewportWidth;
            double viewportHeight;

            if (visualiser is GraphVisualiser)
                ReadGraphScrollViewerViewport(out viewportWidth, out viewportHeight);
            else
            {
                viewportWidth = ResultVisualiserHost.ActualWidth;
                viewportHeight = ResultVisualiserHost.ActualHeight;
            }

            if (!IsUsableLayoutMetric(viewportWidth) || !IsUsableLayoutMetric(viewportHeight))
                return;

            if (visualiser is IconVisualiser iconVisualiser)
            {
                frameworkElement.MaxWidth = Math.Max(100, viewportWidth - 4);
                frameworkElement.Width = double.NaN;
                iconVisualiser.RefreshWrapLayout();
                return;
            }

            if (visualiser is GraphVisualiser)
            {
                double graphWorld = GetGraphCircleWorldSize(visualiser);

                if (graphWorld < 100)
                    graphWorld = 800;

                double canvasWidth = graphWorld;
                if (IsUsableLayoutMetric(frameworkElement.Width) && frameworkElement.Width > canvasWidth)
                    canvasWidth = frameworkElement.Width;

                double canvasHeight = graphWorld;
                if (IsUsableLayoutMetric(frameworkElement.Height) && frameworkElement.Height > canvasHeight)
                    canvasHeight = frameworkElement.Height;

                frameworkElement.Width = Math.Max(canvasWidth, Math.Max(100, viewportWidth - 4));
                frameworkElement.Height = Math.Max(canvasHeight, Math.Max(100, viewportHeight - 4));

                MinusZero.Instance.Log(
                    1,
                    "QueryDialog.ApplyResultVisualiserViewportSize",
                    "graphWorld=" + graphWorld.ToString("0")
                    + " canvas=" + frameworkElement.Width.ToString("0") + "x" + frameworkElement.Height.ToString("0")
                    + " viewport=" + viewportWidth.ToString("0") + "x" + viewportHeight.ToString("0")
                    + " scrollViewer=" + (GetScrollViewer() != null ? "yes" : "no"));
                return;
            }

            if (!(visualiser is GraphVisualiser3D))
                return;

            frameworkElement.Width = Math.Max(100, viewportWidth - 4);
            frameworkElement.Height = Math.Max(100, viewportHeight - 4);
        }

        private void ReadGraphScrollViewerViewport(out double viewportWidth, out double viewportHeight)
        {
            viewportWidth = ResultGraphScrollViewer.ViewportWidth;
            viewportHeight = ResultGraphScrollViewer.ViewportHeight;

            if (!IsUsableLayoutMetric(viewportWidth))
                viewportWidth = ResultGraphScrollViewer.ActualWidth;

            if (!IsUsableLayoutMetric(viewportHeight))
                viewportHeight = ResultGraphScrollViewer.ActualHeight;
        }

        private static double GetGraphCircleWorldSize(object visualiser)
        {
            GraphVisualiser graphVisualiser = visualiser as GraphVisualiser;

            if (graphVisualiser == null || graphVisualiser.Vertex == null)
                return 0;

            int? numberOfCircles = GraphUtil.GetIntegerValue(graphVisualiser.Vertex.Get(false, "NumberOfCircles:"));
            int visualiserCircleSize = GraphUtil.GetIntegerValueOr0(graphVisualiser.Vertex.Get(false, "VisualiserCircleSize:"));

            return ((int)(numberOfCircles ?? 0)) * visualiserCircleSize * 2;
        }

        private static bool IsUsableLayoutMetric(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value) && value > 0;
        }

        private string DescribeResultVisualiserClass()
        {
            if (resultVisualiserClass == null || resultVisualiserClass.Value == null)
                return "(none)";

            return resultVisualiserClass.Value.ToString();
        }

        private static IList<IVertex> GetQueryToVertexes(string query)
        {
            IList<IVertex> vertexes = new List<IVertex>();

            foreach (IEdge edge in MinusZero.Instance.Root.GetAll(false, query))
                vertexes.Add(edge.To);

            return vertexes;
        }
    }
}
