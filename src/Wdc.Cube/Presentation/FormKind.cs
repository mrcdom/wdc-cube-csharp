namespace Wdc.Cube;

/// <summary>How a value of a form is read.</summary>
public enum FormKind
{
    /// <summary>A 32-bit integer.</summary>
    Int32,

    /// <summary>A 64-bit integer.</summary>
    Int64,

    /// <summary>A double-precision number.</summary>
    Double,

    /// <summary>A decimal number.</summary>
    Decimal,

    /// <summary>A flag.</summary>
    Boolean,

    /// <summary>Text, as sent.</summary>
    Text,

    /// <summary>Text the view ciphered with the session's key (a password): read deciphered.</summary>
    Secret,
}
