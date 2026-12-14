using System.Numerics;
using NUnit.Framework;

namespace HelixToolkit.Maths.Tests;

[TestFixture]
public class PlaneIntersectionTests
{
    [TestCase(0, 1)]
    [TestCase(1, 1)]
    [TestCase(1, 3)]
    public void IntersectionLineLiesInBothPlanes(float tilt, float scale)
    {
        var commonPoint = new Vector3(2, -3, 4);
        var normal1 = Vector3.UnitX;
        var normal2 = Vector3.Normalize(new Vector3(tilt, 1, 0)) * scale;
        var plane1 = new Plane(normal1, -Vector3.Dot(normal1, commonPoint));
        var plane2 = new Plane(normal2, -Vector3.Dot(normal2, commonPoint));

        Assert.That(Collision.PlaneIntersectsPlane(ref plane1, ref plane2, out var line), Is.True);
        Assert.That(Plane.DotCoordinate(plane1, line.Position), Is.EqualTo(0).Within(1e-5));
        Assert.That(Plane.DotCoordinate(plane2, line.Position), Is.EqualTo(0).Within(1e-5));
        Assert.That(Vector3.Dot(normal1, line.Direction), Is.EqualTo(0).Within(1e-5));
        Assert.That(Vector3.Dot(normal2, line.Direction), Is.EqualTo(0).Within(1e-5));
        Assert.That(line.Direction.Length(), Is.EqualTo(1).Within(1e-5));
    }

    [TestCase(-2)]
    [TestCase(-5)]
    public void ParallelPlanesHaveNoUniqueIntersectionLine(float offset)
    {
        var plane1 = new Plane(Vector3.UnitX, -2);
        var plane2 = new Plane(Vector3.UnitX, offset);

        Assert.That(Collision.PlaneIntersectsPlane(ref plane1, ref plane2, out _), Is.False);
    }
}
