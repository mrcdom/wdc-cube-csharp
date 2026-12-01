namespace Wdc.Domain;

/// <summary>A comparison a criterion can ask for.</summary>
public enum Operator
{
    /// <summary>Equal to the value.</summary>
    Eq,

    /// <summary>Different from the value.</summary>
    Ne,

    /// <summary>Greater than the value.</summary>
    Gt,

    /// <summary>Greater than or equal to the value.</summary>
    Ge,

    /// <summary>Less than the value.</summary>
    Lt,

    /// <summary>Less than or equal to the value.</summary>
    Le,

    /// <summary>Matches the pattern (<c>%</c> any run, <c>_</c> one character), case-sensitive.</summary>
    Like,

    /// <summary>Matches the pattern, ignoring case.</summary>
    ILike,

    /// <summary>Between the two values, inclusive.</summary>
    Between,

    /// <summary>One of the values; none matches nothing.</summary>
    In,

    /// <summary>Has no value.</summary>
    IsNull,

    /// <summary>Has a value.</summary>
    IsNotNull,
}
