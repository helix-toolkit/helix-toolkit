using System;
using System.Numerics;
using HelixToolkit.Maths;
using HelixToolkit.SharpDX.Cameras;
using NUnit.Framework;

namespace HelixToolkit.SharpDX.Tests;

[TestFixture]
public class PerspectiveCameraZoomExtentsTests
{
    [TestCase(0, 0, 0, 90, 1)]
    [TestCase(4, -3, 7, 60, 1)]
    [TestCase(4, -3, 7, 60, 0.5f)]
    public void FitsCubeWithoutReversingTheView(float x, float y, float z, float fieldOfView, float aspectRatio)
    {
        var center = new Vector3(x, y, z);
        var bounds = new BoundingBox(center - Vector3.One, center + Vector3.One);
        var camera = new PerspectiveCameraCore
        {
            Position = center + 10 * Vector3.UnitZ,
            LookDirection = -Vector3.UnitZ,
            UpDirection = Vector3.UnitY,
            FieldOfView = fieldOfView
        };

        camera.ZoomExtents(aspectRatio, bounds, out var position, out var look, out var up);

        // The front face is one unit nearer the eye and must fit along both viewport axes.
        var distance = 1 + (float)(1 / (Math.Tan(fieldOfView * Math.PI / 360) * Math.Min(1, aspectRatio)));
        Assert.That(Vector3.Distance(position, center + distance * Vector3.UnitZ), Is.LessThan(1e-4));
        Assert.That(Vector3.Distance(look, -distance * Vector3.UnitZ), Is.LessThan(1e-4));
        Assert.That(up, Is.EqualTo(Vector3.UnitY));
    }
}
