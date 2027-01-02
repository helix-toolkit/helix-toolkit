using NUnit.Framework;
using System.IO;
using System.Text;

namespace HelixToolkit.Wpf.Tests.Importers;

/// <summary>
/// Provides unit tests for the <see cref="PlyReader" /> class.
/// </summary>
[TestFixture]
public class PlyReaderTests
{
    /// <summary>
    /// The first byte of a binary body can have the value of a line break and must not be taken as a part of the header.
    /// </summary>
    [TestCase("\n", 0x0A)]
    [TestCase("\n", 0x0D)]
    [TestCase("\r\n", 0x0A)]
    [TestCase("\r\n", 0x0D)]
    [TestCase("\r", 0x0A)]
    [TestCase("\r", 0x0D)]
    [TestCase("\n", 0x20)]
    [TestCase("\r\n", 0x20)]
    public void Load_BinaryBodyStartsWithByte_ReadsVerticesAndFaces(string lineBreak, int firstByte)
    {
        var x = BitConverter.ToSingle(new byte[] { (byte)firstByte, 0x00, 0x80, 0x3F }, 0);
        using var stream = CreateBinaryFile(lineBreak, "comment test", x);

        AssertTriangle(stream, x);
    }

    [Test]
    public void Load_BinaryWithNonAsciiComment_ReadsVerticesAndFaces()
    {
        using var stream = CreateBinaryFile("\n", "comment Größe: mm", 2f);

        AssertTriangle(stream, 2f);
    }

    [Test]
    public void Load_AsciiWithBlankLines_ReadsVerticesAndFaces()
    {
        var text = string.Join("\n", CreateHeader("ascii", "comment test")) + "\n\n2 0 0\n0 1 0\n\n0 0 1\n3 0 1 2\n\n";
        using var stream = new MemoryStream(Encoding.ASCII.GetBytes(text));

        AssertTriangle(stream, 2f);
    }

    private static string[] CreateHeader(string format, string comment)
    {
        return new[]
        {
            "ply",
            $"format {format} 1.0",
            comment,
            "element vertex 3",
            "property float x",
            "property float y",
            "property float z",
            "element face 1",
            "property list uchar int vertex_indices",
            "end_header",
        };
    }

    private static MemoryStream CreateBinaryFile(string lineBreak, string comment, float x)
    {
        var stream = new MemoryStream();
        var writer = new BinaryWriter(stream);
        foreach (var line in CreateHeader("binary_little_endian", comment))
        {
            writer.Write(Encoding.UTF8.GetBytes(line + lineBreak));
        }

        foreach (var value in new[] { x, 0f, 0f, 0f, 1f, 0f, 0f, 0f, 1f })
        {
            writer.Write(value);
        }

        writer.Write((byte)3);
        writer.Write(0);
        writer.Write(1);
        writer.Write(2);
        writer.Flush();
        return stream;
    }

    private static void AssertTriangle(Stream stream, float x)
    {
        var reader = new PlyReader();
        reader.Load(stream);
        var mesh = reader.CreateMesh();

        Assert.That(mesh.Vertices, Has.Count.EqualTo(3));
        Assert.Multiple(() =>
        {
            Assert.That(mesh.Vertices[0].X, Is.EqualTo(x).Within(1e-6));
            Assert.That(mesh.Vertices[1].Y, Is.EqualTo(1));
            Assert.That(mesh.Vertices[2].Z, Is.EqualTo(1));
            Assert.That(mesh.Faces, Has.Count.EqualTo(1));
        });
        Assert.That(mesh.Faces[0], Is.EqualTo(new[] { 0, 1, 2 }));
    }
}
