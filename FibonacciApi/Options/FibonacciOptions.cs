namespace FibonacciApi.Options;

/// <summary>
/// Configuration options for the Fibonacci computation strategy.
/// Bound from the "Fibonacci" section in appsettings.json.
/// </summary>
public sealed class FibonacciOptions
{
    public const string SectionName = "Fibonacci";

    /// <summary>
    /// When true, intermediate checkpoint pairs (F(k), F(k-1)) are stored in
    /// the cache at every <see cref="CheckpointStep"/> interval during computation.
    /// A later request for F(n) resumes from the nearest cached checkpoint
    /// instead of iterating from zero, reducing work to at most
    /// <see cref="CheckpointStep"/> iterations regardless of how large n is.
    /// </summary>
    public bool CheckpointCachingEnabled { get; set; } = true;

    /// <summary>
    /// Interval between checkpoints. Must be >= 2.
    /// Example: 50 means checkpoints are written at n = 50, 100, 150, …
    /// Smaller values use more memory but reduce iterations per request.
    /// </summary>
    public int CheckpointStep { get; set; } = 50;
}
