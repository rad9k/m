using m0;
using m0.Foundation;
using m0.Graph;
using m0.ZeroTypes;
using m0.ZeroUML;
using m0.ZeroUML.Instructions;
using m0_graph_test_support;

MinusZero.Instance.CommandLineParameters.NoAutostart = true;
MinusZero.Instance.SetUserInteraction(new NoOpUserInteraction());
MinusZero.Instance.Initialize();

IVertex root = MinusZero.Instance.Root;
IVertex work = root.Get(false, "Work");

IVertex defaultValueLinkMeta = root.Get(false, @"System\Meta\Base\Vertex\$DefaultValueLink");
AssertNotNull(defaultValueLinkMeta, "$DefaultValueLink meta");
AssertNotNull(
    GraphUtil.GetQueryOutFirst(defaultValueLinkMeta, "$IsLink", null),
    "$DefaultValueLink has $IsLink");

AssertDefaultValueLink(
    root.Get(false, @"System\Meta\Visualiser\Table\GridStyle"),
    "Round",
    "Table.GridStyle");
AssertDefaultValueLink(
    root.Get(false, @"System\Meta\Visualiser\TableFast\GridStyle"),
    "Round",
    "TableFast.GridStyle");
AssertDefaultValueLink(
    root.Get(false, @"System\Meta\Visualiser\Graph\Reposition"),
    "Radial",
    "Graph.Reposition");
AssertDefaultValueLink(
    root.Get(false, @"System\Meta\ZeroTypes\UX\CodeView\FormalTextLanguageProcessing"),
    "ZeroCode_VertexAndManyLines",
    "CodeView.FormalTextLanguageProcessing");

AssertScalarDefault(
    root.Get(false, @"System\Meta\Visualiser\Table\ShowHeader"),
    "True",
    "Table.ShowHeader");
AssertScalarDefault(
    root.Get(false, @"System\Meta\ZeroTypes\UX\CodeView\FontSize"),
    "14",
    "CodeView.FontSize");

IVertex tableMeta = root.Get(false, @"System\Meta\Visualiser\Table");
IVertex graphMeta = root.Get(false, @"System\Meta\Visualiser\Graph");
IVertex codeViewMeta = root.Get(false, @"System\Meta\ZeroTypes\UX\CodeView");
IVertex colorMeta = root.Get(false, @"System\Meta\ZeroTypes\UX\Color");

AssertLinkInstance(
    VertexOperations.AddInstance(work, tableMeta),
    "GridStyle",
    root.Get(false, @"System\Meta\Visualiser\GridStyleEnum\Round"),
    "AddInstance Table.GridStyle");
AssertScalarInstance(
    VertexOperations.AddInstance(work, tableMeta),
    "ShowHeader",
    "True",
    "AddInstance Table.ShowHeader");
AssertLinkInstance(
    VertexOperations.AddInstance(work, graphMeta),
    "Reposition",
    root.Get(false, @"System\Meta\Visualiser\RepositionAlgorithmEnum\Radial"),
    "AddInstance Graph.Reposition");
AssertLinkInstance(
    VertexOperations.AddInstance(work, codeViewMeta),
    "FormalTextLanguageProcessing",
    root.Get(false, @"System\FormalTextLanguage\ZeroCode_VertexAndManyLines"),
    "AddInstance CodeView.FormalTextLanguageProcessing");
AssertScalarInstance(
    VertexOperations.AddInstance(work, colorMeta),
    "Red",
    "0",
    "AddInstance Color.Red");

IVertex tableFromClassVertex = work.AddVertex(tableMeta, null);
ClassVertex.AddIsClassAndAllAttributesAndAssociations(tableFromClassVertex, tableMeta);
AssertLinkInstance(
    tableFromClassVertex,
    "GridStyle",
    root.Get(false, @"System\Meta\Visualiser\GridStyleEnum\Round"),
    "ClassVertex Table.GridStyle");
