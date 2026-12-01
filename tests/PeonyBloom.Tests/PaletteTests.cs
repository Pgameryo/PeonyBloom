using System.Numerics;
using PeonyBloom.Config;
using PeonyBloom.Core;

namespace PeonyBloom.Tests;

public class PaletteTests
{
    [Fact]
    public void OklabRoundTrips()
    {
        var rng = new Rng(1);
        for (int i = 0; i < 1000; i++)
        {
            var c = new Vector3(rng.Next(), rng.Next(), rng.Next());
            Assert.True(Vector3.Distance(c, Palette.OklabToLinear(Palette.LinearToOklab(c))) < 1e-4f, $"{c}");
        }
    }

    [Fact]
    public void RampStopsHitTheirHexValues()
    {
        foreach (var (name, hex) in new PaletteSettings().Ramps)
        {
            var ramp = Palette.Ramp(hex);
            for (int i = 0; i < hex.Length; i++)
                Assert.Equal($"{name} {hex[i]}", $"{name} {Palette.LinearToHex(Palette.OklabToLinear(Palette.Sample(ramp, i / (hex.Length - 1f))))}");
        }
    }
}
