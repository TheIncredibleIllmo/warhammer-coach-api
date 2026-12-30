using System.Text.Json.Serialization.Metadata;
using Microsoft.AspNetCore.OpenApi;

namespace Api.Common;

public static class SchemaNames
{
    /// <summary>
    /// Every slice nests a Request and a Response. Prefix them with the slice name,
    /// or they overwrite each other in the OpenAPI document.
    /// </summary>
    public static string? For(JsonTypeInfo typeInfo)
    {
        var type = typeInfo.Type;

        return type is { DeclaringType: { } slice, Name: "Request" or "Response" }
            ? slice.Name + type.Name
            : OpenApiOptions.CreateDefaultSchemaReferenceId(typeInfo);
    }
}
