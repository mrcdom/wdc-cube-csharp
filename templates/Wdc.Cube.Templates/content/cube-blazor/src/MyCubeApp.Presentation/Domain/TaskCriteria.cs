using Wdc.Domain;

namespace MyCubeApp.Domain;

/// <summary>Which tasks, in which order: <c>new TaskCriteria().Done.Eq(false)</c>.</summary>
public sealed partial class TaskCriteria : Criteria<TaskCriteria, TaskItem, TaskOrderBy>
{
    public partial ComparableCriterion<TaskCriteria, long?> TaskId { get; }

    public partial TextCriterion<TaskCriteria> Title { get; }

    public partial Criterion<TaskCriteria, bool?> Done { get; }
}
