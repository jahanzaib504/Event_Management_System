

namespace Backend.Application.Exceptions;


public abstract class CustomException : Exception
{
    public int StatusCode { get; }

    protected CustomException(string message, int statusCode = 400) : base(message)
    {
        StatusCode = statusCode;
    }
}

public class NotFoundException : CustomException
{
    public NotFoundException(string message) : base(message, 404) { }
}

public class ConflictException : CustomException
{
    public ConflictException(string message) : base(message, 409) { }
}

public class UnauthorizedException : CustomException
{
    public UnauthorizedException(string message) : base(message, 401) { }
}

public class ForbiddenException : CustomException
{
    public ForbiddenException(string message) : base(message, 403) { }
}

public class BadRequestException : CustomException
{
    public BadRequestException(string message) : base(message, 400) { }
}

