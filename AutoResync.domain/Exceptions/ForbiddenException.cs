namespace AutoResync.domain.Exceptions;

/// <summary>
/// Thrown when an authenticated user attempts an action outside their role, tenant, or branch scope.
/// </summary>
public class ForbiddenException : DomainException
{
    public ForbiddenException(string message = "You do not have permission to perform this action.")
        : base(message)
    {
    }
}
