using NUnit.Framework;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Xml.Linq;

namespace HelixToolkit.Wpf.Tests.Exporters;

// ReSharper disable InconsistentNaming
[SuppressMessage("StyleCop.CSharp.DocumentationRules", "SA1600:ElementsMustBeDocumented", Justification = "Reviewed. Suppression is OK here.")]
[TestFixture]
public class KerkytheaExporterTests : ExporterTests
{
    [Test]
    public void Export_ModelWithTransform_TransformIsAppliedOnce()
    {
        byte[] buffer;

        using (var memory = new MemoryStream())
        {
            new KerkytheaExporter().Export(CreateTransformedModel(), memory);
            buffer = memory.ToArray();
        }

        using var input = new MemoryStream(buffer);
        var model = XDocument.Load(input).Descendants("Object").Single(e => (string?)e.Attribute("Type") == "Model");
        var frame = model.Elements("Parameter").Single(e => (string?)e.Attribute("Name") == "Frame");

        Assert.That((string?)frame.Attribute("Value"), Is.EqualTo("10 0 0 20 0 10 0 0 0 0 10 0"));
    }
}
