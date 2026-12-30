using FluentValidation;

namespace Api.Common;

public sealed class ValidationFilter<T>(IValidator<T> validator) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var request = context.Arguments.OfType<T>().First();
        var result = await validator.ValidateAsync(request, context.HttpContext.RequestAborted);

        return result.IsValid ? await next(context) : Results.ValidationProblem(result.ToDictionary());
    }
}
