using m0.Foundation;
using m0.Graph;
using System.Collections.Generic;
using System.Text.Json;

namespace m0.Lib.REST
{
    /// <summary>
    /// Handles conversion between GVM types and JSON/OpenAPI types.
    /// </summary>
    public static class TypeConverter
    {
        // Primitive type names in GVM
        private static readonly HashSet<string> PrimitiveTypes = new HashSet<string>
        {
            "String", "Integer", "Float", "Double", "Boolean", "Decimal", "Null"
        };

        /// <summary>
        /// Checks if the given type name is a primitive GVM type.
        /// </summary>
        public static bool IsPrimitiveType(string typeName)
        {
            return PrimitiveTypes.Contains(typeName);                  
        }

        /// <summary>
        /// Gets the GVM type name from a JSON element value kind.
        /// </summary>
        public static string GetGvmTypeNameFromJsonElement(JsonElement value)
        {
            switch (value.ValueKind)
            {
                case JsonValueKind.String:
                    return "String";
                case JsonValueKind.Number:
                    if (value.TryGetInt64(out _))
                        return "Integer";
                    return "Double";
                case JsonValueKind.True:
                case JsonValueKind.False:
                    return "Boolean";
                case JsonValueKind.Null:
                    return "Null";
                default:
                    return "String";
            }
        }

        /// <summary>
        /// Converts a JSON element to a .NET primitive value.
        /// </summary>
        public static object ConvertJsonElementToPrimitive(JsonElement value)
        {
            switch (value.ValueKind)
            {
                case JsonValueKind.String:
                    return value.GetString();
                case JsonValueKind.Number:
                    if (value.TryGetInt32(out int intValue))
                        return intValue;
                    return value.GetDouble();
                case JsonValueKind.True:
                    return true;
                case JsonValueKind.False:
                    return false;
                case JsonValueKind.Null:
                    return null;
                default:
                    return value.ToString();
            }
        }

        /// <summary>
        /// Writes the OpenAPI type definition for a GVM type.
        /// </summary>
        public static void WriteOpenApiTypeDefinition(Utf8JsonWriter writer, string typeName, bool isNullable = false)
        {
            writer.WriteStartObject();

            switch (typeName)
            {
                case "Integer":
                    writer.WriteString("type", "integer");
                    writer.WriteString("format", "int32");
                    break;
                case "Float":
                case "Double":
                case "Decimal":
                    writer.WriteString("type", "number");
                    writer.WriteString("format", "double");
                    break;
                case "Boolean":
                    writer.WriteString("type", "boolean");
                    break;
                case "Null":
                    writer.WriteString("type", "string");
                    isNullable = true;
                    break;
                case "String":
                default:
                    writer.WriteString("type", "string");
                    break;
            }

            if (isNullable)
                writer.WriteBoolean("nullable", true);

            writer.WriteEndObject();
        }

        public enum VertexSchemaKind
        {
            Primitive,
            Class,
            Enum,
            Automata,
            Unknown
        }

        /// <summary>
        /// Enum declared with $Is Enum, EnumValue edges, or $Inherits EnumBase.
        /// Automata is excluded: its meta inherits Enum, so this check is not $Is Automata.
        /// </summary>
        public static bool IsEnumType(IVertex typeVertex)
        {
            return typeVertex != null && DetermineKind(typeVertex) == VertexSchemaKind.Enum;
        }

        /// <summary>
        /// Automata declared with $Is Automata or own State edges.
        /// Checked before Enum because the Automata meta inherits Enum.
        /// </summary>
        public static bool IsAutomataType(IVertex typeVertex)
        {
            return typeVertex != null && DetermineKind(typeVertex) == VertexSchemaKind.Automata;
        }

        /// <summary>
        /// Classifies a type vertex.
        /// </summary>
        public static VertexSchemaKind ClassifyType(IVertex typeVertex)
        {
            if (typeVertex == null)
                return VertexSchemaKind.Unknown;

            return DetermineKind(typeVertex);
        }

