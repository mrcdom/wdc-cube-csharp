#!/usr/bin/env bash
# Installs the packages in a folder into a new project outside the repository and builds and runs it: what someone
# who takes them from NuGet would do. Usage:  scripts/check-packages.sh <packages folder> <version>
set -euo pipefail

packages="$(cd "$1" && pwd)"
version="$2"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

# Its own package cache: a package of the same version restored earlier would stand in for the one being checked. It
# is beside the project, not in it: the project compiles every .cs file under its folder.
export NUGET_PACKAGES="$work/nuget"
project="$work/check"
mkdir -p "$project"

cat > "$project/nuget.config" <<XML
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="local" value="$packages" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="local"><package pattern="Wdc.*" /></packageSource>
    <packageSource key="nuget.org"><package pattern="*" /></packageSource>
  </packageSourceMapping>
</configuration>
XML

references=""
for package in "$packages"/Wdc.*."$version".nupkg; do
    id="$(basename "$package" ".$version.nupkg")"
    [ "$id" != Wdc.Cube.Templates ] || continue # a template is installed with dotnet new: check-template.sh checks it
    references+="    <PackageReference Include=\"$id\" Version=\"$version\" />"$'\n'
done
[ -n "$references" ] || { echo "check-packages: no Wdc.* $version package in $packages" >&2; exit 1; }

cat > "$project/Check.csproj" <<XML
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
  </PropertyGroup>
  <ItemGroup>
$references  </ItemGroup>
</Project>
XML

# A metadata folder with one entity and one scope, for the generator taken from its package.
mkdir -p "$work/metadata/entities" "$work/metadata/scopes" "$work/metadata/targets"
cat > "$work/metadata/targets/csharp.json" <<'JSON'
{
  "format": 1,
  "source": "metadata",
  "domain": { "directory": "../domain", "namespace": "Check.Domain" },
  "persistence": { "directory": "../persistence", "namespace": "Check.Persistence" },
  "scopes": { "namespace": "Check" },
  "wires": { "directory": "../wire", "namespace": "Check.Wire", "catalog": "CheckWires" }
}
JSON
cat > "$work/metadata/entities/Item.json" <<'JSON'
{
  "format": 1,
  "entity": "Item",
  "module": "items",
  "table": "item",
  "alias": "it",
  "key": { "name": "id", "type": "int64" },
  "orderings": [ { "name": "BY_ID", "by": ["id"] } ]
}
JSON
cat > "$work/metadata/scopes/ItemScope.json" <<'JSON'
{
  "format": 1,
  "scope": "ItemScope",
  "vid": "c0ffee000001",
  "actions": [ { "name": "onOpen", "code": 1, "params": [ { "name": "p.id", "type": "int64" } ] } ]
}
JSON

cat > "$project/Program.cs" <<'CS'
using Wdc.Cube;
using Wdc.Cube.Remote;
using Wdc.Cube.Testing;
using Wdc.Generators;

var dispatcher = new ManualDispatcher();
var place = Place.Root.Child<CubeApplication>("check", _ => throw new NotSupportedException());

// The writer, taken from its package: the five files of the entity, the scope's wire and the catalog.
var files = CodeGenerator.Render(args[0], _ => null);

// The remote package reads a form.
var id = FormParam.Int64("p.id").Read(new FormData(new Dictionary<string, string?> { ["p.id"] = "7" }));

Console.WriteLine(place.PathName == "check" && dispatcher.PendingCount == 0 && files.Count == 7 && id == 7
    && new WireCatalog([]).All.Count == 0 ? "packages ok" : "unexpected");
CS

result="$(dotnet run --project "$project/Check.csproj" -- "$work/metadata")"
echo "$result"
[ "$result" = "packages ok" ]
