using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Mahyar.Api.Endpoints;
using Mahyar.Domain.PersonalStudy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Mahyar.Api;

/// <summary>The OpenAPI document of API v1 (ADR-003 point 7): bearer authentication and the problem response.</summary>
public static class OpenApi
{
    private const string Scheme = "Bearer";

    public static void Configure(SwaggerGenOptions options)
    {
        options.SwaggerDoc("v1", new OpenApiInfo { Title = "Mahyar API", Version = "v1" });
        options.SupportNonNullableReferenceTypes();
        options.AddSecurityDefinition(Scheme, new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Paste the accessToken returned by POST /api/v1/identity/login.",
        });
        options.OperationFilter<ConventionsFilter>();
        options.SchemaFilter<ContractSchemaFilter>();
    }

    private sealed class ConventionsFilter : IOperationFilter
    {
        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            operation.Responses.TryAdd("default", new OpenApiResponse
            {
                Description = "Error (RFC 9457) with a stable \"code\" and a \"traceId\".",
                Content = new Dictionary<string, OpenApiMediaType>
                {
                    ["application/problem+json"] = new()
                    {
                        Schema = context.SchemaGenerator.GenerateSchema(typeof(ProblemDetails), context.SchemaRepository),
                    },
                },
            });

            var metadata = context.ApiDescription.ActionDescriptor.EndpointMetadata;
            if (metadata.OfType<IEndpointNameMetadata>().Any(name => name.EndpointName == "DownloadDataExport"))
            {
                operation.Responses["200"] = new OpenApiResponse
                {
                    Description = "The export package.",
                    Content = new Dictionary<string, OpenApiMediaType>
                    {
                        ["application/zip"] = new() { Schema = new OpenApiSchema { Type = "string", Format = "binary" } },
                    },
                };
            }

            if (metadata.OfType<IAllowAnonymous>().Any())
            {
                return;
            }

            operation.Security = new List<OpenApiSecurityRequirement>
            {
                new()
                {
                    [new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = Scheme },
                    }] = Array.Empty<string>(),
                },
            };
        }
    }

    /// <summary>
    /// States what the types already say: members that cannot be null are required. Adds the problem members of
    /// ADR-003 and the values of the colour in requests.
    /// </summary>
    private sealed class ContractSchemaFilter : ISchemaFilter
    {
        public void Apply(OpenApiSchema schema, SchemaFilterContext context)
        {
            if (schema.Properties is null || schema.Properties.Count == 0)
            {
                return;
            }

            if (context.Type == typeof(ProblemDetails))
            {
                schema.Properties["code"] = new OpenApiSchema { Type = "string" };
                schema.Properties["traceId"] = new OpenApiSchema { Type = "string" };
                return;
            }

            var nullability = new NullabilityInfoContext();
            foreach (var member in context.Type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                var name = char.ToLowerInvariant(member.Name[0]) + member.Name[1..];
                if (!schema.Properties.TryGetValue(name, out var property))
                {
                    continue;
                }

                var optional = member.GetCustomAttribute<RequiredAttribute>() is null
                    && nullability.Create(member).ReadState == NullabilityState.Nullable;
                if (!optional)
                {
                    schema.Required.Add(name);
                    property.Nullable = false;
                }
            }

            if ((context.Type == typeof(HighlightVerseRequest) || context.Type == typeof(ChangeHighlightColorRequest))
                && schema.Properties.TryGetValue("color", out var color))
            {
                color.Enum = Enum.GetNames<HighlightColor>().Select(value => (IOpenApiAny)new OpenApiString(value)).ToList();
            }
        }
    }
}
