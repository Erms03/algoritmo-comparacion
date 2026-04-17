namespace DiagramComparer.Core.Models;

public sealed record PropertyChange(string PropertyName, string? LeftValue, string? RightValue);