AssertScalarInstance(
    tableFromClassVertex,
    "ShowHeader",
    "True",
    "ClassVertex Table.ShowHeader");

IVertex graphFromClassVertex = work.AddVertex(graphMeta, null);
ClassVertex.AddIsClassAndAllAttributesAndAssociations(graphFromClassVertex, graphMeta);
AssertLinkInstance(
    graphFromClassVertex,
    "Reposition",
    root.Get(false, @"System\Meta\Visualiser\RepositionAlgorithmEnum\Radial"),
    "ClassVertex Graph.Reposition");

IVertex codeViewFromInstruction = ZeroUMLInstructionHelpers.AddInstance(work, codeViewMeta);
AssertLinkInstance(
    codeViewFromInstruction,
    "FormalTextLanguageProcessing",
    root.Get(false, @"System\FormalTextLanguage\ZeroCode_VertexAndManyLines"),
    "ZeroUMLInstructionHelpers CodeView.FormalTextLanguageProcessing");

Console.WriteLine("DefaultValueLink smoke passed.");
MinusZero.Instance.Dispose();

static void AssertDefaultValueLink(IVertex metaVertex, string expectedTargetValue, string label)
{
    AssertNotNull(metaVertex, label + " meta");
    if (GraphUtil.ExistQueryOut(metaVertex, "$DefaultValue", null))
        throw new InvalidOperationException(label + " still has $DefaultValue.");

    IVertex defaultValueLink = GraphUtil.GetQueryOutFirst(metaVertex, "$DefaultValueLink", null);
    AssertNotNull(defaultValueLink, label + " $DefaultValueLink");
    AssertEqual(expectedTargetValue, GraphUtil.GetStringValue(defaultValueLink), label + " $DefaultValueLink target");
}

static void AssertScalarDefault(IVertex metaVertex, string expectedValue, string label)
{
    AssertNotNull(metaVertex, label + " meta");
    if (GraphUtil.ExistQueryOut(metaVertex, "$DefaultValueLink", null))
        throw new InvalidOperationException(label + " unexpectedly has $DefaultValueLink.");

    IVertex defaultValue = GraphUtil.GetQueryOutFirst(metaVertex, "$DefaultValue", null);
    AssertNotNull(defaultValue, label + " $DefaultValue");
    AssertEqual(expectedValue, GraphUtil.GetStringValue(defaultValue), label + " $DefaultValue");
}

static void AssertLinkInstance(IVertex instance, string edgeName, IVertex expectedTarget, string label)
{
    AssertNotNull(instance, label + " instance");
    AssertNotNull(expectedTarget, label + " expected target");

    IEdge edge = GraphUtil.GetQueryOutFirstEdge(instance, edgeName, null);
    AssertNotNull(edge, label + " edge");

    if (!ReferenceEquals(edge.To, expectedTarget) &&
        !Equals(edge.To.Identifier, expectedTarget.Identifier))
    {
        throw new InvalidOperationException(
            label + " is not a link to the expected vertex. To=" +
            GraphUtil.GetStringValue(edge.To) +
            " id=" + edge.To.Identifier +
            " expectedId=" + expectedTarget.Identifier);
    }
}

static void AssertScalarInstance(IVertex instance, string edgeName, string expectedValue, string label)
{
    AssertNotNull(instance, label + " instance");
    IVertex valueVertex = GraphUtil.GetQueryOutFirst(instance, edgeName, null);
    AssertNotNull(valueVertex, label + " value");
    AssertEqual(expectedValue, GraphUtil.GetStringValue(valueVertex), label);
}

static void AssertNotNull(object value, string label)
{
    if (value == null)
        throw new InvalidOperationException(label + " is null.");
}

static void AssertEqual(string expected, string actual, string label)
{
    if (!string.Equals(expected, actual, StringComparison.Ordinal))
        throw new InvalidOperationException(label + " expected '" + expected + "' but was '" + actual + "'.");
}
