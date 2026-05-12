using FluentValidation;
using FibonacciApi.Models;

namespace FibonacciApi.Validators;

/// <summary>
/// Validates incoming Fibonacci requests using FluentValidation.
/// Rules:
///   - n must be >= 0 (negative Fibonacci indices are not supported)
///   - No upper bound enforced in code; BigInteger handles arbitrarily large n
/// </summary>
public class FibonacciRequestValidator : AbstractValidator<FibonacciRequest>
{
    public FibonacciRequestValidator()
    {
        RuleFor(x => x.N)
            .GreaterThanOrEqualTo(0)
            .WithMessage("n must be a non-negative integer (n >= 0).");
    }
}
