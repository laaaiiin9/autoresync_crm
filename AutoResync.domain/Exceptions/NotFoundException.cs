namespace AutoResync.domain.Exceptions;

/// <summary>
/// Thrown when a requested entity or resource cannot be found.
/// </summary>
public class NotFoundException : DomainException
{
    public NotFoundException(string entityName, object key)
        : base($"{entityName} with identifier '{key}' was not found.")
    {
    }

    public NotFoundException(string message) : base(message)
    {
    }
}
