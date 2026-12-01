namespace Wdc.Domain;

/// <summary>A criteria that carries what to fetch.</summary>
public interface IProjectionCarrier<out TEntity>
    where TEntity : class
{
    /// <summary>A bean filled with <see cref="Mark"/> values; null for the repository's default.</summary>
    TEntity? Projection { get; }
}
