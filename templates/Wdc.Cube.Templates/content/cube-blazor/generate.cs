#:package Wdc.Generators
#:property PublishAot=false

// Writes the code of the entities described in metadata/: in src/MyCubeApp.Presentation/Domain the entity, its
// criteria, its orderings and its repository's contract; in src/MyCubeApp.Blazor/Data its SQL repository
// (metadata/targets/csharp.json says where). Run it after changing a file of metadata/, from this folder:
//     dotnet run generate.cs
// Code written by hand goes between "// <custom-code>" and "// </custom-code>" in a generated file, and is kept.
using Wdc.Generators;

var here = Path.GetDirectoryName(Path.GetFullPath("generate.cs"))!;
foreach (var path in CodeGenerator.Write(Path.Combine(here, "metadata")))
{
    Console.WriteLine($"wrote {Path.GetRelativePath(here, path)}");
}
