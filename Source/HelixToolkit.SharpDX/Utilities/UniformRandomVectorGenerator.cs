using SharpDX;

namespace HelixToolkit.SharpDX.Utilities;

public class UniformRandomVectorGenerator : IRandomVector
{
    public Vector3 MinVector { set; get; } = -Vector3.One;

    public Vector3 MaxVector { set; get; } = Vector3.One;

    public Vector3 RandomVector3
    {
        get
        {
            var x = NextComponent(MinVector.X, MaxVector.X);
            var y = NextComponent(MinVector.Y, MaxVector.Y);
            var z = NextComponent(MinVector.Z, MaxVector.Z);
            return new Vector3(x, y, z);
        }
    }

    public uint Seed
    {
        get
        {
            return (uint)Math.Abs(random.Next());
        }
    }

    private float NextComponent(float min, float max)
    {
        if (min == max)
        {
            return min;
        }

        var value = (float)(min + ((double)max - min) * random.NextDouble());
        return Math.Min(Math.Max(value, Math.Min(min, max)), Math.Max(min, max));
    }

    private readonly Random random = new(Environment.TickCount);
}
