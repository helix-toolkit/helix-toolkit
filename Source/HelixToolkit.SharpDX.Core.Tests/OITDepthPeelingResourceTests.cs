using System.Reflection;
using System.Runtime.InteropServices;
using HelixToolkit.SharpDX.Core.Core;
using HelixToolkit.SharpDX.Core.Render;
using HelixToolkit.SharpDX.Core.Utilities;
using NUnit.Framework;
using SharpDX.Direct3D;
using SharpDX.Direct3D11;
using SharpDX.DXGI;
using Device = SharpDX.Direct3D11.Device;
using Device1 = SharpDX.Direct3D11.Device1;
using MapFlags = SharpDX.Direct3D11.MapFlags;

namespace HelixToolkit.SharpDX.Core.Tests
{
    [TestFixture]
    [Platform("Win")]
    [NonParallelizable]
    public class OITDepthPeelingResourceTests
    {
        [TestCase(1)]
        [TestCase(8)]
        public void InitializeMinMaxRenderTargetReleasesAcquiredSourceResource(int samples)
        {
            var releaseOnFinalizer = global::SharpDX.Configuration.EnableReleaseOnFinalizer;
            try
            {
                global::SharpDX.Configuration.EnableReleaseOnFinalizer = false;
                using var original = CreateWarpDevice();
                using var device = original.QueryInterface<Device1>();
                using var immediate = device.ImmediateContext;
                using var context = immediate.QueryInterface<DeviceContext1>();
                using var deviceContext = new DeviceContextProxy(context, device);
                if (device.CheckMultisampleQualityLevels(Format.B8G8R8A8_UNorm, samples) == 0)
                {
                    Assert.Ignore($"WARP does not support {samples} samples.");
                }
                var description = new Texture2DDescription
                {
                    Width = 16,
                    Height = 16,
                    ArraySize = 1,
                    MipLevels = 1,
                    Format = Format.B8G8R8A8_UNorm,
                    SampleDescription = new SampleDescription(samples, 0),
                    BindFlags = BindFlags.RenderTarget | BindFlags.ShaderResource,
                    Usage = ResourceUsage.Default,
                };
                using var source = new Texture2D(device, description);
                using var sourceView = new RenderTargetView(device, source);
                description.SampleDescription = new SampleDescription(1, 0);
                using var front = CreateTarget(device, description);
                using var back = CreateTarget(device, description);
                var minDescription = description;
                minDescription.Format = Format.R32G32_Float;
                using var minimum = CreateTarget(device, minDescription);
                using var peeling = new OITDepthPeeling();
                SetField(peeling, "frontBlendingTarget", front);
                SetField(peeling, "backBlendingTarget", back);
                var targets = (ShaderResourceViewProxy[])typeof(OITDepthPeeling)
                    .GetField("minMaxZTargets", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(peeling)!;
                targets[0] = minimum;
                peeling.ExternRenderParameter = new RenderParameter
                {
                    RenderTargetView = new[] { sourceView },
                    IsMSAATexture = samples > 1,
                };
                var initialize = typeof(OITDepthPeeling).GetMethod(
                    "InitializeMinMaxRenderTarget", BindingFlags.NonPublic | BindingFlags.Instance)!;
                context.ClearRenderTargetView(sourceView, new global::SharpDX.Mathematics.Interop.RawColor4(1, 0, 0, 1));
                var before = ReferenceCount(source);
                for (var i = 0; i < 256; i++)
                {
                    initialize.Invoke(peeling, new object[] { deviceContext });
                }
                var after = ReferenceCount(source);
                TestContext.WriteLine($"Samples={samples}; calls=256; source references {before} -> {after}; delta={after-before}");
                Assert.That(after, Is.EqualTo(before), "Each Resource getter must have a matching Dispose.");
                Assert.That(back.Resource!.IsDisposed, Is.False, "The destination belongs to its proxy.");

                description.BindFlags = BindFlags.None;
                description.Usage = ResourceUsage.Staging;
                description.CpuAccessFlags = CpuAccessFlags.Read;
                using var staging = new Texture2D(device, description);
                context.CopyResource(back.Resource, staging);
                var mapped = context.MapSubresource(staging, 0, MapMode.Read, MapFlags.None);
                var pixel = new byte[4];
                try { Marshal.Copy(mapped.DataPointer, pixel, 0, 4); }
                finally { context.UnmapSubresource(staging, 0); }
                Assert.That(pixel, Is.EqualTo(new byte[] { 0, 0, 255, 255 }));
            }
            finally
            {
                global::SharpDX.Configuration.EnableReleaseOnFinalizer = releaseOnFinalizer;
            }
        }

        private static Device CreateWarpDevice()
        {
            try { return new Device(DriverType.Warp, DeviceCreationFlags.BgraSupport, FeatureLevel.Level_11_0); }
            catch (global::SharpDX.SharpDXException exception)
            {
                Assert.Ignore($"D3D11 WARP is unavailable: {exception.ResultCode}");
                throw;
            }
        }

        private static ShaderResourceViewProxy CreateTarget(Device device, Texture2DDescription description)
        {
            var target = new ShaderResourceViewProxy(device, description);
            target.CreateRenderTargetView();
            return target;
        }

        private static void SetField(OITDepthPeeling owner, string name, object value) =>
            typeof(OITDepthPeeling).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(owner, value);

        private static int ReferenceCount(global::SharpDX.ComObject value)
        {
            Marshal.AddRef(value.NativePointer);
            return Marshal.Release(value.NativePointer);
        }
    }
}
