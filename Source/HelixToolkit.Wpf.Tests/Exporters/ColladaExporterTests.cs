using NUnit.Framework;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Windows.Media.Media3D;
using System.Xml.Linq;
using System.Xml.Schema;

namespace HelixToolkit.Wpf.Tests.Exporters;

// ReSharper disable InconsistentNaming
[SuppressMessage("StyleCop.CSharp.DocumentationRules", "SA1600:ElementsMustBeDocumented", Justification = "Reviewed. Suppression is OK here.")]
[TestFixture]
public class ColladaExporterTests : ExporterTests
{
    [SetUp]
    public void SetUp()
    {
        string dir = Path.GetDirectoryName(typeof(ColladaExporterTests).Assembly.Location) ?? "";
        dir = Path.Combine(dir!, string.Concat(Enumerable.Repeat("..\\", 5)));

        if (Path.GetFullPath(dir).EndsWith("Source\\", StringComparison.OrdinalIgnoreCase))
        {
            dir = Path.Combine(dir, "..\\");
        }

        Directory.SetCurrentDirectory(dir);
    }

    [Test]
    public void Export_SimpleModel_ValidOutput()
    {
        string temp = Path.GetTempFileName();
        string path = temp + "_temp.dae";

        try
        {
            var e = new ColladaExporter();
            using (var stream = File.Create(path))
            {
                this.ExportSimpleModel(e, stream);
            }

            var result = this.Validate(path);
            Assert.That(result, Is.Null);
        }
        finally
        {
            if (File.Exists(path))
                File.Delete(path);

            if (File.Exists(temp))
                File.Delete(temp);
        }
    }

    [Test]
    public void Export_ModelWithTransform_TransformIsAppliedOnce()
    {
        var matrix = this.ExportToXml(CreateTransformedModel).Single(e => e.Name.LocalName == "matrix");

        Assert.That(matrix.Value, Is.EqualTo("10 0 0 20 0 10 0 0 0 0 10 0 0 0 0 1"));
    }

    [Test]
    public void Export_RotatedModel_MatrixIsWrittenForColumnVectors()
    {
        // Turns the x axis to the y axis and moves the result by 2, 3, 4.
        var matrix = this.ExportToXml(() => new GeometryModel3D
        {
            Geometry = CreateTriangle(),
            Material = Materials.Green,
            Transform = new MatrixTransform3D(new Matrix3D(0, 1, 0, 0, -1, 0, 0, 0, 0, 0, 1, 0, 2, 3, 4, 1))
        }).Single(e => e.Name.LocalName == "matrix");

        Assert.That(matrix.Value, Is.EqualTo("0 -1 0 2 1 0 0 3 0 0 1 4 0 0 0 1"));
    }

    [Test]
    public void Export_ModelsWithFrontAndBackMaterial_MeshesAndMaterialsCanBeFound()
    {
        var elements = this.ExportToXml(() => new Model3DGroup
        {
            Children =
            {
                new GeometryModel3D(CreateTriangle(), Materials.Red) { BackMaterial = Materials.Blue },
                new GeometryModel3D(CreateTriangle(), Materials.Red) { BackMaterial = Materials.Blue }
            }
        });

        XElement find(string name, XAttribute? url) =>
            elements.Single(e => e.Name.LocalName == name && "#" + e.Attribute("id")?.Value == url?.Value);

        Assert.That(elements.Attributes("id").Select(a => a.Value), Is.Unique);

        var instances = elements.Where(e => e.Name.LocalName == "instance_geometry").ToList();
        Assert.That(instances, Has.Count.EqualTo(2));

        foreach (var instance in instances)
        {
            var triangles = find("geometry", instance.Attribute("url")).Descendants().Single(e => e.Name.LocalName == "triangles");
            Assert.That(triangles.Attribute("count")?.Value, Is.EqualTo("1"));

            var binding = instance.Descendants().Single(e => e.Name.LocalName == "instance_material");
            Assert.That(binding.Attribute("symbol")?.Value, Is.EqualTo(triangles.Attribute("material")?.Value));

            var material = find("material", binding.Attribute("target"));
            var effect = find("effect", material.Elements().Single().Attribute("url"));
            var diffuse = effect.Descendants().Single(e => e.Name.LocalName == "diffuse");
            Assert.That(diffuse.Value, Is.EqualTo("1 0 0 1"));
        }
    }

    private static MeshGeometry3D CreateTriangle()
    {
        return new MeshGeometry3D
        {
            Positions = { new Point3D(0, 0, 0), new Point3D(1, 0, 0), new Point3D(0, 1, 0) },
            TriangleIndices = { 0, 1, 2 }
        };
    }

    private List<XElement> ExportToXml(Func<Model3D> model)
    {
        byte[] buffer;

        using (var memory = new MemoryStream())
        {
            this.ExportModel(new ColladaExporter(), memory, () => new ModelVisual3D { Content = model() });
            buffer = memory.ToArray();
        }

        using var input = new MemoryStream(buffer);
        return XDocument.Load(input).Descendants().ToList();
    }

    private string? Validate(string path)
    {
        var sc = new XmlSchemaSet();
        string dir = @"Schemas\Collada\";
        sc.Add("http://www.collada.org/2008/03/COLLADASchema", dir + "collada_schema_1_5.xsd");
        return this.Validate(path, sc);
    }
}
