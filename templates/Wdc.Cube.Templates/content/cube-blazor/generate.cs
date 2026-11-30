#:package Wdc.Generators
#:property PublishAot=false

// Describes the entities and writes their code: in src/MyCubeApp.Presentation/Domain the entity, its criteria, its
// orderings and its repository's contract; in src/MyCubeApp.Blazor/Data its SQL repository. Run it after changing the
// description, from this folder:
//     dotnet run generate.cs
// Code written by hand goes between "// <custom-code>" and "// </custom-code>" in a generated file, and is kept.
using Wdc.Generators;
using static Wdc.Generators.SortColumn;

var model = new DomainModel();

model.Entity("TaskItem", group: "Domain", table: "task", alias: "tk")
    .Summary(GeneratedType.Entity, "A task to do.")
    .Summary(GeneratedType.Criteria, "Which tasks, in which order: <c>new TaskItemCriteria().Done.Eq(false)</c>.")
    .Summary(GeneratedType.Contract,
        "Where the tasks are kept. The presenters only know this contract; the host gives them the one over the database.")
    .Summary(GeneratedType.Repository,
        "The tasks in their table: how each field is stored, and how each criterion and ordering turn into SQL.")
    .Key("Id", FieldType.Int64, generated: true)
    .Field("Title", FieldType.Text)
    .Field("Done", FieldType.Boolean)
    .Filter("TaskId", Match.Comparable, on: "Id")
    .Filter("Title", Match.Text)
    .Filter("Done", Match.Equality)
    .Ordering("OldestFirst", Asc("Id"))
    .Ordering("TitleAToZ", Asc("Title"), Asc("Id"));

var here = Path.GetDirectoryName(Path.GetFullPath("generate.cs"))!;
var layout = new CodeLayout(
    "generate.cs",
    Path.Combine(here, "src", "MyCubeApp.Presentation"), "MyCubeApp",
    Path.Combine(here, "src", "MyCubeApp.Blazor", "Data"), "MyCubeApp.Blazor.Data");

foreach (var path in model.Write(layout))
{
    Console.WriteLine($"wrote {Path.GetRelativePath(here, path)}");
}
