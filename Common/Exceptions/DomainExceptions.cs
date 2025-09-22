namespace pointr.poc.Common.Exceptions;

/// <summary>
/// Exception thrown when a requested resource is not found.
/// Provides consistent error handling for missing entity scenarios.
/// </summary>
public class NotFoundException : Exception
{
    /// <summary>
    /// Gets the name of the entity type that was not found.
    /// </summary>
    public string EntityType { get; }

    /// <summary>
    /// Gets the identifier value that was used in the search.
    /// </summary>
    public object? EntityId { get; }

    /// <summary>
    /// Initializes a new instance of NotFoundException with entity details.
    /// </summary>
    /// <param name="entityType">Type of entity that was not found</param>
    /// <param name="entityId">Identifier that was searched for</param>
    public NotFoundException(string entityType, object? entityId) 
        : base($"{entityType} with identifier '{entityId}' was not found.")
    {
        EntityType = entityType;
        EntityId = entityId;
    }

    /// <summary>
    /// Initializes a new instance of NotFoundException with custom message.
    /// </summary>
    /// <param name="message">Custom error message</param>
    public NotFoundException(string message) : base(message)
    {
        EntityType = "Unknown";
        EntityId = null;
    }
}

/// <summary>
/// Exception thrown when a concurrency conflict occurs during data updates.
/// Indicates that the entity was modified by another operation since it was loaded.
/// </summary>
public class ConcurrencyException : Exception
{
    /// <summary>
    /// Gets the name of the entity type where concurrency conflict occurred.
    /// </summary>
    public string EntityType { get; }

    /// <summary>
    /// Gets the identifier of the entity with concurrency conflict.
    /// </summary>
    public object? EntityId { get; }

    /// <summary>
    /// Initializes a new instance of ConcurrencyException with entity details.
    /// </summary>
    /// <param name="entityType">Type of entity with concurrency conflict</param>
    /// <param name="entityId">Identifier of the conflicting entity</param>
    public ConcurrencyException(string entityType, object? entityId)
        : base($"Concurrency conflict occurred for {entityType} with identifier '{entityId}'. The entity has been modified by another operation.")
    {
        EntityType = entityType;
        EntityId = entityId;
    }

    /// <summary>
    /// Initializes a new instance of ConcurrencyException with custom message.
    /// </summary>
    /// <param name="message">Custom error message</param>
    public ConcurrencyException(string message) : base(message)
    {
        EntityType = "Unknown";
        EntityId = null;
    }
}