using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Common;

public enum ErrorKind
{
    NotFound,
    Invalid,
    Unreadable,
}

/// <summary>Something that can be expected to go wrong. <paramref name="Message"/> is for the player, in their language.</summary>
public sealed record Error(ErrorKind Kind, string Code, string Message)
{
    /// <summary>What is wrong with each field of the request.</summary>
    public IDictionary<string, string[]> Fields { get; init; } = new Dictionary<string, string[]>();

    public static Error NotFound(string code, string message) => new(ErrorKind.NotFound, code, message);
}

/// <summary>Nothing to return, but it worked.</summary>
public readonly record struct Done;

/// <summary>
/// The value, or the reason there is none. Handlers and repositories return this instead of null or an exception.
/// Exceptions are left for what nobody can expect, such as a lost database.
/// </summary>
public sealed class Result<T>
{
    private readonly T? _value;
    private readonly Error? _error;

    private Result(T? value, Error? error) => (_value, _error) = (value, error);

    public static implicit operator Result<T>(T value) => new(value, null);

    public static implicit operator Result<T>(Error error) => new(default, error);

    /// <summary>True with the value, or false with the error.</summary>
    public bool Get([MaybeNullWhen(false)] out T value, [NotNullWhen(false)] out Error? error)
    {
        (value, error) = (_value, _error);
        return _error is null;
    }
}

public static class Result
{
    /// <summary>For interfaces, which C# does not convert by itself.</summary>
    public static Result<T> Ok<T>(T value) => value;

    /// <summary>The only place where a result becomes HTTP: the plain value, or problem details.</summary>
    public static Results<Ok<T>, ProblemHttpResult> ToHttp<T>(this Result<T> result) =>
        result.Get(out var value, out var error) ? TypedResults.Ok(value) : error.ToProblem();

    public static Results<NoContent, ProblemHttpResult> ToHttp(this Result<Done> result) =>
        result.Get(out _, out var error) ? TypedResults.NoContent() : error.ToProblem();

    public static ProblemHttpResult ToProblem(this Error error)
    {
        var problem = new HttpValidationProblemDetails(error.Fields)
        {
            Title = error.Message,
            Status = error.Kind switch
            {
                ErrorKind.NotFound => StatusCodes.Status404NotFound,
                ErrorKind.Invalid => StatusCodes.Status400BadRequest,
                _ => StatusCodes.Status500InternalServerError,
            },
        };
        problem.Extensions["code"] = error.Code;
        return TypedResults.Problem(problem);
    }
}
