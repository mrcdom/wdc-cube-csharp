// Generated from metadata/entities/TaskItem.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Domain;

namespace MyCubeApp.Domain;

/// <summary>A task to do.</summary>
public sealed class TaskItem : IKeyedEntity
{
    public static readonly EntityModel<TaskItem> Model = EntityModel.For(() => new TaskItem())
        .Key(ValueKinds.Int64, "id", i => i.Id, (i, value) => i.Id = value)
        .Field(ValueKinds.String, "title", i => i.Title, (i, value) => i.Title = value)
        .Field(ValueKinds.Boolean, "done", i => i.Done, (i, value) => i.Done = value)
        .Build();

    public long? Id { get; set; }

    public string? Title { get; set; }

    public bool? Done { get; set; }

    object? IKeyedEntity.Key => Id;

    // <custom-code>
    // </custom-code>
}
