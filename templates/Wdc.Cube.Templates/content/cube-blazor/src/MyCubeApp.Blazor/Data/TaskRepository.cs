using MyCubeApp.Domain;
using Wdc.Generators;
using Wdc.Persistence;

namespace MyCubeApp.Blazor.Data;

/// <summary>
/// The tasks in their table. The mapping and the criteria's SQL are generated: a column per field, by its name; what is
/// said here is what does not follow from it.
/// </summary>
[SqlTable(typeof(TaskItem), "task", "tk", GeneratedKey = true)]
[Criterion(nameof(TaskCriteria.TaskId), "id")]
public sealed partial class TaskRepository(Database database)
    : SqlRepository<TaskItem, TaskCriteria, long>(database, Mapping), ITaskRepository
{
    private static partial IReadOnlyList<SortSpec> Sorting(TaskOrderBy order) => order switch
    {
        TaskOrderBy.TitleAToZ => [SortSpec.Asc("title"), SortSpec.Asc("id")],
        _ => [SortSpec.Asc("id")],
    };
}
