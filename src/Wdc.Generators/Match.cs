namespace Wdc.Generators;

/// <summary>What a filter can ask of a value.</summary>
internal enum Match
{
    /// <summary>Equal, different, in a list, null.</summary>
    Equality,

    /// <summary>Equality, and greater or less than.</summary>
    Comparable,

    /// <summary>Equality, and like, starting with, containing.</summary>
    Text,
}
