// Generated from metadata/entities/TaskItem.json: change the description there.
// In this file, only the custom area is kept.
using MyCubeApp.Domain;
using Wdc.Persistence;

namespace MyCubeApp.Blazor.Data;

/// <summary>
/// The tasks in their table: how each field is stored, and how each criterion and ordering turn into SQL.
/// </summary>
public sealed class TaskItemRepository(Database database)
    : SqlRepository<TaskItem, TaskItemCriteria, long>(database, Mapping), ITaskItemRepository
{
    public static readonly EntityMapping<TaskItem> Mapping = EntityMapping.For(TaskItem.Model, "task", "tk")
        .Key("id", generated: true)
        .Column("title")
        .Column("done")
        .Conditions<TaskItemCriteria>(Conditions)
        .Ordering<TaskItemOrderBy>(order => order switch
        {
            TaskItemOrderBy.TitleAToZ => [SortSpec.Asc("title"), SortSpec.Asc("id")],
            _ => [SortSpec.Asc("id")], // OldestFirst
        })
        .Build();

    /// <summary>The criteria of TaskItem as SQL conditions on its table.</summary>
    private static ISqlFragment? Conditions(TaskItemCriteria criteria, FilterContext context) => Sql.And([
        context.Translate("id", criteria.TaskId),
        context.Translate("title", criteria.Title),
        context.Translate("done", criteria.Done),
        context.AnyOf(criteria.AnyOf, group => Conditions(group, context)),
    ]);

    // <custom-code>
    // </custom-code>
}
