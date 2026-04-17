using System.Xml.Linq;
using DiagramComparer.Core.Models;

namespace DiagramComparer.Core.Normalization;

public sealed class GraphMlDiagramNormalizer : IDiagramNormalizer
{
    public bool CanHandle(string format) =>
        string.Equals(format, "graphml", StringComparison.OrdinalIgnoreCase);

    public NormalizedDiagram Normalize(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            throw new ArgumentException("Diagram content cannot be empty.", nameof(content));
        }

        var document = XDocument.Parse(content, LoadOptions.PreserveWhitespace);
        var root = document.Root;
        if (root is null || !string.Equals(root.Name.LocalName, "graphml", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("The provided XML does not have a valid <graphml> root node.");
        }

        var graphElement = root
            .Descendants()
            .FirstOrDefault(element => string.Equals(element.Name.LocalName, "graph", StringComparison.OrdinalIgnoreCase));

        if (graphElement is null)
        {
            throw new InvalidOperationException("The provided GraphML does not contain a <graph> element.");
        }

        return new NormalizedDiagram
        {
            DiagramId = graphElement.Attribute("id")?.Value,
            DiagramType = graphElement.Attribute("edgedefault")?.Value,
            Nodes = graphElement
                .Elements()
                .Where(element => string.Equals(element.Name.LocalName, "node", StringComparison.OrdinalIgnoreCase))
                .Select(ParseNode)
                .ToList(),
            Edges = graphElement
                .Elements()
                .Where(element => string.Equals(element.Name.LocalName, "edge", StringComparison.OrdinalIgnoreCase))
                .Select(ParseEdge)
                .ToList()
        };
    }

    private static DiagramNode ParseNode(XElement nodeElement)
    {
        var properties = ParseDataProperties(nodeElement);

        return new DiagramNode
        {
            Id = nodeElement.Attribute("id")?.Value ?? string.Empty,
            Type = TryGetProperty(properties, "type") ?? string.Empty,
            Label = TryGetProperty(properties, "label") ?? TryGetProperty(properties, "name"),
            Properties = properties
        };
    }

    private static DiagramEdge ParseEdge(XElement edgeElement)
    {
        var properties = ParseDataProperties(edgeElement);

        return new DiagramEdge
        {
            Id = edgeElement.Attribute("id")?.Value ?? string.Empty,
            SourceId = edgeElement.Attribute("source")?.Value ?? string.Empty,
            TargetId = edgeElement.Attribute("target")?.Value ?? string.Empty,
            Type = TryGetProperty(properties, "type") ?? string.Empty,
            Label = TryGetProperty(properties, "label") ?? TryGetProperty(properties, "name"),
            Properties = properties
        };
    }

    private static Dictionary<string, string?> ParseDataProperties(XElement parentElement)
    {
        var properties = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

        foreach (var dataElement in parentElement.Elements().Where(element =>
                     string.Equals(element.Name.LocalName, "data", StringComparison.OrdinalIgnoreCase)))
        {
            var key = dataElement.Attribute("key")?.Value;
            if (string.IsNullOrWhiteSpace(key))
            {
                continue;
            }

            var value = dataElement.Value?.Trim();
            if (string.IsNullOrWhiteSpace(value))
            {
                var descendantLabel = dataElement
                    .Descendants()
                    .Select(element => element.Value?.Trim())
                    .FirstOrDefault(candidate => !string.IsNullOrWhiteSpace(candidate));

                value = descendantLabel;
            }

            properties[key] = value;
        }

        return properties;
    }

    private static string? TryGetProperty(IReadOnlyDictionary<string, string?> properties, string key)
    {
        return properties.TryGetValue(key, out var value) ? value : null;
    }
}
