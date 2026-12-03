namespace Trysac.EfCoreMigrationsReview;

/// <summary>Base error of this library, carrying a stable machine-readable code.</summary>
public sealed class EfrevException : Exception
{
    /// <summary>Initializes a new instance with the generic code.</summary>
    public EfrevException()
        : this("efrev_error", "efrev error")
    {
    }

    /// <summary>Initializes a new instance with a message and the generic code.</summary>
    /// <param name="message">The error message.</param>
    public EfrevException(string message)
        : this("efrev_error", message)
    {
    }

    /// <summary>Initializes a new instance with a message, a cause and the generic code.</summary>
    /// <param name="message">The error message.</param>
    /// <param name="innerException">The cause.</param>
    public EfrevException(string message, Exception innerException)
        : base(message, innerException)
    {
        Code = "efrev_error";
    }

    /// <summary>Initializes a new instance with a code and a message.</summary>
    /// <param name="code">Stable machine-readable code.</param>
    /// <param name="message">The error message (never contains input text).</param>
    public EfrevException(string code, string message)
        : base(message)
    {
        Code = code;
    }

    /// <summary>Gets the stable machine-readable error code.</summary>
    public string Code { get; }
}
