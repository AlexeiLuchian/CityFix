namespace SP2026.Business.Exceptions.TokenExceptions;

public class InvalidTokenException : Exception
{
    public InvalidTokenException(string message = "Invalid token") : base(message) { }
}

public class InvalidRefreshTokenTypeException : Exception
{
    public InvalidRefreshTokenTypeException(string message = "Token is not a refresh token")
        : base(message) { }
}
