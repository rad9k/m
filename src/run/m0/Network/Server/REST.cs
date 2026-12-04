using m0.Foundation;
using m0.Graph;
using m0.Lib.Net;
using m0.Lib.REST;
using m0.Lib.StdView;
using m0.Store.FileSystem;
using m0.User.Process.UX;
using m0.ZeroCode;
using m0.ZeroCode.Helpers;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace m0.Network.Server
{
    public class REST
    {
        private static IVertex JsonToVertex_meta = MinusZero.Instance.Root.Get(false, @"System\Lib\StdView\JsonToVertex");
        private static IVertex VertexToJson_meta = MinusZero.Instance.Root.Get(false, @"System\Lib\StdView\VertexToJson");
        private static IVertex NewClassDefinitions_meta = MinusZero.Instance.Root.Get(false, @"System\Lib\StdView\Json\$NewClassDefinitions");
        private static IVertex JsonRootDefinition_meta = MinusZero.Instance.Root.Get(false, @"System\Lib\StdView\Json\$JsonRootDefinition");

        private static StreamWriter _logWriter;
        private static readonly object _logLock = new object();
        private static string _currentServerTimestamp;

        public static string RestHandler(IVertex handlerVertex, string url_path, string url_rest, IVertex actionVertex, string requestBody, HttpServer server)
        {
            string action = GraphUtil.GetStringValue(actionVertex);
            string requestTimestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");

            // Log request
            if (server.DoRestLog)
            {
                string bodyLog = string.IsNullOrEmpty(requestBody) ? "" : $"\n{requestBody}";
                LogToFile($"[REQUEST {requestTimestamp}] {action} {url_path}{url_rest}{bodyLog}", server);
            }

            // Call internal handler
            string response = RestHandler_Internal(handlerVertex, url_path, url_rest, actionVertex, requestBody);

            string responseTimestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");

            // Log response
            if (server.DoRestLog)
                LogToFile($"[RESPONSE {responseTimestamp}]\n{response}", server);

            return response;
        }

        private static void LogToFile(string message, HttpServer server)
        {
            try
            {
                lock (_logLock)
                {
                    // If server timestamp changed (new server instance), close old writer
                    if (_currentServerTimestamp != server.ServerStartTimestamp && _logWriter != null)
                    {
                        _logWriter.Close();
                        _logWriter.Dispose();
                        _logWriter = null;
                    }

                    if (_logWriter == null)
                    {
                        _currentServerTimestamp = server.ServerStartTimestamp;
                        string logFilename;
                        
                        if (server.RestLogFilename == null || server.RestLogFilename == "")
                            logFilename = "REST_server_" + server.Port + "_" + server.ServerStartTimestamp + ".log";
                        else
                            logFilename = server.RestLogFilename;

                            FileSystemUtil.CreateDirectoryIfNotExist(MinusZero.Instance.ApplicationPath, "log");
                        string httpPath = Path.Combine(MinusZero.Instance.ApplicationPath, "log");
                        string logFilePath = Path.Combine(httpPath, logFilename);

                        _logWriter = new StreamWriter(logFilePath, true);
                    }

                    _logWriter.WriteLine(message);
                    _logWriter.Flush();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"REST logging error: {ex.Message}");
            }
        }

        private static string RestHandler_Internal(IVertex handlerVertex, string url_path, string url_rest, IVertex actionVertex, string requestBody)
        {
            // Handle root endpoint "/" - return simple success response for GET
            if (string.IsNullOrEmpty(url_rest) || url_rest == "/")
            {
                if (GraphUtil.GetValueAndCompareStrings(actionVertex, HttpActionEnumHelper.GetVertex(HttpActionEnum.GET)))
                {
                    return HandleRootGet(handlerVertex);
                }
            }

            // Handle /openapi.json endpoint - return OpenAPI documentation
            if (url_rest == "/openapi.json" || url_rest == "/openapi" || url_rest == "openapi.json" || url_rest == "openapi")
            {
                if (GraphUtil.GetValueAndCompareStrings(actionVertex, HttpActionEnumHelper.GetVertex(HttpActionEnum.GET)))
                {
                    return HandleOpenApiGet(handlerVertex, url_path);
                }
            }

            // Handle POST requests - function calls
            if (GraphUtil.GetValueAndCompareStrings(actionVertex, HttpActionEnumHelper.GetVertex(HttpActionEnum.POST)))
            {
                return HandleFunctionPost(handlerVertex, url_rest, requestBody);
            }

            return "handler not found";
        }

        private static string HandleFunctionPost(IVertex handlerVertex, string url_rest, string requestBody)
        {
            // Extract function name from url_rest (remove leading '/')
            string functionName = url_rest;
            if (functionName.StartsWith("/"))
                functionName = functionName.Substring(1);
            
            // Remove trailing '/' if present
            if (functionName.EndsWith("/"))
                functionName = functionName.Substring(0, functionName.Length - 1);

            if (string.IsNullOrEmpty(functionName))
                return "{\"error\": \"Function name not specified\"}";

            // Find the function by name
            IVertex functionVertex = GraphUtil.GetQueryOutFirst(handlerVertex, "Function", functionName);

            if (functionVertex == null)
                return $"{{\"error\": \"Function '{functionName}' not found\"}}";

            // Check if function has Endpoint meta edge
            if (!GraphUtil.ExistQueryOut(functionVertex, "Endpoint", null))
                return $"{{\"error\": \"Function '{functionName}' is not exposed as endpoint\"}}";

            // Call the MVEG handler
            return CallMVEGHandler(handlerVertex, functionVertex, requestBody);
        }

        private static string HandleRootGet(IVertex handlerVertex)
        {
            return "OK";
        }

        private static string HandleOpenApiGet(IVertex handlerVertex, string url_path)
        {
            return OpenApiDocumentationGenerator.GetOpenApiDocumentation(handlerVertex, url_path);
        }

        private static string CallMVEGHandler(IVertex handlerVertex, IVertex functionVertex, string inputJson)
        {
            IList<IEdge> ExistingClassDefinitions = GraphUtil.GetQueryOut(handlerVertex, "$ExistingClassDefinitions", null);

            IEdge NewClassDefinitions = GraphUtil.GetQueryOutFirstEdge(functionVertex, "$NewClassDefinitions", null);

            IVertex InputMVEGRootVertex = MinusZero.Instance.CreateTempVertex();

            foreach (IEdge exsisingClassDefinitionsEdge in ExistingClassDefinitions)            
                InputMVEGRootVertex.AddEdge(exsisingClassDefinitionsEdge.Meta, exsisingClassDefinitionsEdge.To);

            if (NewClassDefinitions != null)
                InputMVEGRootVertex.AddEdge(NewClassDefinitions_meta, NewClassDefinitions.To);
            else
                InputMVEGRootVertex.AddVertex(NewClassDefinitions_meta, "");

            InputMVEGRootVertex.AddEdge(JsonRootDefinition_meta, functionVertex);

            //

            IVertex parametersStack = InstructionHelpers.CreateStack();
            

            IVertex InputJsonVertex = MinusZero.Instance.CreateTempVertex();

            InputJsonVertex.Value = inputJson;

            InputJsonVertex.AddEdge(JsonToVertex_meta, InputMVEGRootVertex);

            IList<IEdge> formalParameters = GraphUtil.GetQueryOut(functionVertex, "InputParameter", null);

            string functionName = GraphUtil.GetStringValue(functionVertex);
            LogInputGraphBeforeFilter(functionName, inputJson, formalParameters, InputMVEGRootVertex);

            foreach (IEdge parameterEdge in InputMVEGRootVertex.OutEdgesRaw)
            {
                if (!IsFormalInputParameter(formalParameters, parameterEdge.Meta))
                    continue;

                parametersStack.AddEdge(parameterEdge.Meta, parameterEdge.To);
            }

            LogParameterEdges(functionName, parametersStack);
            LogRootTempEdges(functionName, "before");

            IVertex returnStack = ZeroCodeExecutonUtil.FuncionCall(functionVertex, parametersStack);

            string serializedReturnValue = SerializeReturnValue(functionVertex, returnStack);
            LogRootTempEdges(functionName, "after");
            return serializedReturnValue;
        }

        private static void LogInputGraphBeforeFilter(
            string functionName,
            string inputJson,
            IList<IEdge> formalParameters,
            IVertex inputRoot)
        {
            string jsonText = inputJson ?? "";
            string jsonPrefix = jsonText.Length <= 200
                ? jsonText
                : jsonText.Substring(0, 200);
            jsonPrefix = jsonPrefix.Replace("\r", " ").Replace("\n", " ");

            MinusZero.Instance.Log(
                0,
                "REST.ProcessUser",
                "inputJson function='" + functionName +
                "' length=" + jsonText.Length +
                " prefix='" + jsonPrefix + "'");

            int formalCount = 0;
            if (formalParameters != null)
            {
                foreach (IEdge formalParameterEdge in formalParameters)
                {
                    formalCount++;
                    MinusZero.Instance.Log(
                        0,
                        "REST.ProcessUser",
                        "formal function='" + functionName +
                        "' name='" + GraphUtil.GetStringValue(formalParameterEdge.To) + "'");
                }
            }

            MinusZero.Instance.Log(
                0,
                "REST.ProcessUser",
                "formals function='" + functionName + "' count=" + formalCount);

            int inputEdgeCount = inputRoot != null &&
                inputRoot.DisposedState == DisposeStateEnum.Live
                ? inputRoot.OutEdgesRaw.Count
                : -1;
            MinusZero.Instance.Log(
                0,
                "REST.ProcessUser",
                "inputRoot function='" + functionName + "' out=" + inputEdgeCount);

            if (inputRoot == null || inputRoot.DisposedState != DisposeStateEnum.Live)
                return;

            foreach (IEdge inputEdge in inputRoot.OutEdgesRaw)
            {
                bool isFormalParameter = IsFormalInputParameter(formalParameters, inputEdge.Meta);
                MinusZero.Instance.Log(
                    0,
                    "REST.ProcessUser",
                    "inputEdge function='" + functionName +
                    "' formal=" + isFormalParameter +
                    " " + DescribeEdgeForLog(inputEdge));
            }
        }

        private static void LogParameterEdges(string functionName, IVertex parametersStack)
        {
            int parameterCount = 0;
            foreach (IEdge parameterEdge in parametersStack.OutEdgesRaw)
            {
                parameterCount++;
                MinusZero.Instance.Log(
                    0,
                    "REST.ProcessUser",
                    "parameter function='" + functionName + "' " + DescribeEdgeForLog(parameterEdge));
            }

            MinusZero.Instance.Log(
                0,
                "REST.ProcessUser",
                "parameters function='" + functionName + "' count=" + parameterCount);
        }

        private static void LogRootTempEdges(string functionName, string phase)
        {
            IVertex tempVertex = MinusZero.Instance.Root.Get(false, "Temp");
            if (tempVertex == null)
            {
                MinusZero.Instance.Log(
                    0,
                    "REST.ProcessUser",
                    phase + " function='" + functionName + "' Temp=null");
                return;
            }

            int edgeCount = tempVertex.DisposedState == DisposeStateEnum.Live
                ? tempVertex.OutEdgesRaw.Count
                : -1;
            MinusZero.Instance.Log(
                0,
                "REST.ProcessUser",
                phase + " function='" + functionName + "' Temp out=" + edgeCount +
                " state=" + tempVertex.DisposedState);

            if (tempVertex.DisposedState != DisposeStateEnum.Live)
                return;

            foreach (IEdge tempEdge in tempVertex.OutEdgesRaw)
                MinusZero.Instance.Log(
                    0,
                    "REST.ProcessUser",
                    phase + " TempEdge " + DescribeEdgeForLog(tempEdge));
        }

        private static string DescribeEdgeForLog(IEdge edge)
        {
            if (edge == null)
                return "edge=null";

            return "meta='" + GraphUtil.GetStringValue(edge.Meta) +
                "' to={" + DescribeVertexForLog(edge.To) + "}";
        }

        private static string DescribeVertexForLog(IVertex vertex)
        {
            if (vertex == null)
                return "null";

            string storeIdentifier = vertex.Store == null ? "null" : vertex.Store.Identifier;
            string description = "value='" + GraphUtil.GetStringValue(vertex) +
                "' store=" + storeIdentifier +
                " state=" + vertex.DisposedState;

            if (vertex.DisposedState != DisposeStateEnum.Live)
                return description;

            description += " out=" + vertex.OutEdgesRaw.Count +
                " children=[" + DescribeChildNamesForLog(vertex) + "]";
            return description;
        }

        private static string DescribeChildNamesForLog(IVertex vertex)
        {
            const int maximumChildNames = 8;
            var childNames = new List<string>();
            foreach (IEdge childEdge in vertex.OutEdgesRaw)
            {
                if (childNames.Count >= maximumChildNames)
                    break;

                childNames.Add(
                    GraphUtil.GetStringValue(childEdge.Meta) +
                    "->" +
                    GraphUtil.GetStringValue(childEdge.To));
            }

            return string.Join(", ", childNames);
        }

        private static bool IsFormalInputParameter(IList<IEdge> formalParameters, IVertex metaVertex)
        {
            if (metaVertex == null || formalParameters == null)
                return false;

            foreach (IEdge formalParameterEdge in formalParameters)
            {
                if (formalParameterEdge.To == metaVertex)
                    return true;
            }

            return false;
        }

        private static string SerializeReturnValue(IVertex functionVertex, IVertex returnStack)
        {
            IList<IEdge> returnEdges = new List<IEdge>();
            foreach (IEdge returnEdge in returnStack)
            {
                if (returnEdge.To != null)
                    returnEdges.Add(returnEdge);
            }

            IVertex outputType = GraphUtil.GetQueryOutFirst(functionVertex, "Output", null);
            bool outputIsPrimitive = outputType == null ||
                TypeConverter.IsPrimitiveType(GraphUtil.GetStringValue(outputType));

            if (!outputIsPrimitive && returnEdges.Count == 1)
                return VertexToJson.VertexToJson_Process(returnEdges[0].To);

            IVertex returnVertex = MinusZero.Instance.CreateTempVertex();
            foreach (IEdge returnEdge in returnEdges)
                returnVertex.AddEdge(null, returnEdge.To);

            IVertex returnJsonVertex = returnVertex.AddVertex(VertexToJson_meta, "");
            return GraphUtil.GetStringValue(returnJsonVertex);
        }
    }
}
