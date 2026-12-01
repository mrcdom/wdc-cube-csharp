// Generated from metadata/entities/TaskItem.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Domain;

namespace MyCubeApp.Domain;

/// <summary>Which tasks, in which order: <c>new TaskItemCriteria().Done.Eq(false)</c>.</summary>
public sealed class TaskItemCriteria : Criteria<TaskItemCriteria, TaskItem, TaskItemOrderBy>
{
    public TaskItemCriteria()
    {
        TaskId = Comparable(ValueKinds.Int64, "taskId");
        Title = Text("title");
        Done = Equality(ValueKinds.Boolean, "done");
    }

    public ComparableCriterion<TaskItemCriteria, long?> TaskId { get; }

    public TextCriterion<TaskItemCriteria> Title { get; }

    public Criterion<TaskItemCriteria, bool?> Done { get; }

    // <custom-code>
    // </custom-code>
}
