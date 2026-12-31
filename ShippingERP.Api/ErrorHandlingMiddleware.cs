using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using ShippingERP.Application;
using ShippingERP.Domain;

namespace ShippingERP.Api;

public sealed class ErrorHandlingMiddleware(RequestDelegate next, ILogger<ErrorHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception exception)
        {
            var (status, title, errors) = exception switch
            {
                Application.ValidationException validation => (
                    StatusCodes.Status400BadRequest,
                    "Validation failed",
                    validation.Errors),
                DuplicateShipmentNumberException duplicate => (
                    StatusCodes.Status409Conflict,
                    "Duplicate shipment number",
                    (IReadOnlyDictionary<string, string[]>)new Dictionary<string, string[]>
                    {
                        ["shipmentNumber"] = [duplicate.Message]
                    }),
                ShipmentNotFoundException => (
                    StatusCodes.Status404NotFound,
                    "Shipment not found",
                    (IReadOnlyDictionary<string, string[]>)new Dictionary<string, string[]>()),
                InvalidShipmentTransitionException invalid => (
                    StatusCodes.Status400BadRequest,
                    "Invalid shipment status transition",
                    (IReadOnlyDictionary<string, string[]>)new Dictionary<string, string[]>
                    {
                        ["status"] = [invalid.Message]
                    }),
                ShipmentConflictException conflict => (
                    StatusCodes.Status409Conflict,
                    "Shipment conflict",
                    (IReadOnlyDictionary<string, string[]>)new Dictionary<string, string[]>
                    {
                        ["shipment"] = [conflict.Message]
                    }),
                _ => (
                    StatusCodes.Status500InternalServerError,
                    "An unexpected error occurred",
                    (IReadOnlyDictionary<string, string[]>)new Dictionary<string, string[]>())
            };

            if (status == StatusCodes.Status500InternalServerError)
                logger.LogError(exception, "Unhandled API exception");

            context.Response.StatusCode = status;
            context.Response.ContentType = "application/problem+json";

            var problem = new ValidationProblemDetails(errors.ToDictionary(x => x.Key, x => x.Value))
            {
                Status = status,
                Title = title,
                Instance = context.Request.Path
            };
            await context.Response.WriteAsJsonAsync(problem);
        }
    }
}
