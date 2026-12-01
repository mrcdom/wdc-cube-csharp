// Generated from metadata/entities/TaskItem.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Domain;

namespace MyCubeApp.Domain;

/// <summary>
/// Where the tasks are kept. The presenters only know this contract; the host gives them the one over the database.
/// </summary>
public interface ITaskItemRepository : IRepository<TaskItem, TaskItemCriteria, long>
{
    // <custom-code>
    // </custom-code>
}
