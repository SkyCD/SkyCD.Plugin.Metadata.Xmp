using System.Reflection;
using SkyCD.SDK.Capabilities.Media;
using Xunit;

namespace SkyCD.Plugin.Metadata.Xmp.Tests;

public sealed class PluginAssemblyTests
{
    [Fact]
    public void AssemblyExposesPluginCapabilities()
    {
        var assembly = Assembly.Load("SkyCD.Plugin.Metadata.Xmp");

        Assert.Contains(assembly.GetExportedTypes(), type => typeof(IMetadataGatherer).IsAssignableFrom(type));
    }
}
