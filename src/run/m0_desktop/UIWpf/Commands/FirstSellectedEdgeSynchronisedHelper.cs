using m0.Foundation;
using m0.Graph;
using m0.Graph.ExecutionFlow;
using m0.Util;
using System;
using System.Collections.Generic;

namespace m0.UIWpf.Commands
{
    public class FirstSelectedEdgeSynchronisedHelper
    {
        IVertex masterVisualiserVertex;
        IVertex detailVisualiserVertex;

        IEdge selectedEdgesVertex_Listener;
        IEdge detailVisuliserVertex_Listener;

        public FirstSelectedEdgeSynchronisedHelper(IVertex masterVisualiserVertex, IVertex detailVisualiserVertex)
        {
            this.masterVisualiserVertex = masterVisualiserVertex;
            this.detailVisualiserVertex = detailVisualiserVertex;

            if (masterVisualiserVertex == null)
                return;

            IVertex selectedEdgesVertex = GraphUtil.GetQueryOutFirst(masterVisualiserVertex, "SelectedEdges", null);

            if (selectedEdgesVertex == null)
                return;

            AddGraphChangeTrigger(selectedEdgesVertex);
        }

        void AddGraphChangeTrigger(IVertex selectedEdgesVertex)
        {
            selectedEdgesVertex_Listener = ExecutionFlowHelper.AddTriggerAndListener(selectedEdgesVertex, synchroniseMasterVisualiser_VertexChange);

            IEdge detailVisualiserVertexIncomingEdge = detailVisualiserVertex.InEdgesRaw[0];

            detailVisuliserVertex_Listener = ExecutionFlowHelper.AddTriggerAndListener(detailVisualiserVertexIncomingEdge.From,
                new List<string> { },
                new List<GraphChangeFilterEnum> {
                        GraphChangeFilterEnum.OutputEdgeRemoved,
                        GraphChangeFilterEnum.OutputEdgeDisposed
                },
                "SimpleDirectDisposeTrigger",
                detailVisualiser_Dispose);
        }

        protected INoInEdgeInOutVertexVertex synchroniseMasterVisualiser_VertexChange(IExecution exe)
        {
            INoInEdgeInOutVertexVertex stack = exe.Stack;

            if (masterVisualiserVertex == null)
                return exe.Stack;

            IVertex selectedEdgesVertex = GraphUtil.GetQueryOutFirst(masterVisualiserVertex, "SelectedEdges", null);

            if (ExecutionFlowHelper.IsEdgeAddedRemovedDiscardedFrom(stack, selectedEdgesVertex))
                Synchronise(selectedEdgesVertex);

            return exe.Stack;
        }

        public void DoSynchronise()
        {
            if (masterVisualiserVertex == null)
                return;

            IVertex selectedEdgesVertex = GraphUtil.GetQueryOutFirst(masterVisualiserVertex, "SelectedEdges", null);

            if (selectedEdgesVertex == null)
                return;

            Synchronise(selectedEdgesVertex);
        }

        void Synchronise(IVertex selectedEdgesVertex)
        {
            if (selectedEdgesVertex != null)
            {
                IVertex firstSelectedEdgeEdgeVertex = GraphUtil.GetQueryOutFirst(selectedEdgesVertex, "Edge", null);

                if (firstSelectedEdgeEdgeVertex != null)
                    GraphUtil.ReplaceEdge(detailVisualiserVertex, "BaseEdge", firstSelectedEdgeEdgeVertex);
            }
        }

        protected INoInEdgeInOutVertexVertex detailVisualiser_Dispose(IExecution exe)
        {
            ExecutionFlowHelper.RemoveGraphChangeListener(selectedEdgesVertex_Listener);
            ExecutionFlowHelper.RemoveGraphChangeListener(detailVisuliserVertex_Listener);

            return exe.Stack;
        }

    }
}