        public static IList<string> GetDeclaredNames(IVertex typeVertex, VertexSchemaKind kind)
        {
            if (typeVertex == null)
                return new List<string>();

            if (kind == VertexSchemaKind.Enum)
                return GetOwnChildValues(typeVertex, "EnumValue");

            if (kind == VertexSchemaKind.Automata)
                return GetOwnChildValues(typeVertex, "State");

            return new List<string>();
        }

        public static IList<KeyValuePair<string, IList<string>>> GetAutomataTransitions(IVertex automataVertex)
        {
            var transitions = new List<KeyValuePair<string, IList<string>>>();
            if (automataVertex == null)
                return transitions;

            foreach (string stateName in GetOwnChildValues(automataVertex, "State"))
            {
                IVertex stateVertex = FindDirectChild(automataVertex, "State", stateName);
                IList<string> targets = stateVertex == null
                    ? new List<string>()
                    : GetOwnChildValues(stateVertex, "Transition");
                transitions.Add(new KeyValuePair<string, IList<string>>(stateName, targets));
            }

            return transitions;
        }

        public static IVertex FindDirectChild(IVertex parent, string metaName, string childValue)
        {
            if (parent == null || string.IsNullOrEmpty(metaName) || string.IsNullOrEmpty(childValue))
                return null;

            IVertex inheritedCandidate = null;
            foreach (IEdge edge in GraphUtil.GetQueryOut(parent, metaName, childValue))
            {
                if (edge.To == null)
                    continue;

                if (edge.From == parent)
                    return edge.To;

                if (inheritedCandidate == null)
                    inheritedCandidate = edge.To;
            }

            return inheritedCandidate;
        }

        private static VertexSchemaKind DetermineKind(IVertex typeVertex)
        {
            // Automata meta inherits Enum, so Automata wins over Enum.
            if (GraphUtil.ExistQueryOut(typeVertex, "$Is", "Automata") || HasOwnEdge(typeVertex, "State"))
                return VertexSchemaKind.Automata;

            if (GraphUtil.ExistQueryOut(typeVertex, "$Is", "Enum")
                || HasOwnEdge(typeVertex, "EnumValue")
                || GraphUtil.ExistQueryOut(typeVertex, "$Inherits", "EnumBase"))
                return VertexSchemaKind.Enum;

            // Primitive names stay scalars even when the type vertex inherits meta edges.
            if (IsPrimitiveType(GraphUtil.GetStringValue(typeVertex)))
                return VertexSchemaKind.Primitive;

            if (GraphUtil.ExistQueryOut(typeVertex, "Attribute", null)
                || GraphUtil.ExistQueryOut(typeVertex, "Aggregation", null)
                || GraphUtil.ExistQueryOut(typeVertex, "Association", null))
                return VertexSchemaKind.Class;

            return VertexSchemaKind.Unknown;
        }

        private static bool HasOwnEdge(IVertex vertex, string metaName)
        {
            if (vertex == null || vertex.OutEdgesRaw == null)
                return false;

            foreach (IEdge edge in vertex.OutEdgesRaw)
            {
                if (GraphUtil.GetStringValue(edge.Meta) == metaName)
                    return true;
            }

            return false;
        }

        private static IList<string> GetOwnChildValues(IVertex parent, string metaName)
        {
            var ownValues = new List<string>();
            var inheritedValues = new List<string>();

            foreach (IEdge edge in GraphUtil.GetQueryOut(parent, metaName, null))
            {
                string value = GraphUtil.GetStringValue(edge.To);
                if (string.IsNullOrEmpty(value))
                    continue;

                if (edge.From == parent)
                {
                    if (!ownValues.Contains(value))
                        ownValues.Add(value);
                }
                else if (!inheritedValues.Contains(value))
                {
                    inheritedValues.Add(value);
                }
            }

            return ownValues.Count > 0 ? ownValues : inheritedValues;
        }
    }
}
