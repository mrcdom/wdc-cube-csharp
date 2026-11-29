using Wdc.Generators;

namespace MyCubeApp.Domain;

/// <summary>A task to do. <c>TaskItem.Model</c>, which the repositories read and write it by, is generated.</summary>
[Entity]
public sealed partial class TaskItem
{
    public long? Id { get; set; }

    public string? Title { get; set; }

    public bool? Done { get; set; }
}
