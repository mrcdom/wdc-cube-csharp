namespace Wdc.Domain;

/// <summary>
/// Markers for projection beans: a field holding one of these means "wanted". The value itself is never read.
/// <code>var projection = new Purchase { Id = Mark.Int64, BuyDate = Mark.Instant, User = new User { Id = Mark.Int64 } };</code>
/// </summary>
public static class Mark
{
    /// <summary>Marks an <see cref="int"/> field.</summary>
    public const int Int32 = 1;

    /// <summary>Marks a <see cref="long"/> field.</summary>
    public const long Int64 = 1L;

    /// <summary>Marks a <see cref="double"/> field.</summary>
    public const double Double = 1d;

    /// <summary>Marks a <see cref="decimal"/> field.</summary>
    public const decimal Decimal = 1m;

    /// <summary>Marks a <see cref="string"/> field.</summary>
    public const string String = "~";

    /// <summary>Marks a <see cref="bool"/> field (true, since a false would look like a value left out).</summary>
    public const bool Boolean = true;

    /// <summary>Marks a <see cref="DateTimeOffset"/> field.</summary>
    public static DateTimeOffset Instant => DateTimeOffset.UnixEpoch;

    /// <summary>Marks a <see cref="DateOnly"/> field.</summary>
    public static DateOnly Date => new(1970, 1, 1);

    /// <summary>Marks a <see cref="Guid"/> field.</summary>
    public static Guid Uuid => Guid.Empty;

    /// <summary>Marks a byte array field.</summary>
    public static byte[] Bytes => [];

    /// <summary>Marks an enum field.</summary>
    public static TEnum Enum<TEnum>()
        where TEnum : struct, System.Enum => default;

    /// <summary>A collection projection: the shape of each item, optionally filtered, ordered and sliced.</summary>
    public static ProjectionList<T> List<T>(T shape, object? criteria = null, int? limit = null, int? offset = null)
        where T : class => new(shape, criteria, limit, offset);
}
