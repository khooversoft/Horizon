namespace Toolbox.Data;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Enum)]
public class ModelTitleAttribute : Attribute
{
    public string? Title { get; init; }
    public string? Description { get; init; }
}
