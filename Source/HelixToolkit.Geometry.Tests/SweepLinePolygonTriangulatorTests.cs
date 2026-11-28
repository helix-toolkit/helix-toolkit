using NUnit.Framework;
using System.Numerics;

namespace HelixToolkit.Geometry.Tests;

[TestFixture]
public class SweepLinePolygonTriangulatorTests
{
    [TestCase(false)]
    [TestCase(true)]
    public void TriangulatesTranslatedSquareWithCounterClockwiseTriangles(bool clockwise)
    {
        Vector2[] polygon = [new(5000, 5000), new(5001, 5000), new(5001, 5001), new(5000, 5001)];
        if (clockwise)
        {
            Array.Reverse(polygon);
        }

        var indices = SweepLinePolygonTriangulator.Triangulate(polygon);
        Assert.That(indices, Has.Count.EqualTo(6));
        for (int i = 0; i < indices!.Count; i += 3)
        {
            var a = polygon[indices[i]];
            var ab = polygon[indices[i + 1]] - a;
            var ac = polygon[indices[i + 2]] - a;
            Assert.That(ab.X * ac.Y - ab.Y * ac.X, Is.EqualTo(1));
        }
    }
}
