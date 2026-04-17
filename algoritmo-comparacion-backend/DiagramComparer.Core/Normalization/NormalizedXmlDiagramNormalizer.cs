using System.Xml.Linq;
using DiagramComparer.Core.Models;

namespace DiagramComparer.Core.Normalization;

public sealed class NormalizedXmlDiagramNormalizer : IDiagramNormalizer
{
    public bool CanHandle(string format) =>
        string.Equals(format, "normalized-xml", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(format, "xml", StringComparison.OrdinalIgnoreCase);

    public NormalizedDiagram Normalize(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            throw new ArgumentException("Diagram content cannot be empty.", nameof(content));
        }

        var document = XDocument.Parse(content, LoadOptions.PreserveWhitespace);
        var root = document.Root;
        if (root is null || !string.Equals(root.Name.LocalName, "diagram", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("The provided XML does not have a valid <diagram> root node.");
        }

        return new NormalizedDiagram
        {
            DiagramId = root.Attribute("id")?.Value,
            DiagramType = root.Attribute("type")?.Value,
            Nodes = root.Element("nodes")?
                .Elements("node")
                .Select(ParseNode)
                .ToList() ?? [],
            Edges = root.Element("edges")?
                .Elements("edge")
                .Select(ParseEdge)
                .ToList() ?? []
        };
    }

    private static DiagramNode ParseNode(XElement nodeElement)
    {
        return new DiagramNode
        {
            Id = nodeElement.Attribute("id")?.Value ?? string.Empty,
            Type = nodeElement.Attribute("type")?.Value ?? string.Empty,
            Label = nodeElement.Attribute("label")?.Value,
            Properties = ParseProperties(nodeElement)
        };
    }

    private static DiagramEdge ParseEdge(XElement edgeElement)
    {
        return new DiagramEdge
        {
            Id = edgeElement.Attribute("id")?.Value ?? string.Empty,
            SourceId = edgeElement.Attribute("sourceId")?.Value ?? string.Empty,
            TargetId = edgeElement.Attribute("targetId")?.Value ?? string.Empty,
            Type = edgeElement.Attribute("type")?.Value ?? string.Empty,
            Label = edgeElement.Attribute("label")?.Value,
            Properties = ParseProperties(edgeElement)
        };
    }

    private static Dictionary<string, string?> ParseProperties(XElement parentElement)
    {
        return parentElement.Element("properties")?
            .Elements("property")
            .Where(propertyElement => !string.IsNullOrWhiteSpace(propertyElement.Attribute("name")?.Value))
            .ToDictionary(
                propertyElement => propertyElement.Attribute("name")!.Value,
                propertyElement => propertyElement.Attribute("value")?.Value,
                StringComparer.OrdinalIgnoreCase)
            ?? new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
    }
}
