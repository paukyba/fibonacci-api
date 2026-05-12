namespace FibonacciApi.Models;

/// <summary>
/// Represents the input for a Fibonacci calculation request.
/// </summary>
public class FibonacciRequest
{
    /// <summary>
    /// The position in the Fibonacci sequence to compute (0-based).
    /// </summary>
    public int N { get; set; }
}
