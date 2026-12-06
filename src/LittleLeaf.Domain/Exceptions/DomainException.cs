namespace LittleLeaf.Domain.Exceptions;

public class DomainException : Exception
{
    public string Code { get; }

    public DomainException(string code, string message) : base(message)
    {
        Code = code;
    }
}

public class NotFoundException : DomainException
{
    public NotFoundException(string message) : base("NOT_FOUND", message) { }
}

public class ForbiddenException : DomainException
{
    public ForbiddenException(string message) : base("FORBIDDEN", message) { }
}

public class ConflictException : DomainException
{
    public ConflictException(string message) : base("CONFLICT", message) { }
}

public class ValidationException : DomainException
{
    public IDictionary<string, string[]> Errors { get; }

    public ValidationException(string message, IDictionary<string, string[]>? errors = null)
        : base("VALIDATION_ERROR", message)
    {
        Errors = errors ?? new Dictionary<string, string[]>();
    }
}

public class UnauthorizedException : DomainException
{
    public UnauthorizedException(string message) : base("UNAUTHORIZED", message) { }
}
