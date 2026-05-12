using FluentValidation;
using FibonacciApi.Models;
using FibonacciApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace FibonacciApi.Endpoints;

/// <summary>
/// Registers the GET /fibonacci endpoint on the application's route builder.
/// </summary>
public static class FibonacciEndpoint
{
    public static void MapFibonacciEndpoints(this WebApplication app)
    {
        app.MapGet("/fibonacci", Handle)
            .WithName("GetFibonacci")
            .WithSummary("Returns the nth Fibonacci number")
            .WithDescription(
                "Accepts a non-negative integer n and returns F(n). " +
                "Uses long arithmetic for n ≤ 93 and BigInteger for n > 93. " +
                "Results are cached in-memory for O(1) repeated lookups.")
            .Produces<string>(StatusCodes.Status200OK)
            .Produces<ValidationProblemDetails>(StatusCodes.Status400BadRequest);
    }

    /// <summary>
    /// Handler for GET /fibonacci?n={n}
    /// Validates the request with FluentValidation, then delegates to FibonacciService.
    /// </summary>
    private static IResult Handle(
        [FromQuery] int n,
        IValidator<FibonacciRequest> validator,
        FibonacciService fibonacciService)
    {
        var request = new FibonacciRequest { N = n };
        var validationResult = validator.Validate(request);

        if (!validationResult.IsValid)
        {
            var errors = validationResult.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(e => e.ErrorMessage).ToArray());

            return Results.ValidationProblem(errors);
        }

        var result = fibonacciService.ComputeFibonacciNumber(n);

        return Results.Ok(result);
    }
}
