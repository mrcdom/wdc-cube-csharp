namespace Wdc.Generators;

/// <summary>Where the wires go.</summary>
/// <param name="Source">What the header of each file names as its origin, such as the path of the description.</param>
/// <param name="Directory">The folder of the wires.</param>
/// <param name="Namespace">The namespace of that folder.</param>
/// <param name="Catalog">The name of the class that lists every wire (<c>StoreWires</c>).</param>
public sealed record WireLayout(string Source, string Directory, string Namespace, string Catalog);
