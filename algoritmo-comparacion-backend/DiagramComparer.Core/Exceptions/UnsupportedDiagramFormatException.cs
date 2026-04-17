namespace DiagramComparer.Core.Exceptions;

public sealed class UnsupportedDiagramFormatException(string format)
    : InvalidOperationException($"The diagram format '{format}' is not supported.")
{
    public string Format { get; } = format;
}
