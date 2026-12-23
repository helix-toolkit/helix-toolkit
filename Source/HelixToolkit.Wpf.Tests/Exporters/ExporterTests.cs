using System.IO;
using System.Windows.Controls;
using System.Windows.Media.Media3D;
using System.Xml.Schema;
using System.Xml;

namespace HelixToolkit.Wpf.Tests.Exporters;

/// <summary>
/// Provides a base class for Exporter test classes.
/// </summary>
public class ExporterTests
{
    /// <summary>
    /// Exports a simple model in a STA.
    /// </summary>
    /// <param name="e">The exporter.</param>
    /// <param name="stream">The stream.</param>
    protected void ExportSimpleModel(IExporter e, Stream stream)
    {
        Exception? exception = null;
        CrossThreadTestRunner.RunInSTA(
            () =>
            {
                var vp = new Viewport3D { Camera = CameraHelper.CreateDefaultCamera(), Width = 1280, Height = 720 };
                vp.Children.Add(new DefaultLights());
                var box = new BoxVisual3D();
                box.UpdateModel();
                vp.Children.Add(box);
                try
                {
                    e.Export(vp, stream);
                }
                catch (Exception ex)
                {
                    exception = ex;
                }
            });

        if (exception != null)
        {
            throw exception;
        }
    }

    /// <summary>
    /// Exports the model in a STA.
    /// </summary>
    /// <param name="e">The exporter.</param>
    /// <param name="stream">The output stream.</param>
    /// <param name="visual">The visual to export.</param>
    protected void ExportModel(IExporter e, Stream stream, Func<Visual3D> visual)
    {
        Exception? exception = null;
        CrossThreadTestRunner.RunInSTA(
            () =>
            {
                var vp = new Viewport3D { Camera = CameraHelper.CreateDefaultCamera(), Width = 1280, Height = 720 };
                vp.Children.Add(new DefaultLights());
                vp.Children.Add(visual());
                try
                {
                    e.Export(vp, stream);
                }
                catch (Exception ex)
                {
                    exception = ex;
                }
            });

        if (exception != null)
        {
            throw exception;
        }
    }

    /// <summary>
    /// Creates a triangle with corners at 0 and 1, moved by 2 along the x axis, in a group scaled by 10.
    /// </summary>
    /// <returns>The group. Its bounds are 20 to 30 along the x axis and 0 to 10 along the y axis.</returns>
    protected static Model3DGroup CreateTransformedModel()
    {
        var model = new GeometryModel3D
        {
            Geometry = new MeshGeometry3D
            {
                Positions = { new Point3D(0, 0, 0), new Point3D(1, 0, 0), new Point3D(0, 1, 0) },
                TriangleIndices = { 0, 1, 2 }
            },
            Material = Materials.Green,
            Transform = new TranslateTransform3D(2, 0, 0)
        };

        return new Model3DGroup
        {
            Children = { model },
            Transform = new ScaleTransform3D(10, 10, 10)
        };
    }

    /// <summary>
    /// Validates the specified XML file against a XSL schema.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <param name="sc">The schema.</param>
    /// <returns>Number of errors and warnings, or null if the number of errors and warnings is zero.</returns>
    protected string? Validate(string path, XmlSchemaSet sc)
    {
        // http://msdn.microsoft.com/en-us/library/as3tta56.aspx
        var settings = new XmlReaderSettings
        {
            ConformanceLevel = ConformanceLevel.Document,
            DtdProcessing = DtdProcessing.Parse,
            ValidationType = ValidationType.Schema,
            Schemas = sc,
            ValidationFlags = XmlSchemaValidationFlags.ProcessSchemaLocation | XmlSchemaValidationFlags.ProcessInlineSchema,
        };

        settings.Schemas.XmlResolver = new XmlUrlResolver();

        int warnings = 0;
        int errors = 0;

        settings.ValidationEventHandler += (sender, e) =>
        {
            Console.WriteLine(e.Message);
            if (e.Severity == XmlSeverityType.Warning)
            {
                warnings++;
            }
            else
            {
                errors++;
            }
        };

        using (var input = File.OpenRead(path))
        {
            using (var xvr = XmlReader.Create(input, settings))
            {
                while (xvr.Read())
                {
                    // do nothing
                }

                if (errors + warnings == 0)
                {
                    return null;
                }

                return string.Format("Errors: {0}, Warnings: {1}", errors, warnings);
                /*
                catch (XmlSchemaException e)
                {
                    Console.Error.WriteLine("Failed to read XML: {0}", e.Message);

                }
                catch (XmlException e)
                {
                    Console.Error.WriteLine("XML Error: {0}", e.Message);

                }
                catch (IOException e)
                {
                    Console.Error.WriteLine("IO error: {0}", e.Message);
                }*/
            }
        }
    }
}
