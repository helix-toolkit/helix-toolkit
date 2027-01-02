using NUnit.Framework;
using System.IO;
using System.Text;
using System.Windows.Media.Media3D;

namespace HelixToolkit.Wpf.Tests.Importers;

/// <summary>
/// Tests that the <see cref="PlyReader" /> class does not depend on the language of the user.
/// </summary>
[TestFixture]
public class PlyReaderCultureTests
{
    [Test, SetCulture("en-US")]
    public void Load_AsciiInEnglish_ReadsNumbers() => AssertReadsNumbers();

    [Test, SetCulture("de-DE")]
    public void Load_AsciiInGerman_ReadsNumbers() => AssertReadsNumbers();

    [Test, SetCulture("fr-FR")]
    public void Load_AsciiInFrench_ReadsNumbers() => AssertReadsNumbers();

    private static void AssertReadsNumbers()
    {
        var text = string.Join("\n",
            "ply",
            "format ascii 1.0",
            "element vertex 3",
            "property float x",
            "property double y",
            "property float z",
            "element face 1",
            "property list uchar int vertex_indices",
            "end_header",
            "1.5 -0.25 0",
            "0 1234.5 2.5e-1",
            "-1.5 0 10",
            "3 0 1 2",
            "");
        var reader = new PlyReader();
        using var stream = new MemoryStream(Encoding.ASCII.GetBytes(text));
        reader.Load(stream);
        var mesh = reader.CreateMesh();

        Assert.That(mesh.Vertices, Has.Count.EqualTo(3));
        Assert.That(mesh.Vertices[0], Is.EqualTo(new Point3D(1.5, -0.25, 0)));
        Assert.That(mesh.Vertices[1], Is.EqualTo(new Point3D(0, 1234.5, 0.25)));
        Assert.That(mesh.Vertices[2], Is.EqualTo(new Point3D(-1.5, 0, 10)));
        Assert.That(mesh.Faces, Has.Count.EqualTo(1));
        Assert.That(mesh.Faces[0], Is.EqualTo(new[] { 0, 1, 2 }));
    }
}
