using System.Diagnostics;
using System.Numerics;
using PeonyBloom.Config;
using PeonyBloom.Render;
using PeonyBloom.Scene;

namespace PeonyBloom.Tests;

public class SceneTests
{
    [Fact]
    public void OpennessOnlyRisesWhileOpeningAndOnlyFallsWhileClosing()
    {
        var b = new BloomSettings();
        float close = b.BudSeconds + b.OpeningSeconds + b.FullSeconds;
        foreach (float delay in new[] { 0f, 0.2f, 0.5f })
            foreach (float closeDelay in new[] { 0f, 0.4f })
            {
                float last = 0;
                for (float t = 0; t < b.CycleSeconds; t += 0.01f)
                {
                    float o = Timeline.Openness(b, t, delay, 0.5f, closeDelay);
                    Assert.True(t < close ? o >= last - 1e-6f : o <= last + 1e-6f, $"t={t} {last} -> {o}");
                    last = o;
                }
                Assert.True(last < 1e-3f, "must end as a bud");
            }
    }

    [Fact]
    public void PetalsStayFiniteAndNeverJump()
    {
        var q = new Bouquet(new Settings(), 42);
        var m = new MotionState([.. q.Petals.Select(p => p.Length)], q.LeafCount);
        Vector3[]? last = null;
        for (int i = 0; i < 45 * 120; i++)
        {
            q.Update(i / 120f, m);
            var now = q.Petals.SelectMany(p => p).Select(p => p.Position).ToArray();
            Assert.All(now, p => Assert.True(float.IsFinite(p.X + p.Y + p.Z)));
            if (last != null) Assert.True(now.Zip(last, Vector3.Distance).Max() < 0.5f, $"petal jumped at {i / 120f}");
            last = now;
        }
    }

    [Fact]
    public void BudPetalsNestInsideEachOther()
    {
        var s = new Settings();
        s.Bloom.LoopMode = "together";
        var q = new Bouquet(s, 42);
        q.Update(0, new MotionState([.. q.Petals.Select(p => p.Length)], q.LeafCount));
        foreach (var flower in q.Petals)
        {
            var petals = flower.Where(p => p.Part.Type == (int)PartType.Petal).ToArray();
            var radius = petals.Select(p => p.Part.L * p.Part.Scale / -p.Part.Curl).ToArray();
            for (int i = 0; i < petals.Length; i++)
                for (int j = 0; j < i; j++)
                    Assert.True(petals[i].RingIndex > petals[j].RingIndex ? radius[i] < radius[j] : MathF.Abs(radius[i] - radius[j]) > 0.005f,
                        $"petals {j} and {i} share a shell");
        }
    }

    [Fact]
    public void ShapeVectorsPeakAtOneInEveryDimension()
    {
        var v = GlyphAtlas.ShapeVectors(GlyphAtlas.Rasterize(GlyphAtlas.Resolve("Consolas", 400), 48, 88), 48, 88);
        for (int d = 0; d < 6; d++) Assert.Equal(1f, v.Where((_, i) => i % 6 == d).Max(), 5);
    }

    [Fact]
    public void BadSettingsAreRejected()
    {
        var s = new Settings();
        SettingsWatcher.Check(s);
        s.Palette.Active = "green";
        Assert.Throws<FormatException>(() => SettingsWatcher.Check(s));
    }

    [Theory]
    [InlineData("{ // mine\n \"text\": { \"chance\": 1, \"name\": \"old\" }, \"window\": { \"width\": 800 } }")]
    [InlineData("{ // mine\n \"text\": { \"chance\": 1 }, \"window\": { \"width\": 800 } }")]
    [InlineData("{ // mine\n \"window\": { \"width\": 800 } }")]
    [InlineData("{}")]
    public void SavingTheNameKeepsTheRestOfTheFile(string before)
    {
        string path = Path.GetTempFileName(), after = Settings.WithName(Settings.WithName(before, "x"), "Ana \"B\"");
        File.WriteAllText(path, after);
        var s = Settings.Load(path);
        File.Delete(path);
        Assert.Equal("Ana \"B\"", s.Text.Name);
        Assert.Equal(before.Contains("800") ? 800 : 1920, s.Window.Width);
        Assert.Equal(before.Contains("// mine"), after.Contains("// mine"));
    }

    [Fact]
    public void SameSeedAndTimeGiveTheSameImage()
    {
        byte[] Shot(int n)
        {
            string png = Path.Combine(Path.GetTempPath(), $"peony-{Environment.ProcessId}-{n}.png");
            var info = new ProcessStartInfo(Path.Combine(AppContext.BaseDirectory, "PeonyBloom.exe"), ["--snapshot", "5", "--size", "640x360", "--out", png]);
            using (var p = Process.Start(info)!) { p.WaitForExit(); Assert.Equal(0, p.ExitCode); }
            var bytes = File.ReadAllBytes(png);
            File.Delete(png);
            return bytes;
        }
        Assert.Equal(Shot(1), Shot(2));
    }
}
