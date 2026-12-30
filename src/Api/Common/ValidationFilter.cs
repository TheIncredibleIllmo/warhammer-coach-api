using FluentValidation;

namespace Api.Common;

public sealed class ValidationFilter<T>(IValidator<T> validator) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var request = context.Arguments.OfType<T>().First();
        var checkedRequest = await validator.ValidateAsync(request, context.HttpContext.RequestAborted);
        if (checkedRequest.IsValid) return await next(context);

        var message = Language.T("Something in this request is not right.", "Hay algo incorrecto en esta solicitud.");
        return new Error(ErrorKind.Invalid, "invalid", message) { Fields = checkedRequest.ToDictionary() }.ToProblem();
    }
}
