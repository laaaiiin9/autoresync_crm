namespace AutoResync.domain.Exceptions;

/// <summary>
/// Thrown when an operation conflicts with existing data (e.g., duplicate email or plate number).
/// </summary>
public class ConflictException : DomainException
{
    public ConflictException(string message) : base(message)
    {
    }
}
