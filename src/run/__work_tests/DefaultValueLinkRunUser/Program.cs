using m0;
using m0.Foundation;
using m0.Graph;
using m0_graph_test_support;

MinusZero.Instance.CommandLineParameters.NoAutostart = true;
MinusZero.Instance.SetUserInteraction(new NoOpUserInteraction());
try
{
    MinusZero.Instance.Initialize();
}
catch (Exception ex)
{
    Console.WriteLine("Initialize exception: " + ex);
}

IVertex root = MinusZero.Instance.Root;
IVertex startVertex = GraphUtil.GetQueryOutFirst(root, "Start", null);
Console.WriteLine("Start=" + (startVertex == null ? "null" : GraphUtil.GetStringValue(startVertex)));

IVertex homeFileVertex = GraphUtil.GetQueryOutFirst(startVertex, "File", "home-root.m0j");
Console.WriteLine("homeFile=" + (homeFileVertex == null ? "null" : GraphUtil.GetStringValue(homeFileVertex)));

IVertex homeVertex = homeFileVertex == null ? null : GraphUtil.GetQueryOutFirst(homeFileVertex, "$Store", null);
Console.WriteLine("homeStore=" + (homeVertex == null ? "null" : GraphUtil.GetStringValue(homeVertex)));

if (homeVertex != null)
{
    Console.WriteLine("home edges:");
    foreach (IEdge edge in homeVertex.OutEdges)
        Console.WriteLine("  meta=" + GraphUtil.GetStringValue(edge.Meta) + " to=" + GraphUtil.GetStringValue(edge.To) + " metaId=" + edge.Meta.Identifier);
}

IVertex currentUser = homeVertex == null ? null : GraphUtil.GetQueryOutFirst(homeVertex, "CurrentUser", null);
Console.WriteLine("CurrentUser=" + (currentUser == null ? "null" : GraphUtil.GetStringValue(currentUser)));

IVertex defaultFormalTextLanguage = currentUser == null ? null : GraphUtil.GetQueryOutFirst(currentUser, "DefaultFormalTextLanguage", null);
Console.WriteLine("DefaultFormalTextLanguage=" + (defaultFormalTextLanguage == null ? "null" : GraphUtil.GetStringValue(defaultFormalTextLanguage)));

IVertex currentUserMeta = root.Get(false, @"System\Meta\ZeroTypes\User\CurrentUser");
Console.WriteLine("CurrentUser meta id=" + (currentUserMeta == null ? "null" : currentUserMeta.Identifier.ToString()) + " value=" + GraphUtil.GetStringValue(currentUserMeta));

if (currentUser == null || defaultFormalTextLanguage == null)
    throw new InvalidOperationException("RunUser graph lookup failed.");

Console.WriteLine("RunUser smoke passed.");
MinusZero.Instance.Dispose();
