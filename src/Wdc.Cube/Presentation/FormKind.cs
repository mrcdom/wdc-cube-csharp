namespace Wdc.Cube;

/// <summary>How a value of a form is read.</summary>
public enum FormKind
{
    Int32,
    Int64,
    Double,
    Decimal,
    Boolean,
    Text,

    /// <summary>Text the view ciphered with the session's key (a password): read deciphered.</summary>
    Secret,
}
