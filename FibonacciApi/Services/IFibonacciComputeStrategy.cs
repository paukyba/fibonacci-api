namespace FibonacciApi.Services;

/// <summary>
/// Strategy abstraction for computing the nth Fibonacci number.
/// Implementations encapsulate a single algorithm variant.
/// The active strategy is selected at startup via DI and can be
/// switched at runtime through <see cref="Microsoft.Extensions.Options.IOptionsMonitor{T}"/>.
/// </summary>
public interface IFibonacciComputeStrategy
{
    /// <summary>Returns the nth Fibonacci number as a string.</summary>
    string Compute(int n);
}
