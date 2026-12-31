using m0.Foundation;
using m0.Graph;
using m0.Graph.ExecutionFlow;
using m0.UIWpf;
using m0.UIWpf.UX;
using m0.User.Process.UX;
using m0.Util;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using static m0.Graph.ExecutionFlow.ExecutionFlowHelper;

namespace m0.ZeroTypes.UX
{
    public class CursorAndClickTarget
    {
        public Cursor Cursor;
        public ClickTargetEnum ClickTarget;
        public IUXItem SubItem;
    }

    public class UXItem : UserControl, IUXItem, IPlatformClass
    {
        public bool ForceVertexChangeOff { get; set; } = false;

        public virtual string[] SubVertexesTriggeringItemVisualUpdate { get; }

        //

        public IEdge ContainerEdge { get; set; }

        public int NestingLevel { get; set; }

        public IItem ParentItem { get; set; }

        public List<FrameworkElement> Anchors;

        IEdge graphChangeListenerEdge;
        IList<string> graphChangeScopeQueries;

        protected double AnchorSize = 11;

        //

        public IUXVisualiser OwningVisualiser { get; set; } // ParentAggregator

        public bool IsSelected { get; set; }

        public bool IsHighlighted { get; set; }

        readonly List<ILineDecoratorBase> DiagramFromLines =
            new List<ILineDecoratorBase>();

        internal int OwnedDiagramLineCount
        {
            get { return DiagramFromLines.Count; }
        }

        internal IList<ILineDecoratorBase> OwnedDiagramLines
        {
            get { return DiagramFromLines; }
        }

        public virtual bool UsesRectangularLinePorts
        {
            get { return true; }
        }

        public List<ILineDecoratorBase> DiagramToLines { get; } = new List<ILineDecoratorBase>();

        public List<ILineDecoratorBase> DiagramToAsMetaLines { get; } = new List<ILineDecoratorBase>();

        public UXItem(IEdge _edge): this(_edge, false)
        {
        }

        public UXItem(IEdge _edge, bool noAnchors)
        {
            NestingLevel = 0;

            Edge = _edge;

            vertex = _edge.To;

            TypedEdge.vertexDictionary.Add(this.Edge.To, this);

            //

            if (!noAnchors)
            {
                Anchors = new List<FrameworkElement>();

                //this.SizeChanged += DiagramItemBase_SizeChanged;

                this.MouseEnter += UXItem_MouseEnter;

                this.MouseLeave += UXItem_MouseLeave;

                this.MouseLeftButtonDown += MouseLeftButtonDownHandler;
            }

            this.SizeChanged += UXItem_SizeChanged;
            this.Loaded += UXItem_Loaded;
            this.IsVisibleChanged +=
                UXItem_IsVisibleChanged;
        }

        private void UXItem_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            RequestDiagramLineGeometryUpdate("item-loaded");
        }

        private void UXItem_IsVisibleChanged(
            object sender,
            DependencyPropertyChangedEventArgs e)
        {
            RequestDiagramLineGeometryUpdate("item-visible");
        }

        void RequestDiagramLineGeometryUpdate(string reason)
        {
            UXVisualiser visualiser =
                OwningVisualiser as UXVisualiser;

            if (visualiser == null)
                return;

            if (visualiser.ShouldSuppressLifecycleDiagramLineGeometryUpdate())
            {
                if (DiagramLinePositionLog.ContainsInterestingName(this))
                {
                    DiagramLinePositionLog.Write(
                        "RequestDiagramLineGeometryUpdate suppressed item=" +
                        DiagramLinePositionLog.DescribeItem(this) +
                        " reason=" + reason);
                }

                return;
            }

            visualiser
                .RequestAllDiagramLineGeometryUpdate(reason);
        }

        private void UXItem_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            RequestDiagramLineGeometryUpdateForLayoutChange(
                "item-sizechanged");

            if (!IsSelected)
                return;

