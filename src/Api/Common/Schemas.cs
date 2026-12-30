using System.Text.Json.Serialization.Metadata;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Api.Common;

/// <summary>Makes the OpenAPI document say what the API really sends.</summary>
public static class Schemas
{
    public static Task Complete(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken ct)
    {
        if (context.JsonPropertyInfo is null && context.JsonTypeInfo.Type.IsAssignableTo(typeof(ProblemDetails)))
        {
            schema.Properties ??= new Dictionary<string, IOpenApiSchema>();
            schema.Properties["code"] = new OpenApiSchema { Type = JsonSchemaType.String, Description = "Names the problem, the same in every language." };
        }

        foreach (var property in context.JsonTypeInfo.Properties.Where(IsComputed))
        {
            if (schema.Properties?.TryGetValue(property.Name, out var found) != true || found is not OpenApiSchema value) continue;
            value.Type &= ~JsonSchemaType.Null;
            (schema.Required ??= new HashSet<string>()).Add(property.Name);
        }

        return Task.CompletedTask;
    }

    /// <summary>A property without a setter, that is never null, is always sent.</summary>
    private static bool IsComputed(JsonPropertyInfo property) => property is { Set: null, IsGetNullable: false, AssociatedParameter: null };
}
