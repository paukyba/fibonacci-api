using System.Numerics;

namespace FibonacciApi.Services;

/// <summary>
/// Computes F(n) iteratively from zero on every call.
/// O(n) time, O(1) space.
/// Uses long arithmetic for n &lt;= 92 and BigInteger for n &gt; 92.
/// </summary>
public sealed class ScratchComputeStrategy : IFibonacciComputeStrategy
{
    public string Compute(int n) =>
        n <= 92
            ? ComputeLong(n).ToString()
            : ComputeBigInteger(n).ToString();

    private static long ComputeLong(int n)
    {
        if (n == 0) return 0L;
        if (n == 1) return 1L;

        long prev = 0L;
        long curr = 1L;

        for (int i = 2; i <= n; i++)
        {
            long next = prev + curr;
            prev = curr;
            curr = next;
        }

        return curr;
    }

    private static BigInteger ComputeBigInteger(int n)
    {
        BigInteger prev = BigInteger.Zero;
        BigInteger curr = BigInteger.One;

        for (int i = 2; i <= n; i++)
        {
            BigInteger next = prev + curr;
            prev = curr;
            curr = next;
        }

        return curr;
    }
}
