using System.Numerics;

namespace EverythingIsCS;

public static class BigIntegerExtensions
{
    public static BigInteger Sqrt(this BigInteger z)
    {
        if (z < 0)
        {
            throw new ArgumentException("Cannot compute the square root of a negative number", nameof(z));
        }
        else if (z == 0)
        {
            return 0;
        }
        else
        {
            BigInteger NewtonRaphson(BigInteger x)
            {
                BigInteger NextX() => (x + z / x) / 2;
                return NextX() >= x ? x : NewtonRaphson(NextX());
            }

            return NewtonRaphson(z);
        }
    }
}