            UpdateSelectedAnchorsToCurrentBounds(e.NewSize);
        }

        void UpdateSelectedAnchorsToCurrentBounds(System.Windows.Size newSize)
        {
            if (Anchors == null || Anchors.Count == 0)
                return;

            if (newSize.Width <= 0 || newSize.Height <= 0)
                return;

            Point canvasPoint;
            if (!TryGetVisualiserCanvasPoint(out canvasPoint))
                return;

            UpdateAnchors(
                canvasPoint.X,
                canvasPoint.Y,
                newSize.Width,
                newSize.Height);
        }

        bool TryGetVisualiserCanvasPoint(out Point canvasPoint)
        {
            canvasPoint = new Point();

            if (OwningVisualiser == null || OwningVisualiser.Canvas == null)
                return false;

            try
            {
                canvasPoint = TranslatePoint(new Point(0, 0), OwningVisualiser.Canvas);
                return true;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }

        protected void AttachInnerCanvasDiagramLineRefresh(Canvas innerCanvas)
        {
            if (innerCanvas == null)
                return;

            innerCanvas.SizeChanged -= InnerCanvas_SizeChanged;
            innerCanvas.SizeChanged += InnerCanvas_SizeChanged;
        }

        void InnerCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            RequestDiagramLineGeometryUpdateForLayoutChange(
                "inner-canvas-sizechanged");
        }

        void RequestDiagramLineGeometryUpdateForLayoutChange(string reason)
        {
            UXVisualiser owningUxVisualiser =
                OwningVisualiser as UXVisualiser;

            if (owningUxVisualiser != null &&
                owningUxVisualiser.SuspendAutomaticDiagramLineUpdates)
            {
                return;
            }

            if (owningUxVisualiser != null &&
                owningUxVisualiser.IsItemMoveGraphInteractionActive)
            {
                owningUxVisualiser.RequestDraggedItemRenderUpdate(
                    this);
                return;
            }

            if (owningUxVisualiser != null)
            {
                if (owningUxVisualiser
                    .ShouldSuppressLifecycleDiagramLineGeometryUpdate())
                {
                    if (DiagramLinePositionLog.ContainsInterestingName(this))
                    {
                        DiagramLinePositionLog.Write(
                            "RequestDiagramLineGeometryUpdateForLayoutChange suppressed item=" +
                            DiagramLinePositionLog.DescribeItem(this) +
                            " reason=" + reason);
                    }

                    return;
                }

                owningUxVisualiser
                    .RequestAllDiagramLineGeometryUpdate(reason);
            }
            else
                UpdateDiagramLines();
        }

        protected Brush GetBackgroundBrush()
        {
            Color backgroundColor = BackgroundColor;

            if (backgroundColor != null)
                return backgroundColor.GetBrush();
            else
                return (Brush)FindResource("0BackgroundBrush");
        }

        protected Brush GetForegroundBrush()
        {
            Color foregroundColor = ForegroundColor;

            if (foregroundColor != null)
                return foregroundColor.GetBrush();
            else
                return (Brush)FindResource("0ForegroundBrush");
        }

        protected Brush GetBorderBrush()
        {
            Color borderColor = BorderColor;

            if (borderColor != null)
                return borderColor.GetBrush();
            else
                return (Brush)FindResource("0ForegroundBrush");
        }


        // PUBLIC

        public virtual void VertexSetedUp()
        {
            if (graphChangeListenerEdge == null
                && OwningVisualiser is UXVisualiser uxVisualiser
                && uxVisualiser.TryDeferUXItemListenerRegistration(this))
            {
            }
            else
                RegisterGraphChangeListener();

            BaseEdgeToUpdated();

            ViewAttributesUpdated();
        } // to be called after Vertex is setted up

        internal void RegisterDeferredUXItemGraphChangeListener()
        {
            RegisterGraphChangeListener();
        }

        void RegisterGraphChangeListener()
        {
            if (graphChangeListenerEdge != null)
                return;

            graphChangeListenerEdge = ExecutionFlowHelper.AddTriggerAndListener(Vertex,
                GetGraphChangeScopeQueries(),
                new List<GraphChangeFilterEnum> {GraphChangeFilterEnum.ValueChange,
                         GraphChangeFilterEnum.OutputEdgeAdded,
                         GraphChangeFilterEnum.OutputEdgeRemoved,
                         GraphChangeFilterEnum.OutputEdgeDisposed},
                "UXItem",
                VertexChange);
        }

        IList<string> GetGraphChangeScopeQueries()
        {
            if (graphChangeScopeQueries != null)
                return graphChangeScopeQueries;

            HashSet<string> scopeQueries = new HashSet<string>
            {
                @"BaseEdge:",
                @"BaseEdge:\To:",
                @"Scale:",
                @"DesignMode:",
                @"Size:",
                @"Size:\",
                @"Position:",
                @"Position:\",
                @"Layout:",
                @"BackgroundColor:",
                @"BackgroundColor:\",
                @"ForegroundColor:",
                @"ForegroundColor:\",
                @"BorderColor:",
                @"BorderColor:\",
                @"BorderSize:",
                @"Gap:",
                @"UXTemplate:"
            };

            if (SubVertexesTriggeringItemVisualUpdate != null)
                foreach (string propertyName in SubVertexesTriggeringItemVisualUpdate)
                {
                    if (string.IsNullOrEmpty(propertyName))
                        continue;

                    scopeQueries.Add(propertyName + ":");
                    scopeQueries.Add(propertyName + @":\");
                }

            graphChangeScopeQueries = scopeQueries.ToList();
            return graphChangeScopeQueries;
        }

        public bool IsDisposed = false;

        public virtual void Dispose()
        {
            if (!IsDisposed)
            {
                IsDisposed = true;

                foreach (ITypedEdge e in Items)
                    if (e is IDisposable)
                        ((IDisposable)e).Dispose();

                foreach (ITypedEdge e in VolatileItems)
                {
                    Vertex.DeleteEdge(e.Edge);

                    if (e is IDisposable)
                        ((IDisposable)e).Dispose();
                }

                foreach (ILineDecoratorBase line in DiagramFromLines)
                    if (line.ToItem != null)
                        line.ToItem.DiagramToLines.Remove(line);

                DiagramFromLines.Clear();

                foreach (IUXItem e in Decorators)
                    if (e is IDisposable)
                        ((IDisposable)e).Dispose();

                GraphChangeTrigger.RemoveListener(graphChangeListenerEdge);
                graphChangeListenerEdge = null;

                TypedEdge.RemoveFromDictionary(this);
            }
        }

        public Dictionary<IUXItem, List<ILineDecoratorBase>> GetDiagramLinesToDiagramItemDictionary()
        {
            if (needRebuildDiagramLinesDictionary)
                RebuidDiagramLinesDictionary();

            return DiagramLinesToDiagramItemDictionary;
        }

        public Dictionary<IVertex, List<ILineDecoratorBase>> GetDiagramLinesBaseEdgeToDictionary()
        {
            if (needRebuildDiagramLinesDictionary)
                RebuidDiagramLinesDictionary();

            return DiagramLinesBaseEdgeToDictionary;
        }

        public virtual void RemoveFromCanvas()
        {
            if (ParentItem is IUXContainer && !(ParentItem is IUXMultiContainerItem))
            {
                IUXContainer PerentItem_UXContainer = (IUXContainer)ParentItem;

                PerentItem_UXContainer.Canvas.Children.Remove(this);
            }
            else
                OwningVisualiser.Canvas.Children.Remove(this);

            Unselect();

            foreach (ILineDecoratorBase line in DiagramFromLines)
                line.RemoveFromCanvas();

            foreach (ILineDecoratorBase l in DiagramToLines)
                l.RemoveFromCanvas();
        }

        public void AddDiagramLineObject(IUXItem toItem, ILineDecoratorBase newline, bool AddDecoratorVertex)
        {
            if (toItem == null)
                return;

            newline.OwningVisualiser = this.OwningVisualiser;

            if (newline.UXTemplate != null && AddDecoratorVertex)
            {
                IVertex DecoratorVertex = ((UXDecoratorTemplate)newline.UXTemplate).DecoratorVertex;                

                UXVisualiser.AddEdgesFromDefintion(newline.Vertex, DecoratorVertex);
            }

            if (newline.FromDiagramItem is UXItem previousFromItem
                && previousFromItem != this)
            {
                previousFromItem.DiagramFromLines.Remove(newline);
                previousFromItem.needRebuildDiagramLinesDictionary = true;
            }

            IUXItem previousToItem = newline.ToItem;
            if (previousToItem != null && previousToItem != toItem)
            {
                previousToItem.DiagramToLines.Remove(newline);
                needRebuildDiagramLinesDictionary = true;
            }

            newline.FromDiagramItem = this;
            newline.ToItem = toItem;

            newline.AddToCanvas();

            if (!DiagramFromLines.Contains(newline))
            {
                DiagramFromLines.Add(newline);
                needRebuildDiagramLinesDictionary = true;
            }

            if (!toItem.DiagramToLines.Contains(newline))
                toItem.DiagramToLines.Add(newline);

            if (OwningVisualiser is UXVisualiser owningUxVisualiser &&
                owningUxVisualiser.SuspendAutomaticDiagramLineUpdates)
                return;

            UpdateDiagramLines(toItem);
        }

        public void RemoveDiagramLine(ILineDecoratorBase line)
        {
            needRebuildDiagramLinesDictionary = true;

            IUXItem previousToItem = line.ToItem;
            DiagramFromLines.Remove(line);
            if (previousToItem != null)
                previousToItem.DiagramToLines.Remove(line);

            if (line.OwningVisualiser != null)
                line.RemoveFromCanvas();

            IEdge decoratorEdge = line.Edge;
            line.Dispose();
            Vertex.DeleteEdge(decoratorEdge);

            if (previousToItem != null &&
                !object.ReferenceEquals(this, previousToItem))
            {
                UpdateIncidentDiagramLinePorts(previousToItem);
            }
        }

        public virtual void Select()
        {
            if (IsSelected)
                return;

            IsSelected = true;

            GeneralUtil.SetPropertyIfPresent(this.Content, "Foreground", GetBackgroundBrush());

            Panel.SetZIndex(this, 99999);

            Point thisLeftTop = TranslatePoint(new Point(0, 0), OwningVisualiser.Canvas);

            double left = thisLeftTop.X; // Canvas.GetLeft(this);
            double top = thisLeftTop.Y; //Canvas.GetTop(this);
            double right = left + ActualWidth;
            double bottom = top + ActualHeight;
            double width = ActualWidth;
            double height = ActualHeight;

            AddAnchor(ClickTargetEnum.AnchorLeftTop, left - AnchorSize, top - AnchorSize);
            AddAnchor(ClickTargetEnum.AnchorMiddleTop, left - AnchorSize / 2 + width / 2, top - AnchorSize);
            AddAnchor(ClickTargetEnum.AnchorRightTop_CreateDiagramLine, right, top - AnchorSize);

            AddAnchor(ClickTargetEnum.AnchorLeftMiddle, left - AnchorSize, top - AnchorSize / 2 + height / 2);
            AddAnchor(ClickTargetEnum.AnchorRightMiddle, right, top - AnchorSize / 2 + height / 2);

            AddAnchor(ClickTargetEnum.AnchorLeftBottom, left - AnchorSize, bottom);
            AddAnchor(ClickTargetEnum.AnchorMiddleBottom, left - AnchorSize / 2 + width / 2, bottom);
            AddAnchor(ClickTargetEnum.AnchorRightBottom, right, bottom);
        }

        public virtual void Unselect()
        {
            IsSelected = false;

            GeneralUtil.SetPropertyIfPresent(this.Content, "Foreground", GetForegroundBrush());

            Panel.SetZIndex(this, 0);

            foreach (UIElement e in Anchors)
                OwningVisualiser.Canvas.Children.Remove(e);

            Anchors.Clear();
        }

        public virtual void Highlight()
        {
            IsHighlighted = true;

            Panel.SetZIndex(this, 99998);

            NotifyMiniaturesHighlightChanged();
        }

        public virtual void Unhighlight()
        {
            IsHighlighted = false;

            Panel.SetZIndex(this, 0);

            if (IsSelected)
                Select();
            else
                Unselect();

            NotifyMiniaturesHighlightChanged();
        }

        protected void NotifyMiniaturesHighlightChanged()
        {
            UXVisualiser visualiser =
                OwningVisualiser as UXVisualiser;

            if (visualiser == null)
                return;

            visualiser.NotifyMiniaturesHighlightChanged();
        }

        public void MoveItem(double x, double y, bool onlyAnchors)
        {
            Position position = Position;

            if (position == null)
                return;

            if (!(ParentItem is IUXVisualiser) && ParentItem != null && !onlyAnchors)
            {
                Point localCanvasPosition =
                    OwningVisualiser.Canvas.TranslatePoint(
                        new Point(x, y),
                        ((IUXContainer)ParentItem).Canvas);

                x = localCanvasPosition.X;
                y = localCanvasPosition.Y;
            }

            bool deferGraphPositionPersistence =
                !onlyAnchors &&
                OwningVisualiser is UXVisualiser owningUxVisualiserForPositionPersistence &&
                owningUxVisualiserForPositionPersistence.IsItemMoveGraphInteractionActive;

            double currentX = deferGraphPositionPersistence ? Canvas.GetLeft(this) : position.X;
            double currentY = deferGraphPositionPersistence ? Canvas.GetTop(this) : position.Y;

            if (double.IsNaN(currentX))
                currentX = position.X;

            if (double.IsNaN(currentY))
                currentY = position.Y;

            double deltax = currentX - x;
            double deltay = currentY - y;

            if (!onlyAnchors)
            {
                if (!deferGraphPositionPersistence)
                {
                    ////////////////////////////////////////
                    Interaction.BeginInteractionWithGraph();
                    position.X = x;
                    position.Y = y;
                    Interaction.EndInteractionWithGraph();
                    ////////////////////////////////////////
                }

                Canvas.SetLeft(this, x);
                Canvas.SetTop(this, y);
            }
            else
            {
                deltax = -x;
                deltay = -y;
            }

            foreach (UIElement a in Anchors)
            {
                Canvas.SetLeft(a, Canvas.GetLeft(a) - deltax);
                Canvas.SetTop(a, Canvas.GetTop(a) - deltay);
            }

            // During single-item drag we keep one open graph transaction and finish
            // parent reparenting on mouse up — skip forced layout + parent scan per move.
            bool deferHeavyWorkDuringItemDrag = deferGraphPositionPersistence;

            if (!deferHeavyWorkDuringItemDrag)
            {
                UpdateLayout();
            }

            if (deferHeavyWorkDuringItemDrag &&
                OwningVisualiser is UXVisualiser draggingUxVisualiser)
            {
                // Parent hit-testing and all connected line geometry are coalesced
                // to one update per render frame. UpdateDiagramLines already visits
                // sub-items, so the old separate sub-item pass was duplicate work.
                draggingUxVisualiser.RequestDraggedItemRenderUpdate(this);
            }
            else
            {
                OwningVisualiser.CheckAndUpdateItemParent(this, false);

                if (OwningVisualiser is UXVisualiser owningUxVisualiser)
                {
                    owningUxVisualiser
                        .RequestAllDiagramLineGeometryUpdate(
                            "item-moved");
                }
                else
                    UpdateDiagramLines();
            }
        }

        static public IUXItem GetUXItem(IItem parent, ITypedEdge i)
        {            
            if (parent is IUXContainer)
            {
                if (i is IUXItem)
                    return (IUXItem)i;
            }
            else
            {
                if (i is IUXDecorator)
                {
                    throw new Exception("decorator as item");
                    return (IUXItem)i;
                }
            }

            return null;
        }

        public void UpdateDiagramLinesInSubItems()
        {
            foreach (ITypedEdge _i in Items)
            {
                IUXItem i = GetUXItem(this, _i);

                if (i == null)
                    continue;

                i.UpdateDiagramLines();
            }
        }

        public void MoveAndResizeItem(double x_orginal, double y_orginal, double width, double height)
        {
            if (width < 0 || height < 0)
                return;

            double x = x_orginal;
            double y = y_orginal;

            if (!(ParentItem is IUXVisualiser) && ParentItem != null)
            {
                Point localCanvasPosition = OwningVisualiser.Canvas.TranslatePoint(new Point(x, y), ((IUXContainer)ParentItem).Canvas);

                x = localCanvasPosition.X;
                y = localCanvasPosition.Y;
            }

            Position position = this.Position;

            ////////////////////////////////////////
            Interaction.BeginInteractionWithGraph();
            //////////////////////////////////////// 

            try
            {
                position.X = x;
                position.Y = y;

                Canvas.SetLeft(this, x);
                Canvas.SetTop(this, y);

                Size size = Size;

                if (size == null)
                    size = SizeCreate();

                size.Width = width;
                size.Height = height;
            }
            finally
            {
                ////////////////////////////////////////
                Interaction.EndInteractionWithGraph();
                ////////////////////////////////////////
            }

            Width = width;
            Height = height;

            UpdateAnchors(x_orginal, y_orginal, width, height);

            //UpdateDiagramLines(); //On SizeChanged

            if (OwningVisualiser is UXVisualiser draggingUxVisualiser &&
                draggingUxVisualiser.IsItemMoveGraphInteractionActive)
            {
                draggingUxVisualiser.RequestDraggedItemRenderUpdate(this);
            }
            else
            {
                OwningVisualiser.CheckAndUpdateItemParent(this, true);

                if (OwningVisualiser is UXVisualiser owningUxVisualiser)
                {
                    owningUxVisualiser
                        .RequestAllDiagramLineGeometryUpdate(
                            "item-resized");
                }
                else
                    UpdateDiagramLines();
            }
        }

        public void AddToSelectedEdges()
        {
            ////////////////////////////////////////
            Interaction.BeginInteractionWithGraph();
            //////////////////////////////////////// 

            //EdgeHelper.AddEdgeVertexEdgeByEdgeVertex(OwningVisualiser.Vertex.Get(false, "SelectedEdges:"), Vertex.Get(false, "BaseEdge:")); // we can have alg here that gets ShowSelectedEdgesBaseEdge:

            EdgeHelper.AddEdgeVertex(OwningVisualiser.Vertex.Get(false, "SelectedEdges:"), Edge.From, Edge.Meta, Edge.To);

            ////////////////////////////////////////
            Interaction.EndInteractionWithGraph();
            //////////////////////////////////////// 
        }

        /////// NON PUBLIC:        

        protected virtual INoInEdgeInOutVertexVertex VertexChange(IExecution exe)
        {
            if (ForceVertexChangeOff)
                return exe.Stack;

            bool do_ViewAttributesUpdated = false;

            IVertex changedVertex = exe.Stack.Get(false, @"event:\ChangedVertex:");

            if (changedVertex != null)
            {
                bool trigger = false;

                foreach (string s in SubVertexesTriggeringItemVisualUpdate)
                    if (GraphUtil.ExistQueryIn(changedVertex, s, null))
                        trigger = true;

                if (trigger)
                    do_ViewAttributesUpdated = true;
            }

            //

            IVertex baseEdgeTo = BaseEdgeTo;

            if (ShouldRemoveItemAfterBaseEdgeTargetDisposed(exe.Stack, baseEdgeTo))
            {
                if (OwningVisualiser is UXVisualiser uxVisualiser)
                    uxVisualiser.RemoveUXItem(this);

                return exe.Stack;
            }

            if (IsVertexChange(exe.Stack, baseEdgeTo))
                BaseEdgeToUpdated();

            bool edgeWasRemovedFromBaseEdgeTo = false;
            bool edgeAddedToBaseEdgeTo = IsEdgeAddedTo(exe.Stack, baseEdgeTo);
            List<IVertex> removedEdges = GetEdgesRemovedFrom(exe.Stack, baseEdgeTo);

            if (removedEdges.Count > 0)
                edgeWasRemovedFromBaseEdgeTo = true;

            bool willSyncDiagramLines =
                (edgeWasRemovedFromBaseEdgeTo || edgeAddedToBaseEdgeTo)
                && CanAutomaticallyAddEdges;

            foreach (IVertex edgeVertex in removedEdges)
            {
                IVertex removedEdgeMeta =
                    edgeVertex.Get(false, "Meta:");
                IVertex removedEdgeTo =
                    edgeVertex.Get(false, "To:");

                bool hasExcess = HasExcessDiagramLineForRemovedEdge(
                    removedEdgeMeta,
                    removedEdgeTo,
                    out _,
                    out _);

                if (!hasExcess)
                    continue;

                ILineDecoratorBase toRemove = null;

                foreach (ILineDecoratorBase line in DiagramFromLines)
                {
                    IEdge lineBaseEdge = line.BaseEdge;
                    if (lineBaseEdge.Meta == removedEdgeMeta
                        && lineBaseEdge.To == removedEdgeTo)
                    {
                        toRemove = line;
                    }
                }

                if (toRemove != null)
                    RemoveDiagramLine(toRemove);
            }

            if (willSyncDiagramLines)
                OwningVisualiser.CheckAndUpdateDiagramLinesForItem(this);

            if (IsVertexChangeOrEdgeAddedRemovedDisposedByMetaAndFrom(exe.Stack, Vertex, "BackgroundColor")
                || IsVertexChangeOrEdgeAddedRemovedDisposedByMetaAndFrom(exe.Stack, Vertex, "ForegroundColor")
                || IsVertexChangeOrEdgeAddedRemovedDisposedByMetaAndFrom(exe.Stack, Vertex, "BorderColor")
                || IsVertexChangeOrEdgeAddedRemovedDisposedByMetaAndFrom(exe.Stack, Vertex, "Red")
                || IsVertexChangeOrEdgeAddedRemovedDisposedByMetaAndFrom(exe.Stack, Vertex, "Green")
                || IsVertexChangeOrEdgeAddedRemovedDisposedByMetaAndFrom(exe.Stack, Vertex, "Blue")
                || IsVertexChangeOrEdgeAddedRemovedDisposedByMetaAndFrom(exe.Stack, Vertex, "Opacity"))
                do_ViewAttributesUpdated = true;

            if (IsEdgeAddedTo(exe.Stack, Vertex))
                do_ViewAttributesUpdated = true;

            if (do_ViewAttributesUpdated)
                ViewAttributesUpdated();

            return exe.Stack;
        }

        bool HasExcessDiagramLineForRemovedEdge(
            IVertex removedEdgeMeta,
            IVertex removedEdgeTo,
            out int matchingDecoratorCount,
            out int matchingEdgeCount)
        {
            matchingDecoratorCount = 0;
            matchingEdgeCount = 0;

            if (removedEdgeMeta == null ||
                removedEdgeTo == null ||
                BaseEdgeTo == null)
                return true;

            foreach (ILineDecoratorBase line in DiagramFromLines)
            {
                IEdge lineBaseEdge = line.BaseEdge;

                if (lineBaseEdge != null &&
                    lineBaseEdge.Meta == removedEdgeMeta &&
                    lineBaseEdge.To == removedEdgeTo)
                    matchingDecoratorCount++;
            }

            matchingEdgeCount = GraphUtil.GetQueryOutCount(
                BaseEdgeTo,
                removedEdgeMeta,
                removedEdgeTo);

            return matchingDecoratorCount > matchingEdgeCount;
        }

        private bool ShouldRemoveItemAfterBaseEdgeTargetDisposed(IVertex stack, IVertex baseEdgeTo)
        {
            if (OwningVisualiser == null || IsDisposed)
                return false;

            IVertex edgeStub = Vertex != null ? Vertex.Get(false, "BaseEdge:") : null;
            if (edgeStub == null)
                return false;

            if (baseEdgeTo != null && baseEdgeTo.DisposedState != DisposeStateEnum.Live)
                return true;

            foreach (IEdge ev in stack.GetAll(false, "event:"))
            {
                IVertex eventVertex = ev.To;
                IVertex type = eventVertex.Get(false, "Type:");
                if (type == null)
                    continue;

                bool isRelevantEventType =
                    GraphUtil.GetValueAndCompareStrings(type, "OutputEdgeRemoved")
                    || GraphUtil.GetValueAndCompareStrings(type, "OutputEdgeDisposed");

                if (!isRelevantEventType)
                    continue;

                IVertex edge = eventVertex.Get(false, "Edge:");
                if (edge == null)
                    continue;

                IVertex edgeFrom = edge.Get(false, "From:");
                IVertex edgeMeta = edge.Get(false, "Meta:");

                if (edgeFrom == edgeStub && GraphUtil.GetValueAndCompareStrings(edgeMeta, "To"))
                {
                    // Parse can remap BaseEdge:\To: to a new live vertex in the same
                    // transaction. The old To removal must not destroy the UX item.
                    if (baseEdgeTo != null && baseEdgeTo.DisposedState == DisposeStateEnum.Live)
                        continue;

                    return true;
                }
            }

            return false;
        }

        // OPTIMISATION START

        Dictionary<IUXItem, List<ILineDecoratorBase>> DiagramLinesToDiagramItemDictionary = new Dictionary<IUXItem, List<ILineDecoratorBase>>();
        Dictionary<IVertex, List<ILineDecoratorBase>> DiagramLinesBaseEdgeToDictionary = new Dictionary<IVertex, List<ILineDecoratorBase>>();

        bool needRebuildDiagramLinesDictionary = true;

        void ClearDiagramLines()
        {
            DiagramLinesToDiagramItemDictionary.Clear();
            DiagramLinesBaseEdgeToDictionary.Clear();

            needRebuildDiagramLinesDictionary = true;
        }

        void RebuidDiagramLinesDictionary()
        {
            DiagramLinesToDiagramItemDictionary.Clear();
            DiagramLinesBaseEdgeToDictionary.Clear();

            foreach (ILineDecoratorBase line in DiagramFromLines)
            {
                IUXItem toDiagramItem = line.ToItem;

                if (DiagramLinesToDiagramItemDictionary.TryGetValue(
                    toDiagramItem,
                    out List<ILineDecoratorBase> toItemLines))
                {
                    toItemLines.Add(line);
                }
                else
                {
                    DiagramLinesToDiagramItemDictionary.Add(
                        toDiagramItem,
                        new List<ILineDecoratorBase> {line});
                }

                IVertex baseEdgeTo = line.BaseEdgeTo;

                if (DiagramLinesBaseEdgeToDictionary.TryGetValue(
                    baseEdgeTo,
                    out List<ILineDecoratorBase> baseEdgeToLines))
                {
                    baseEdgeToLines.Add(line);
                }
                else
                {
                    DiagramLinesBaseEdgeToDictionary.Add(
                        baseEdgeTo,
                        new List<ILineDecoratorBase> {line});
                }
            }

            needRebuildDiagramLinesDictionary = false;
        }

        // OPTIMISATION END

        public void AddAsToMetaLine(ILineDecoratorBase line) // metaextendedline uses that
        {
            if (!DiagramToAsMetaLines.Contains(line))
                DiagramToAsMetaLines.Add(line);
        }

        internal void RemoveAsToMetaLine(ILineDecoratorBase line)
        {
            DiagramToAsMetaLines.Remove(line);
        }

        public virtual void BaseEdgeToUpdated() { }

        public virtual void ViewAttributesUpdated()
        {
            Size size = Size;

            if (size != null)
            {
                Width = size.Width;
                Height = size.Height;
            }

            //

            GeneralUtil.SetPropertyIfPresent(this.Content, "Foreground", GetForegroundBrush());

            //

            BorderBrush = GetBorderBrush();
        }

        protected void UpdateDiagramLines(IUXItem toItem)
        {
            if (toItem == null ||
                toItem.OwningVisualiser == null)
                return;

            if (!object.ReferenceEquals(this, toItem))
            {
                UpdateIncidentDiagramLinePorts(toItem);
                return;
            }

            Dictionary<IUXItem, List<ILineDecoratorBase>> DiagramLinesToDiagramItemDictionary = GetDiagramLinesToDiagramItemDictionary();
            List<ILineDecoratorBase> sameToItemLines;
            if (!DiagramLinesToDiagramItemDictionary.TryGetValue(
                toItem,
                out sameToItemLines))
                sameToItemLines = new List<ILineDecoratorBase>();

            Dictionary<IUXItem, List<ILineDecoratorBase>> toItemDiagramLinesToDiagramItemDictionary = toItem.GetDiagramLinesToDiagramItemDictionary();
            List<ILineDecoratorBase> sameFromItemLinesTo;
            if (!toItemDiagramLinesToDiagramItemDictionary.TryGetValue(
                this,
                out sameFromItemLinesTo))
                sameFromItemLinesTo = new List<ILineDecoratorBase>();

            int allCnt =
                sameToItemLines.Count() +
                sameFromItemLinesTo.Count();

            int cnt = 0;

            if (toItem == this)
                allCnt = allCnt / 2;

            foreach (ILineDecoratorBase l in sameToItemLines)
            {
                Point start = GetTimedLineAnchorLocation(
                    this,
                    toItem,
                    allCnt,
                    cnt,
                    toItem == this);

                Point end = GetTimedLineAnchorLocation(
                    toItem,
                    this,
                    allCnt,
                    cnt,
                    false);

                if (toItem == this)
                {
                    // Elbow must be in OwningVisualiser.Canvas space, same as start/end.
                    // Canvas.GetLeft/GetTop are parent-local; after nesting that is not
                    // the line canvas, so the self-relation hung at the top of the diagram.
                    Point visualiserLeftTop = new Point(Canvas.GetLeft(this), Canvas.GetTop(this));
                    try
                    {
                        if (OwningVisualiser != null && OwningVisualiser.Canvas != null)
                            visualiserLeftTop = TranslatePoint(new Point(0, 0), OwningVisualiser.Canvas);
                    }
                    catch
                    {
                    }

                    double selfRelationX = visualiserLeftTop.X + this.ActualWidth + 25 * (allCnt - cnt);
                    double selfRelationY = visualiserLeftTop.Y - 25 * (allCnt - cnt);

                    l.SetPosition(start.X, start.Y, end.X, end.Y, true, selfRelationX, selfRelationY);
                }
                else
                {
                    l.SetPosition(start.X, start.Y, end.X, end.Y, false, 0, 0);
                }

                cnt++;
            }

            foreach (ILineDecoratorBase l in sameFromItemLinesTo)
            {
                Point end = GetTimedLineAnchorLocation(
                    this,
                    toItem,
                    allCnt,
                    cnt,
                    false);

                Point start = GetTimedLineAnchorLocation(
                    toItem,
                    this,
                    allCnt,
                    cnt,
                    false);

                if (toItem != this)
                {
                    l.SetPosition(start.X, start.Y, end.X, end.Y, false, 0, 0);
                }

                cnt++;
            }
        }

        enum DiagramLinePortSide
        {
            Left,
            Right,
            Top,
            Bottom
        }

        void UpdateIncidentDiagramLinePorts(IUXItem relatedItem)
        {
            HashSet<ILineDecoratorBase> lines =
                new HashSet<ILineDecoratorBase>();

            AddNonSelfIncidentDiagramLines(this, lines);
            AddNonSelfIncidentDiagramLines(relatedItem, lines);

            foreach (ILineDecoratorBase line in lines)
            {
                IUXItem fromItem = line.FromDiagramItem;
                IUXItem toItem = line.ToItem;

                if (fromItem == null ||
                    toItem == null ||
                    object.ReferenceEquals(fromItem, toItem))
                {
                    continue;
                }

                Point start = GetAllocatedDiagramLinePort(
                    fromItem,
                    toItem,
                    line);
                Point end = GetAllocatedDiagramLinePort(
                    toItem,
                    fromItem,
                    line);

                if (DiagramLinePositionLog.ShouldLogPair(fromItem, toItem) ||
                    DiagramLinePositionLog.ShouldLogPair(this, relatedItem))
                {
                    DiagramLinePositionLog.Write(
                        "UpdateIncidentDiagramLinePorts owner=" +
                        DiagramLinePositionLog.DescribeItem(this) +
                        " related=" +
                        DiagramLinePositionLog.DescribeItem(relatedItem) +
                        " from=" +
                        DiagramLinePositionLog.DescribeItem(fromItem) +
                        " to=" +
                        DiagramLinePositionLog.DescribeItem(toItem) +
                        " start=" +
                        DiagramLinePositionLog.FormatPoint(start) +
                        " end=" +
                        DiagramLinePositionLog.FormatPoint(end));
                }

                line.SetPosition(
                    start.X,
                    start.Y,
                    end.X,
                    end.Y,
                    false,
                    0,
                    0);
            }
        }

        internal static int GetDiagramLinePortGroupCount(
            IUXItem endpointItem,
            ILineDecoratorBase line)
        {
            if (endpointItem == null ||
                line == null ||
                line.FromDiagramItem == null ||
                line.ToItem == null)
            {
                return 0;
            }

            if (object.ReferenceEquals(
                    line.FromDiagramItem,
                    line.ToItem))
            {
                UXItem concreteEndpointItem =
                    endpointItem as UXItem;
                if (concreteEndpointItem == null)
                    return 0;

                return concreteEndpointItem.DiagramFromLines.Count(
                    candidate => candidate != null &&
                        object.ReferenceEquals(
                            candidate.FromDiagramItem,
                            endpointItem) &&
                        object.ReferenceEquals(
                            candidate.ToItem,
                            endpointItem));
            }

            IUXItem peerItem = object.ReferenceEquals(
                line.FromDiagramItem,
                endpointItem)
                ? line.ToItem
                : line.FromDiagramItem;

            if (peerItem == null)
                return 0;

            DiagramLinePortSide side = GetDiagramLinePortSide(
                endpointItem,
                peerItem);

            return GetDiagramLinePortGroup(
                endpointItem,
                side).Count;
        }

        static void AddNonSelfIncidentDiagramLines(
            IUXItem item,
            ISet<ILineDecoratorBase> lines)
        {
            UXItem concreteItem = item as UXItem;
            if (concreteItem == null ||
                lines == null)
            {
                return;
            }

            foreach (ILineDecoratorBase line in
                concreteItem.DiagramFromLines)
            {
                AddNonSelfDiagramLine(line, lines);
            }

            foreach (ILineDecoratorBase line in
                concreteItem.DiagramToLines)
            {
                AddNonSelfDiagramLine(line, lines);
            }
        }

        static void AddNonSelfDiagramLine(
            ILineDecoratorBase line,
            ISet<ILineDecoratorBase> lines)
        {
            if (line == null ||
                line.FromDiagramItem == null ||
                line.ToItem == null ||
                object.ReferenceEquals(
                    line.FromDiagramItem,
                    line.ToItem))
            {
                return;
            }

            lines.Add(line);
        }

        static Point GetAllocatedDiagramLinePort(
            IUXItem endpointItem,
            IUXItem peerItem,
            ILineDecoratorBase line)
        {
            DiagramLinePortSide side = GetDiagramLinePortSide(
                endpointItem,
                peerItem);
            List<ILineDecoratorBase> portGroup =
                GetDiagramLinePortGroup(endpointItem, side);
            int lineIndex = portGroup.IndexOf(line);

            if (lineIndex < 0)
            {
                lineIndex = 0;
                portGroup = new List<ILineDecoratorBase>
                {
                    line
                };
            }

            Point allocatedPort = endpointItem.GetLineAnchorLocation(
                peerItem,
                false,
                new Point(),
                portGroup.Count,
                lineIndex,
                false);

            if (DiagramLinePositionLog.ShouldLogPair(endpointItem, peerItem))
            {
                DiagramLinePositionLog.Write(
                    "GetAllocatedDiagramLinePort endpoint=" +
                    DiagramLinePositionLog.DescribeItem(endpointItem) +
                    " peer=" +
                    DiagramLinePositionLog.DescribeItem(peerItem) +
                    " side=" + side +
                    " groupCount=" + portGroup.Count +
                    " lineIndex=" + lineIndex +
                    " port=" +
                    DiagramLinePositionLog.FormatPoint(allocatedPort));
            }

            return allocatedPort;
        }

        static List<ILineDecoratorBase> GetDiagramLinePortGroup(
            IUXItem endpointItem,
            DiagramLinePortSide requiredSide)
        {
            HashSet<ILineDecoratorBase> allLines =
                new HashSet<ILineDecoratorBase>();
            AddNonSelfIncidentDiagramLines(endpointItem, allLines);

            List<ILineDecoratorBase> result =
                new List<ILineDecoratorBase>();

            foreach (ILineDecoratorBase line in allLines)
            {
                IUXItem peerItem = object.ReferenceEquals(
                    line.FromDiagramItem,
                    endpointItem)
                    ? line.ToItem
                    : line.FromDiagramItem;

                if (peerItem == null ||
                    GetDiagramLinePortSide(
                        endpointItem,
                        peerItem) != requiredSide)
                {
                    continue;
                }

                result.Add(line);
            }

            result.Sort(
                (first, second) => CompareDiagramLinePortOrder(
                    endpointItem,
                    requiredSide,
                    first,
                    second));
            return result;
        }

        static int CompareDiagramLinePortOrder(
            IUXItem endpointItem,
            DiagramLinePortSide side,
            ILineDecoratorBase first,
            ILineDecoratorBase second)
        {
            double firstProjection = GetDiagramLinePeerProjection(
                endpointItem,
                side,
                first);
            double secondProjection = GetDiagramLinePeerProjection(
                endpointItem,
                side,
                second);
            int projectionComparison = firstProjection.CompareTo(
                secondProjection);

            if (projectionComparison != 0)
                return projectionComparison;

            string firstRemoteVertexId =
                GetDiagramLineRemoteVertexId(
                    endpointItem,
                    first);
            string secondRemoteVertexId =
                GetDiagramLineRemoteVertexId(
                    endpointItem,
                    second);
            int comparison = string.CompareOrdinal(
                firstRemoteVertexId,
                secondRemoteVertexId);

            if (comparison != 0)
                return comparison;

            return string.CompareOrdinal(
                GetDiagramLineVertexId(first),
                GetDiagramLineVertexId(second));
        }

        static double GetDiagramLinePeerProjection(
            IUXItem endpointItem,
            DiagramLinePortSide side,
            ILineDecoratorBase line)
        {
            IUXItem peerItem = GetDiagramLinePeerItem(
                endpointItem,
                line);
            Rect peerBounds;

            if (endpointItem == null ||
                endpointItem.OwningVisualiser == null ||
                endpointItem.OwningVisualiser.Canvas == null ||
                peerItem == null ||
                !DiagramLineRouter.TryGetVisibleBounds(
                    peerItem,
                    endpointItem.OwningVisualiser.Canvas,
                    out peerBounds))
            {
                return 0;
            }

            if (side == DiagramLinePortSide.Top ||
                side == DiagramLinePortSide.Bottom)
            {
                return peerBounds.Left + peerBounds.Width / 2;
            }

            return peerBounds.Top + peerBounds.Height / 2;
        }

        static string GetDiagramLineRemoteVertexId(
            IUXItem endpointItem,
            ILineDecoratorBase line)
        {
            IUXItem remoteItem = GetDiagramLinePeerItem(
                endpointItem,
                line);

            return remoteItem == null || remoteItem.Vertex == null
                ? string.Empty
                : GraphUtil.GetVertexIdString(remoteItem.Vertex);
        }

        static IUXItem GetDiagramLinePeerItem(
            IUXItem endpointItem,
            ILineDecoratorBase line)
        {
            if (line == null)
                return null;

            return object.ReferenceEquals(
                line.FromDiagramItem,
                endpointItem)
                ? line.ToItem
                : line.FromDiagramItem;
        }

        static string GetDiagramLineVertexId(
            ILineDecoratorBase line)
        {
            return line == null || line.Vertex == null
                ? string.Empty
                : GraphUtil.GetVertexIdString(line.Vertex);
        }

        static DiagramLinePortSide GetDiagramLinePortSide(
            IUXItem endpointItem,
            IUXItem peerItem)
        {
            Point anchor = endpointItem.GetLineAnchorLocation(
                peerItem,
                false,
                new Point(),
                1,
                0,
                false);

            Rect bounds;
            if (endpointItem.OwningVisualiser == null ||
                endpointItem.OwningVisualiser.Canvas == null ||
                !DiagramLineRouter.TryGetVisibleBounds(
                    endpointItem,
                    endpointItem.OwningVisualiser.Canvas,
                    out bounds))
            {
                return DiagramLinePortSide.Top;
            }

            double leftDistance = Math.Abs(anchor.X - bounds.Left);
            double rightDistance = Math.Abs(anchor.X - bounds.Right);
            double topDistance = Math.Abs(anchor.Y - bounds.Top);
            double bottomDistance = Math.Abs(anchor.Y - bounds.Bottom);
            double minimumDistance = Math.Min(
                Math.Min(leftDistance, rightDistance),
                Math.Min(topDistance, bottomDistance));

            if (topDistance == minimumDistance)
                return DiagramLinePortSide.Top;
            if (bottomDistance == minimumDistance)
                return DiagramLinePortSide.Bottom;
            if (leftDistance == minimumDistance)
                return DiagramLinePortSide.Left;

            return DiagramLinePortSide.Right;
        }
        Point GetTimedLineAnchorLocation(
            IUXItem fromItem,
            IUXItem toItem,
            int toItemDiagramLinesCount,
            int toItemDiagramLineNumber,
            bool isSelfStart)
        {
            Point point = fromItem.GetLineAnchorLocation(
                toItem,
                false,
                new Point(),
                toItemDiagramLinesCount,
                toItemDiagramLineNumber,
                isSelfStart);
            return point;
        }

        internal void UpdateOwnedDiagramLines()
        {
            HashSet<IUXItem> updatedTargets =
                new HashSet<IUXItem>();

            foreach (ILineDecoratorBase line in DiagramFromLines)
            {
                IUXItem target = line.ToItem;

                if (target == null ||
                    !updatedTargets.Add(target))
                {
                    continue;
                }

                UpdateDiagramLines(target);
            }
        }

        internal void UpdateDiagramLinesToTarget(IUXItem toItem)
        {
            if (toItem == null)
                return;

            UpdateDiagramLines(toItem);
        }

        internal void CollectIncidentDiagramLines(
            ICollection<ILineDecoratorBase> lines)
        {
            if (lines == null)
                return;

            foreach (ILineDecoratorBase line in DiagramFromLines)
            {
                if (line != null)
                    lines.Add(line);
            }

            foreach (ILineDecoratorBase line in DiagramToLines)
            {
                if (line != null)
                    lines.Add(line);
            }
        }

        public void UpdateDiagramLines()
        {
            foreach (ILineDecoratorBase m in DiagramToAsMetaLines)
                m.UpdateMetaPosition();

            HashSet<IUXItem> updatedItems = new HashSet<IUXItem>();

            foreach (ILineDecoratorBase line in DiagramFromLines)
            {
                if (!updatedItems.Contains(line.ToItem))
                {
                    UpdateDiagramLines(line.ToItem);
                    updatedItems.Add(line.ToItem);
                }
            }

            foreach (ILineDecoratorBase l in DiagramToLines)
            {
                if (!updatedItems.Contains(l.FromDiagramItem))
                {
                    UpdateDiagramLines(l.FromDiagramItem);
                    updatedItems.Add(l.FromDiagramItem);
                }
            }

            IUXContainer container = this as IUXContainer;
            if (container?.Canvas != null
                && (!(this is IUXMultiContainerSubItem multiContainerSubItem)
                    || !multiContainerSubItem.SubItemsNotVisible))
            {
                foreach (UIElement child in container.Canvas.Children)
                {
                    if (!(child is IUXItem childItem))
                        continue;

                    childItem.UpdateDiagramLines();
                }
            }
        }

        public void HighlightThisAndAllConectedByDiagramLine()
        {
            Highlight();

            foreach (ILineDecoratorBase line in DiagramFromLines)
            {
                line.Highlight();
                line.ToItem.Highlight();
            }

            foreach (ILineDecoratorBase l in DiagramToLines)
            {
                l.Highlight();
                l.FromDiagramItem.Highlight();
            }
        }

        public void UnhighlightThisAndAllConectedByDiagramLine()
        {
            Unhighlight();

            foreach (ILineDecoratorBase line in DiagramFromLines)
            {
                line.Unhighlight();
                line.ToItem.Unhighlight();
            }

            foreach (ILineDecoratorBase l in DiagramToLines)
            {
                l.Unhighlight();
                l.FromDiagramItem.Unhighlight();
            }
        }

        private void UXItem_MouseLeave(object sender, MouseEventArgs e)
        {            
            if (OwningVisualiser.IsDrawingOrMovingLine == false && OwningVisualiser.IsSelecting == false)
                UnhighlightThisAndAllConectedByDiagramLine();
        }

        //private void UXItem_MouseEnter(object sender, MouseEventArgs e)
        public void UXItem_MouseEnter(object sender, MouseEventArgs e)
        {            
            OwningVisualiser.UnhighlightAllSelectedEdges();

            if (OwningVisualiser.IsDrawingOrMovingLine == false && OwningVisualiser.IsSelecting == false)
                HighlightThisAndAllConectedByDiagramLine();
        }

        private bool CanAutomaticallyAddEdges = true;

        public void RemoveFromSelectedEdges()
        {
            ////////////////////////////////////////
            Interaction.BeginInteractionWithGraph();
            //////////////////////////////////////// 

            GraphUtil.DeleteEdgeByToVertex(OwningVisualiser.Vertex.Get(false, "SelectedEdges:"), Vertex.Get(false, "BaseEdge:"));

            ////////////////////////////////////////
            Interaction.EndInteractionWithGraph();
            //////////////////////////////////////// 
        }

        protected void MouseLeftButtonDownHandler(object sender, MouseButtonEventArgs e)
        {            
            OwningVisualiser.SetFocus();

            OwningVisualiser.ClickPositionX_ItemCordinates = e.GetPosition(this).X;
            OwningVisualiser.ClickPositionY_ItemCordinates = e.GetPosition(this).Y;
         
            OwningVisualiser.ClickTarget = ClickTargetEnum.Item;
            OwningVisualiser.ClickedItem = this;

            if (Keyboard.IsKeyDown(Key.LeftCtrl) || Keyboard.IsKeyDown(Key.RightCtrl))
            {
                if (IsSelected)
                    RemoveFromSelectedEdges();
                else
                    AddToSelectedEdges();
            }
            else
            {
                if (IsSelected)
                    RemoveFromSelectedEdges();
                else
                {
                    OwningVisualiser.UnselectAllSelectedEdges();

                    AddToSelectedEdges();
                }
            }

            e.Handled = true;
        }

        protected void UpdateAnchor(ClickTargetEnum anchorType, double left, double top)
        {
            foreach (FrameworkElement r in Anchors)
                if (GetAnchorsClickTarget(r) == anchorType)
                {
                    Canvas.SetLeft(r, left);
                    Canvas.SetTop(r, top);

                    r.Width = AnchorSize;
                    r.Height = AnchorSize;
                }
        }

        protected FrameworkElement AddAnchor(ClickTargetEnum anchorType, double left, double top)
        {
            return AddAnchor(anchorType, left, top, null);
        }

        protected FrameworkElement AddAnchor(ClickTargetEnum anchorType, double left, double top, IUXItem subItem)
        {
            FrameworkElement r;            

            if (anchorType == ClickTargetEnum.AnchorRightTop_CreateDiagramLine
                || anchorType == ClickTargetEnum.AnchorRightTop_SubItem_CreateDiagramLine
                || anchorType == ClickTargetEnum.AnchorRightTop_MoveDiagramLine)
            {
                TextBox l = new TextBox();
                l.IsReadOnly = true;
                l.Focusable = false;
                l.BorderThickness = new Thickness(0);

                if (anchorType == ClickTargetEnum.AnchorRightTop_CreateDiagramLine
                    || anchorType == ClickTargetEnum.AnchorRightTop_SubItem_CreateDiagramLine)
                {
                    l.FontSize = 22;
                    l.Text = "*";
                    l.Padding = new Thickness(-2, -3.8, 0, 0);
                }

                if (anchorType == ClickTargetEnum.AnchorRightTop_MoveDiagramLine)
                {
                    l.Text = "*";
                    l.FontSize = 15;
                    l.Padding = new Thickness(-3.5, -3.7, 0, 0);

                    l.BorderBrush = (Brush)this.FindResource("0LightHighlightBrush");
                    l.BorderThickness = new Thickness(2);
                }

                l.FontFamily = new FontFamily("Times New Roman");

                l.Margin = new Thickness(0);

                l.Background = (Brush)FindResource("0SelectionBrush");
                l.Foreground = (Brush)FindResource("0BackgroundBrush");

                r = l;
            }
            else
            {
                r = new Rectangle();

                ((Rectangle)r).Fill = (Brush)FindResource("0SelectionBrush");
            }

            DecorateWithCursor(r);

            Canvas.SetLeft(r, left);
            Canvas.SetTop(r, top);

            r.Width = AnchorSize;
            r.Height = AnchorSize;

            SetAnchorsClickTarget(r, anchorType);

            if (subItem != null)
                SetAnchorsSubItem(r, subItem);


            Anchors.Add(r);

            r.MouseLeftButtonDown += AnchorMouseButtonDown;


            switch (anchorType)
            {
                case ClickTargetEnum.AnchorLeftTop:
                    SetAnchorsCursor(r, Cursors.SizeNWSE);
                    break;

                case ClickTargetEnum.AnchorMiddleTop:
                    SetAnchorsCursor(r, Cursors.SizeNS);
                    break;

                case ClickTargetEnum.AnchorRightTop_CreateDiagramLine:
                    SetAnchorsCursor(r, Cursors.Pen);
                    break;

                case ClickTargetEnum.AnchorRightTop_SubItem_CreateDiagramLine:
                    SetAnchorsCursor(r, Cursors.Pen);
                    break;

                case ClickTargetEnum.AnchorRightTop_MoveDiagramLine:
                    SetAnchorsCursor(r, Cursors.Pen);
                    break;

                case ClickTargetEnum.AnchorLeftMiddle:
                    SetAnchorsCursor(r, Cursors.SizeWE);
                    break;

                case ClickTargetEnum.AnchorRightMiddle:
                    SetAnchorsCursor(r, Cursors.SizeWE);
                    break;

                case ClickTargetEnum.AnchorLeftBottom:
                    SetAnchorsCursor(r, Cursors.SizeNESW);
                    break;

                case ClickTargetEnum.AnchorMiddleBottom:
                    SetAnchorsCursor(r, Cursors.SizeNS);
                    break;

                case ClickTargetEnum.AnchorRightBottom:
                    SetAnchorsCursor(r, Cursors.SizeNWSE);
                    break;
            }

            Panel.SetZIndex(r, 99999);

            OwningVisualiser.Canvas.Children.Add(r);

            return r;
        }

        //

        public FrameworkElement DecorateWithCursor(FrameworkElement e)
        {
            e.Tag = new CursorAndClickTarget();

            e.MouseEnter += R_MouseEnter;
            e.MouseLeave += R_MouseLeave;

            return e;
        }

        public void SetAnchorsCursor(FrameworkElement r, Cursor c)
        {
            ((CursorAndClickTarget)r.Tag).Cursor = c;
        }

        public void SetAnchorsClickTarget(FrameworkElement r, ClickTargetEnum c)
        {
            ((CursorAndClickTarget)r.Tag).ClickTarget = c;
        }

        public void SetAnchorsSubItem(FrameworkElement r, IUXItem i)
        {
            ((CursorAndClickTarget)r.Tag).SubItem = i;
        }

        public IUXItem GetAnchorsSubItem(FrameworkElement r)
        {
            return ((CursorAndClickTarget)r.Tag).SubItem;
        }

        public ClickTargetEnum GetAnchorsClickTarget(FrameworkElement r)
        {
            return ((CursorAndClickTarget)r.Tag).ClickTarget;
        }

        private void R_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
        {
            WpfUtil.SetCursor(Cursors.Arrow);
        }

        private void R_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
        {
            FrameworkElement rectangle = (FrameworkElement)sender;

            WpfUtil.SetCursor(((CursorAndClickTarget)rectangle.Tag).Cursor);
        }

        //

        public void AnchorMouseButtonDown(object sender, MouseButtonEventArgs e)
        {
            OwningVisualiser.ClickPositionX_ItemCordinates = e.GetPosition(this).X;
            OwningVisualiser.ClickPositionY_ItemCordinates = e.GetPosition(this).Y;

            OwningVisualiser.ClickPositionX_AnchorCordinates = e.GetPosition((IInputElement)sender).X;
            OwningVisualiser.ClickPositionY_AnchorCordinates = e.GetPosition((IInputElement)sender).Y;

            FrameworkElement anchor = (FrameworkElement)sender;

            OwningVisualiser.ClickTarget = GetAnchorsClickTarget(anchor);            

            OwningVisualiser.ClickedAnchor = anchor;

            if (OwningVisualiser.ClickTarget == ClickTargetEnum.AnchorRightTop_SubItem_CreateDiagramLine)
                OwningVisualiser.ClickedItem = GetAnchorsSubItem(anchor);
            else
                OwningVisualiser.ClickedItem = this;

            e.Handled = true;
        }

        protected virtual void UpdateAnchors(double left, double top, double width, double height)
        {
            double right = left + width;
            double bottom = top + height;

            UpdateAnchor(ClickTargetEnum.AnchorLeftTop, left - AnchorSize, top - AnchorSize);
            UpdateAnchor(ClickTargetEnum.AnchorMiddleTop, left - AnchorSize / 2 + width / 2, top - AnchorSize);
            UpdateAnchor(ClickTargetEnum.AnchorRightTop_CreateDiagramLine, right, top - AnchorSize);

            UpdateAnchor(ClickTargetEnum.AnchorLeftMiddle, left - AnchorSize, top - AnchorSize / 2 + height / 2);
            UpdateAnchor(ClickTargetEnum.AnchorRightMiddle, right, top - AnchorSize / 2 + height / 2);

            UpdateAnchor(ClickTargetEnum.AnchorLeftBottom, left - AnchorSize, bottom);
            UpdateAnchor(ClickTargetEnum.AnchorMiddleBottom, left - AnchorSize / 2 + width / 2, bottom);
            UpdateAnchor(ClickTargetEnum.AnchorRightBottom, right, bottom);
        }

        //

        // Returns true when toItem is one of this item's own ancestors
        // (used by GetLineAnchorLocation to aim a child->parent line at the
        // parent's TOP edge instead of its center, since the parent's center
        // sits inside the child).
        //
        // Previous implementation walked toItem.ParentItem while still
        // comparing against this.ParentItem on each step, which effectively
        // tested "do we share any ancestor?" and returned true for siblings
        // - causing sibling-to-sibling diagram lines to aim at the other
        // item's top edge instead of its center.
        bool IsInParentHierarchy(IItem toItem)
        {
            if (toItem == null)
                return false;

            IItem p = ParentItem;
            while (p != null)
            {
                if (p == toItem)
                    return true;
                p = p.ParentItem;
            }

            // Nested diagram items can sit on a container canvas even when
            // ParentItem still points at the visualiser.
            IUXItem toUxItem = toItem as IUXItem;
            return toUxItem != null &&
                DiagramLineRouter.IsNestedInContainer(toUxItem, this);
        }

        internal virtual bool SegmentCrossesVisibleInterior(
            Point start,
            Point end)
        {
            if (OwningVisualiser == null ||
                OwningVisualiser.Canvas == null)
            {
                return false;
            }

            Rect bounds;
            if (!DiagramLineRouter.TryGetVisibleBounds(
                    this,
                    OwningVisualiser.Canvas,
                    out bounds))
            {
                return false;
            }

            return DiagramLineRouter.PolylineIntersectsBounds(
                new[] { start, end },
                bounds);
        }

        public virtual Point GetLineAnchorLocation(IUXItem _toItem, bool useToPoint, Point toPoint, int toItemDiagramLinesCount, int toItemDiagramLineNumber, bool isSelfStart)
        {
            if (!(_toItem is FrameworkElement) || OwningVisualiser == null)
            {
                DiagramLinePositionLog.LogAnchorLocation(
                    this,
                    _toItem,
                    false,
                    new Point(),
                    new Point(),
                    this.ActualWidth,
                    this.ActualHeight,
                    0,
                    0,
                    new Point(),
                    new Point(),
                    toItemDiagramLinesCount,
                    toItemDiagramLineNumber,
                    "missing-input");
                return new Point();
            }

            FrameworkElement toItem = (FrameworkElement)_toItem;

            //

            Point toItemLeftTop = new Point();

            Point thisLeftTop = new Point();

            toItemLeftTop = toItem.TranslatePoint(new Point(0, 0), OwningVisualiser.Canvas);

            thisLeftTop = TranslatePoint(new Point(0, 0), OwningVisualiser.Canvas);

            //

            Point p = new Point();

            Point pTo = new Point();

            bool inParentHierarchy = false;

            if (!useToPoint && toItem != null)
            {
                inParentHierarchy = IsInParentHierarchy(_toItem);
                if (inParentHierarchy)
                {
                    pTo.X = toItemLeftTop.X + toItem.ActualWidth / 2;
                    pTo.Y = toItemLeftTop.Y;
                }
                else
                {
                    pTo.X = toItemLeftTop.X + toItem.ActualWidth / 2;
                    pTo.Y = toItemLeftTop.Y + toItem.ActualHeight / 2;
                }
            }
            else
                pTo = toPoint;



            double tX = thisLeftTop.X + this.ActualWidth / 2;
            double tY = thisLeftTop.Y + this.ActualHeight / 2;

            double testX = pTo.X - tX;
            double testY = pTo.Y - tY;

            if (testX == 0) testX = 0.001;
            if (testY == 0) testY = 0.001;

            if (toItemDiagramLinesCount > 1)
            {
                if (toItem == this)
                {
                    if (isSelfStart)
                    {
                        p.X = thisLeftTop.X + (((double)toItemDiagramLineNumber + 1) / ((double)toItemDiagramLinesCount + 1) * this.ActualWidth);
                        p.Y = tY - this.ActualHeight / 2;

                        DiagramLinePositionLog.LogAnchorLocation(
                            this,
                            _toItem,
                            inParentHierarchy,
                            thisLeftTop,
                            toItemLeftTop,
                            this.ActualWidth,
                            this.ActualHeight,
                            toItem.ActualWidth,
                            toItem.ActualHeight,
                            pTo,
                            p,
                            toItemDiagramLinesCount,
                            toItemDiagramLineNumber,
                            "self-start-multi");
                        return p;
                    }
                    else
                    {
                        p.X = tX + this.ActualWidth / 2;
                        p.Y = thisLeftTop.Y + (((double)(toItemDiagramLinesCount - toItemDiagramLineNumber)) / ((double)toItemDiagramLinesCount + 1) * this.ActualHeight);

                        DiagramLinePositionLog.LogAnchorLocation(
                            this,
                            _toItem,
                            inParentHierarchy,
                            thisLeftTop,
                            toItemLeftTop,
                            this.ActualWidth,
                            this.ActualHeight,
                            toItem.ActualWidth,
                            toItem.ActualHeight,
                            pTo,
                            p,
                            toItemDiagramLinesCount,
                            toItemDiagramLineNumber,
                            "self-end-multi");
                        return p;
                    }
                }

                if (testY <= 0 && Math.Abs(testX * this.ActualHeight) <= Math.Abs(testY * this.ActualWidth))
                {
                    p.X = thisLeftTop.X + (((double)toItemDiagramLineNumber + 1) / ((double)toItemDiagramLinesCount + 1) * this.ActualWidth);
                    p.Y = tY - this.ActualHeight / 2;
                }

                if (testY > 0 && Math.Abs(testX * this.ActualHeight) <= Math.Abs(testY * this.ActualWidth))
                {
                    p.X = thisLeftTop.X + (((double)toItemDiagramLineNumber + 1) / ((double)toItemDiagramLinesCount + 1) * this.ActualWidth);
                    p.Y = tY + this.ActualHeight / 2;
                }

                if (testX >= 0 && Math.Abs(testX * this.ActualHeight) >= Math.Abs(testY * this.ActualWidth))
                {
                    p.X = tX + this.ActualWidth / 2;
                    p.Y = thisLeftTop.Y + (((double)toItemDiagramLineNumber + 1) / ((double)toItemDiagramLinesCount + 1) * this.ActualHeight);
                }

                if (testX <= 0 && Math.Abs(testX * this.ActualHeight) >= Math.Abs(testY * this.ActualWidth))
                {
                    p.X = tX - this.ActualWidth / 2;
                    p.Y = thisLeftTop.Y + (((double)toItemDiagramLineNumber + 1) / ((double)toItemDiagramLinesCount + 1) * this.ActualHeight);
                }
            }
            else
            {
                if (toItem == this)
                {
                    if (isSelfStart)
                    {
                        p.X = tX;
                        p.Y = tY - this.ActualHeight / 2;

                        DiagramLinePositionLog.LogAnchorLocation(
                            this,
                            _toItem,
                            inParentHierarchy,
                            thisLeftTop,
                            toItemLeftTop,
                            this.ActualWidth,
                            this.ActualHeight,
                            toItem.ActualWidth,
                            toItem.ActualHeight,
                            pTo,
                            p,
                            toItemDiagramLinesCount,
                            toItemDiagramLineNumber,
                            "self-start");
                        return p;
                    }
                    else
                    {
                        p.X = tX + this.ActualWidth / 2;
                        p.Y = tY;

                        DiagramLinePositionLog.LogAnchorLocation(
                            this,
                            _toItem,
                            inParentHierarchy,
                            thisLeftTop,
                            toItemLeftTop,
                            this.ActualWidth,
                            this.ActualHeight,
                            toItem.ActualWidth,
                            toItem.ActualHeight,
                            pTo,
                            p,
                            toItemDiagramLinesCount,
                            toItemDiagramLineNumber,
                            "self-end");
                        return p;
                    }
                }

                if (testY <= 0 && Math.Abs(testX * this.ActualHeight) <= Math.Abs(testY * this.ActualWidth))
                {
                    p.X = tX - (this.ActualHeight / 2 * testX / testY);
                    p.Y = tY - this.ActualHeight / 2;
                }

                if (testY > 0 && Math.Abs(testX * this.ActualHeight) <= Math.Abs(testY * this.ActualWidth))
                {
                    p.X = tX + (this.ActualHeight / 2 * testX / testY);
                    p.Y = tY + this.ActualHeight / 2;
                }

                if (testX >= 0 && Math.Abs(testX * this.ActualHeight) >= Math.Abs(testY * this.ActualWidth))
                {
                    p.X = tX + this.ActualWidth / 2;
                    p.Y = tY + (this.ActualWidth / 2 * testY / testX);
                }

                if (testX <= 0 && Math.Abs(testX * this.ActualHeight) >= Math.Abs(testY * this.ActualWidth))
                {
                    p.X = tX - this.ActualWidth / 2;
                    p.Y = tY - (this.ActualWidth / 2 * testY / testX);
                }
            }

            DiagramLinePositionLog.LogAnchorLocation(
                this,
                _toItem,
                inParentHierarchy,
                thisLeftTop,
                toItemLeftTop,
                this.ActualWidth,
                this.ActualHeight,
                toItem.ActualWidth,
                toItem.ActualHeight,
                pTo,
                p,
                toItemDiagramLinesCount,
                toItemDiagramLineNumber,
                "edge");
            return p;
        }

        // Default rectangle implementation: shoots a ray from fromPoint in
        // direction, intersects all 4 axis-aligned edges, and returns the
        // closest hit point that lies on an actual edge segment AND lies
        // strictly forward along the ray. If no valid hit is found (degenerate
        // direction, item not laid out yet, etc.) the function returns
        // fromPoint as a safe fallback so the caller can detect "no change".
        public virtual Point GetLineEdgeIntersection(Point fromPoint, Vector direction)
        {
            if (OwningVisualiser == null)
                return fromPoint;

            if (this.ActualWidth <= 0 || this.ActualHeight <= 0)
                return fromPoint;

            if (direction.Length < 0.0001)
                return fromPoint;

            Point thisLeftTop = TranslatePoint(new Point(0, 0), OwningVisualiser.Canvas);

            double left = thisLeftTop.X;
            double top = thisLeftTop.Y;
            double right = left + this.ActualWidth;
            double bottom = top + this.ActualHeight;

            Point rayEnd = new Point(fromPoint.X + direction.X, fromPoint.Y + direction.Y);
            Line2D ray = Geometry2D.GetLine2DFromPoints(fromPoint, rayEnd);

            // 4 edges as infinite lines
            Line2D topEdge = Geometry2D.GetLine2DFromPoints(left, top, right, top);
            Line2D bottomEdge = Geometry2D.GetLine2DFromPoints(left, bottom, right, bottom);
            Line2D leftEdge = Geometry2D.GetLine2DFromPoints(left, top, left, bottom);
            Line2D rightEdge = Geometry2D.GetLine2DFromPoints(right, top, right, bottom);

            const double tol = 0.5;

            Point candidateTop = Geometry2D.FindLineCross(ray, topEdge);
            Point candidateBottom = Geometry2D.FindLineCross(ray, bottomEdge);
            Point candidateLeft = Geometry2D.FindLineCross(ray, leftEdge);
            Point candidateRight = Geometry2D.FindLineCross(ray, rightEdge);

            Point best = fromPoint;
            double bestDistance = double.MaxValue;

            ConsiderRectangleCandidate(candidateTop, fromPoint, direction, left, top, right, bottom, tol, ref best, ref bestDistance);
            ConsiderRectangleCandidate(candidateBottom, fromPoint, direction, left, top, right, bottom, tol, ref best, ref bestDistance);
            ConsiderRectangleCandidate(candidateLeft, fromPoint, direction, left, top, right, bottom, tol, ref best, ref bestDistance);
            ConsiderRectangleCandidate(candidateRight, fromPoint, direction, left, top, right, bottom, tol, ref best, ref bestDistance);

            if (bestDistance == double.MaxValue)
                return fromPoint;

            return best;
        }

        // Helper for GetLineEdgeIntersection: accepts a candidate point if it
        // lies inside the rectangle bounds (with tolerance) and lies strictly
        // forward along the ray; keeps the closest such candidate.
        static void ConsiderRectangleCandidate(Point cand, Point fromPoint, Vector direction,
            double left, double top, double right, double bottom, double tol,
            ref Point best, ref double bestDistance)
        {
            if (double.IsNaN(cand.X) || double.IsNaN(cand.Y) || double.IsInfinity(cand.X) || double.IsInfinity(cand.Y))
                return;

            if (cand.X < left - tol || cand.X > right + tol || cand.Y < top - tol || cand.Y > bottom + tol)
                return;

            double dx = cand.X - fromPoint.X;
            double dy = cand.Y - fromPoint.Y;

            // Strictly forward along the ray
            if (dx * direction.X + dy * direction.Y <= 0)
                return;

            double dist = Math.Sqrt(dx * dx + dy * dy);
            if (dist < bestDistance)
            {
                bestDistance = dist;
                best = cand;
            }
        }

        // UNDER

        // UXItem

        static IVertex Scale_meta = MinusZero.Instance.root.Get(false, @"System\Meta\ZeroTypes\UX\UXItem\Scale");
        static IVertex DesignMode_meta = MinusZero.Instance.root.Get(false, @"System\Meta\ZeroTypes\UX\UXItem\DesignMode");
        static IVertex Size_meta = MinusZero.Instance.root.Get(false, @"System\Meta\ZeroTypes\UX\UXItem\Size");
        static IVertex Position_meta = MinusZero.Instance.root.Get(false, @"System\Meta\ZeroTypes\UX\UXItem\Position");
        static IVertex Layout_meta = MinusZero.Instance.root.Get(false, @"System\Meta\ZeroTypes\UX\UXItem\Layout");
        static IVertex BackgroundColor_meta = MinusZero.Instance.root.Get(false, @"System\Meta\ZeroTypes\UX\UXItem\BackgroundColor");
        static IVertex ForegroundColor_meta = MinusZero.Instance.root.Get(false, @"System\Meta\ZeroTypes\UX\UXItem\ForegroundColor");
        static IVertex BorderColor_meta = MinusZero.Instance.root.Get(false, @"System\Meta\ZeroTypes\UX\UXItem\BorderColor");
        static IVertex BorderSize_meta = MinusZero.Instance.root.Get(false, @"System\Meta\ZeroTypes\UX\UXItem\BorderSize");
        static IVertex Gap_meta = MinusZero.Instance.root.Get(false, @"System\Meta\ZeroTypes\UX\UXItem\Gap");
        static IVertex UXTemplate_meta = MinusZero.Instance.root.Get(false, @"System\Meta\ZeroTypes\UX\UXItem\UXTemplate");
        static IVertex Decorator_meta = MinusZero.Instance.root.Get(false, @"System\Meta\ZeroTypes\UX\UXItem\Decorator");

        static IVertex Color_type = MinusZero.Instance.root.Get(false, @"System\Meta\ZeroTypes\UX\Color");
        static IVertex Size_type = MinusZero.Instance.root.Get(false, @"System\Meta\ZeroTypes\UX\Size");
        static IVertex Position_type = MinusZero.Instance.root.Get(false, @"System\Meta\ZeroTypes\UX\Position");

        public double Scale
        {
            get
            {
                IVertex val = GraphUtil.GetQueryOutFirst(Vertex, "Scale", null);

                if (val == null)
                    return 0;

                return GraphUtil.GetDoubleValueOr0(val);
            }
            set
            {
                IVertex val = GraphUtil.GetQueryOutFirst(Vertex, "Scale", null);

                if (val == null)
                    val = Vertex.AddVertex(Scale_meta, value);
                else
                    val.Value = value;
            }
        }

        public bool DesignMode
        {
            get
            {
                IVertex val = GraphUtil.GetQueryOutFirst(Vertex, "DesignMode", null);

                if (val == null)
                    return false;

                return GraphUtil.GetBooleanValueOrFalse(val);
            }
            set
            {
                IVertex val = GraphUtil.GetQueryOutFirst(Vertex, "DesignMode", null);

                if (val == null)
                    val = Vertex.AddVertex(DesignMode_meta, value);
                else
                    val.Value = value;
            }
        }

        public UX.Size Size
        {
            get
            {
                IEdge val = GraphUtil.GetQueryOutFirstEdge(Vertex, "Size", null);

                if (val == null)
                    return null;

                return (UX.Size)TypedEdge.Get(val, typeof(UX.Size));
            }
        }

        public UX.Size SizeCreate()
        {
            IEdge sizeEdge = GraphUtil.GetQueryOutFirstEdge(Vertex, "Size", null);

            if (sizeEdge != null)
                Vertex.DeleteEdge(sizeEdge);

            return new UX.Size(VertexOperations.AddInstanceAndReturnEdge(Vertex, Size_type, Size_meta));
        }

        public UX.Position Position
        {
            get
            {
                IEdge val = GraphUtil.GetQueryOutFirstEdge(Vertex, "Position", null);

                if (val == null)
                    return null;

                return (UX.Position)TypedEdge.Get(val, typeof(UX.Position));
            }
        }

        public UX.Position PositionCreate()
        {
            IEdge positionEdge = GraphUtil.GetQueryOutFirstEdge(Vertex, "Position", null);

            if (positionEdge != null)
                Vertex.DeleteEdge(positionEdge);

            return new UX.Position(VertexOperations.AddInstanceAndReturnEdge(Vertex, Position_type, Position_meta));
        }

        public LayoutTypeEnum Layout
        {
            get
            {
                IVertex val = GraphUtil.GetQueryOutFirst(Vertex, "Layout", null);

                return LayoutTypeEnumHelper.GetEnum(val);
            }
            set
            {
                GraphUtil.CreateOrReplaceEdge(Vertex, Layout_meta, LayoutTypeEnumHelper.GetVertex(value));
            }
        }

        public UX.Color BackgroundColor
        {
            get
            {
                IEdge val = GraphUtil.GetQueryOutFirstEdge(Vertex, "BackgroundColor", null);

                if (val == null)
                    return null;

                return (UX.Color)TypedEdge.Get(val, typeof(UX.Color));
            }
        }

        public UX.Color BackgroundColorCreate()
        {
            return new UX.Color(VertexOperations.AddInstanceAndReturnEdge(Vertex, Color_type, BackgroundColor_meta));
        }

        public UX.Color ForegroundColor
        {
            get
            {
                IEdge val = GraphUtil.GetQueryOutFirstEdge(Vertex, "ForegroundColor", null);

                if (val == null)
                    return null;

                return (UX.Color)TypedEdge.Get(val, typeof(UX.Color));
            }
        }

        public UX.Color ForegroundColorCreate()
        {
            return new UX.Color(VertexOperations.AddInstanceAndReturnEdge(Vertex, Color_type, ForegroundColor_meta));
        }

        public UX.Color BorderColor
        {
            get
            {
                IEdge val = GraphUtil.GetQueryOutFirstEdge(Vertex, "BorderColor", null);

                if (val == null)
                    return null;

                return (UX.Color)TypedEdge.Get(val, typeof(UX.Color));
            }
        }

        public UX.Color BorderColorCreate()
        {
            return new UX.Color(VertexOperations.AddInstanceAndReturnEdge(Vertex, Color_type, BorderColor_meta));
        }

        public double BorderSize
        {
            get
            {
                IVertex val = GraphUtil.GetQueryOutFirst(Vertex, "BorderSize", null);

                if (val == null)
                    return 0;

                return GraphUtil.GetDoubleValueOr0(val);
            }
            set
            {
                IVertex val = GraphUtil.GetQueryOutFirst(Vertex, "BorderSize", null);

                if (val == null)
                    val = Vertex.AddVertex(BorderSize_meta, value);
                else
                    val.Value = value;
            }
        }

        public double Gap
        {
            get
            {
                IVertex val = GraphUtil.GetQueryOutFirst(Vertex, "Gap", null);

                if (val == null)
                    return 0;

                return GraphUtil.GetDoubleValueOr0(val);
            }
            set
            {
                IVertex val = GraphUtil.GetQueryOutFirst(Vertex, "Gap", null);

                if (val == null)
                    val = Vertex.AddVertex(Gap_meta, value);
                else
                    val.Value = value;
            }
        }

        public UX.UXTemplate UXTemplate
        {
            get
            {
                IEdge val = GraphUtil.GetQueryOutFirstEdge(Vertex, "UXTemplate", null);

                if (val == null)
                    return null;

                ITypedEdge _i = TypedEdge.Get(val);

                if (_i != null && _i is UXTemplate)
                    return (UXTemplate)_i;

                return null;                                
            }
            set
            {
                GraphUtil.CreateOrReplaceEdge(Vertex, UXTemplate_meta, value.Vertex);
            }
        }

        public IList<IUXItem> Decorators
        {
            get
            {
                IList<IEdge> list = GraphUtil.GetQueryOut(Vertex, "Decorator", null);

                IList<IUXItem> ret = new List<IUXItem>();

                foreach (IEdge e in list)
                {
                    ITypedEdge _i = TypedEdge.Get(e);

                    if (_i != null && _i is IUXItem)                    
                        ret.Add((IUXItem)_i);                    
                }

                return ret;
            }
        }

        public IUXItem AddDecorator(IVertex typeVertex)
        {
            IEdge newEdge = VertexOperations.AddInstanceAndReturnEdge(Vertex, typeVertex, Decorator_meta);

            ITypedEdge _i = TypedEdge.Get(newEdge);

            if (_i != null && _i is IUXItem)
                return (IUXItem)_i;

            return null;
        }

        public void RemoveDecorator(IUXItem decorator)
        {
            Vertex.DeleteEdge(decorator.Edge);
        }

        // Item

        static IVertex BaseEdge_meta = MinusZero.Instance.root.Get(false, @"System\Meta\ZeroTypes\HasBaseEdge\BaseEdge");
        static IVertex Item_meta = MinusZero.Instance.root.Get(false, @"System\Meta\ZeroTypes\UX\Item\Item");
        static IVertex VolatileItem_meta = MinusZero.Instance.root.Get(false, @"System\Meta\ZeroTypes\UX\Item\VolatileItem");        
        static IVertex Edge_type = MinusZero.Instance.root.Get(false, @"System\Meta\ZeroTypes\Edge");

        public IVertex BaseEdgeTo
        {
            get
            {
                IEdge val = GraphUtil.GetQueryOutFirstEdge(Vertex, "BaseEdge", null);

                if (val != null)
                    return GraphUtil.GetQueryOutFirst(val.To, "To", null);

                return null;
            }
        }

        public Edge BaseEdge
        {
            get
            {
                IEdge val = GraphUtil.GetQueryOutFirstEdge(Vertex, "BaseEdge", null);

                if (val == null)
                    return null;

                return (Edge)TypedEdge.Get(val, typeof(Edge));
            }
            set
            {
                Edge baseEdge = BaseEdge;

                if (value.From != null)
                    baseEdge.From = value.From;

                if (value.Meta != null)
                    baseEdge.Meta = value.Meta;

                if (value.To != null)
                    baseEdge.To = value.To;
            }
        }

        public void BaseEdgeSet(IEdge value)
        {
            Edge baseEdge = BaseEdge;

            if (value.From != null)
                baseEdge.From = value.From;

            if (value.Meta != null)
                baseEdge.Meta = value.Meta;

            if (value.To != null)
                baseEdge.To = value.To;
        }

        public Edge BaseEdgeCreate()
        {
            IEdge baseEdgeEdge = GraphUtil.GetQueryOutFirstEdge(Vertex, "BaseEdge", null);

            if (baseEdgeEdge != null)
                Vertex.DeleteEdge(baseEdgeEdge);

            baseEdgeEdge = VertexOperations.AddInstanceAndReturnEdge(Vertex, Edge_type, BaseEdge_meta);

            baseEdgeEdge.To.AddVertex(ZeroTypes.Edge.From_meta, ""); // from has 0..1 multiplicity

            return new Edge(baseEdgeEdge);
        }

        public IList<ITypedEdge> Items
        {
            get
            {
                IList<IEdge> list = GraphUtil.GetQueryOut(Vertex, "Item", null);

                IList<ITypedEdge> ret = new List<ITypedEdge>();

                foreach (IEdge e in list)
                {
                    ITypedEdge item = TypedEdge.Get(e);

                    if (item != null)
                    {
                        if (item is IItem)
                            ((IItem)item).ParentItem = this;

                        ret.Add(item);
                    }
                }

                return ret;
            }
        }

        public ITypedEdge AddItem(IVertex typeVertex)
        {
            IEdge newEdge = VertexOperations.AddInstanceAndReturnEdge(Vertex, typeVertex, Item_meta);

            ITypedEdge item = TypedEdge.Get(newEdge);

            if (item != null)
            {
                if (item is IItem)
                    ((IItem)item).ParentItem = this;

                if (item is IUXItem)
                    ((IUXItem)item).NestingLevel = NestingLevel + 1;

                return item;
            }

            return null;
        }

        public IList<ITypedEdge> VolatileItems
        {
            get
            {
                IList<IEdge> list = GraphUtil.GetQueryOut(Vertex, "VolatileItem", null);

                IList<ITypedEdge> ret = new List<ITypedEdge>();

                foreach (IEdge e in list)
                {
                    ITypedEdge item = TypedEdge.Get(e);

                    if (item != null)
                    {
                        if (item is IItem)
                            ((IItem)item).ParentItem = this;

                        ret.Add(item);
                    }
                }

                return ret;
            }
        }

        public ITypedEdge AddVolatileItem(IVertex typeVertex)
        {
            IEdge newEdge = VertexOperations.AddInstanceAndReturnEdge(Vertex, typeVertex, VolatileItem_meta);

            ITypedEdge item = TypedEdge.Get(newEdge);

            if (item != null)
            {
                if (item is IItem)
                    ((IItem)item).ParentItem = this;

                if (item is IUXItem)
                    ((IUXItem)item).NestingLevel = NestingLevel + 1;

                return item;
            }

            return null;
        }

        public void MoveExistingItemAsThisItemsSubItem(IItem item)
        {
            item.Edge.From.DeleteEdge(item.Edge);

            IEdge e = Vertex.AddEdge(Item_meta, item.Vertex);
            item.Edge = e;

            item.ParentItem = this;

            if (item is IUXItem)
                ((IUXItem)item).NestingLevel = NestingLevel + 1;
        }

        public void RemoveItem(IItem item)
        {
            Vertex.DeleteEdge(item.Edge);
        }

        // TypedEdge

        public IEdge Edge { get; set; }

        IVertex vertex;
        public IVertex Vertex
        {
            get { return vertex; }
            set
            {
                throw new Exception("please correct. not handling Vertex set in UXItem");
            }
        }
    }
}
