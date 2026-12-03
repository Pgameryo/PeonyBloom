using PeonyBloom.Config;
using PeonyBloom.Core;
using static PeonyBloom.Core.Easing;

namespace PeonyBloom.Scene;

public struct PetalPose
{
    public float Delay, Dur, CloseDelay;
    public float BudTilt, OpenTilt, BudCurl, OpenCurl, BudCup, OpenCup, BudTwist, OpenTwist, BudScale, BudAttach;

    public readonly void Apply(ref PartParams p, in PartParams shape, float o, float size)
    {
        p.Tilt = Lerp(BudTilt, OpenTilt, o);
        p.Curl = Lerp(BudCurl, OpenCurl, o);
        p.CupDepth = Lerp(BudCup, OpenCup, o);
        p.Twist = Lerp(BudTwist, OpenTwist, o);
        p.Scale = Lerp(BudScale, 1, 1 - (1 - o) * (1 - o)) * size;
        p.RuffleAmp = shape.RuffleAmp * o;
        p.EdgeRuffle = shape.EdgeRuffle * o;
        p.CrinkleAmp = shape.CrinkleAmp * o;
        p.Extra0 = shape.Extra0 * o;
        p.AttachRadius = shape.AttachRadius * Lerp(BudAttach, 1, o) * size;
        p.AttachHeight = shape.AttachHeight * Lerp(BudAttach, 1, o) * size;
    }
}

public sealed class Flower
{
    public required PetalInfo[] Petals;
    public required PetalPose[] Poses;
    public required PartParams[] Shapes;
    public required PartParams[] Extras;
    public required PetalPose[] ExtraPoses;
    public required PartParams[] ExtraShapes;
}

public static class PeonyBuilder
{
    const float GoldenAngle = 137.508f * Deg;

    public static Flower Build(Settings s, ulong seed, int f)
    {
        var fs = s.Flower;
        var fp = fs.Presets[f];
        float R = fp.Radius;
        var petals = new List<PetalInfo>();
        var poses = new List<PetalPose>();
        int last = fs.Rings.Length - 1;
        float innerBud = 0;

        for (int r = 0; r <= last; r++)
        {
            var ring = fs.Rings[r];
            bool oid = r == last;
            if (!oid && r >= fp.Layers) continue;
            var rr = Rng.Substream(seed, f, 10000 + r);
            int n = rr.Int(ring.Count[0], ring.Count[1]);
            if (oid) n = (int)(n * fp.Frill);
            float depth = r / (float)last;
            for (int i = 0; i < n; i++)
            {
                var g = Rng.Substream(seed, f, petals.Count);
                float len = R * g.Range(ring.Length) * g.Range(0.92f, 1.08f);
                float half = R * g.Range(ring.Width) * 0.5f * g.Range(0.92f, 1.08f);
                float az = i * MathF.Tau / n + r * GoldenAngle + g.Range(-6, 6) * Deg;
                float tilt = g.Range(ring.TiltDegrees) * Deg, attachR = 0.04f * R * (fp.Layers - r), attachH = 0.015f * R * r;
                // centre frills
                if (oid)
                {
                    float cos = Lerp(1, MathF.Cos(fs.DomeDegrees * fp.FrillSpread * Deg), (i + 0.5f) / n), theta = MathF.Acos(cos);
                    az = i * GoldenAngle;
                    tilt = theta * 0.85f + g.Range(-12, 12) * Deg;
                    attachR = fs.DomeRadius * R * MathF.Sin(theta);
                    attachH = fs.DomeRadius * R * cos;
                    len *= fp.FrillLength;
                    half *= fp.FrillWidth;
                }

                // closed bud
                float span = fs.BudWrapDegrees * Deg, shell = (n - 1 - i) / (float)n;
                float budR = R * Math.Min(fs.BudRadius, 0.92f * ring.Length[0] / span) * (1 - 0.08f * shell);
                float budScale = oid ? Math.Max(1.5f * innerBud - 0.3f * fs.DomeRadius * R, 0.1f * R) / len : budR * span / len;
                if (!oid) innerBud = budR;

                petals.Add(new PetalInfo
                {
                    RingIndex = r,
                    Mesh = oid ? MeshKind.Centre : r == 0 ? MeshKind.Guard : MeshKind.Middle,
                    Part = new PartParams
                    {
                        Azimuth = az, AttachRadius = attachR, AttachHeight = attachH, Seed = g.Range(0, 60),
                        L = len, W = half, RuffleFreq = g.Range(1.3f, 2.2f),
                        RuffleAmp = ring.Ruffle * R, EdgeRuffle = ring.Ruffle * R * 0.35f, CrinkleAmp = ring.Crinkle * R,
                        FringeAmp = ring.Fringe * (oid && fp.PaleCentre ? 4 : 1), FringeTeeth = g.Range(1.2f, 2.6f), NotchDepth = oid ? 0 : g.Range(0, 0.12f),
                        Extra0 = ring.Roll * g.Range(0.5f, 1.5f), FlutterPhase = g.Range(0, MathF.Tau),
                        Thickness = Lerp(0.25f, 0.45f, depth), Scale = 1, Fade = 1, TextSlot = -1,
                        ColorBias = oid && fp.PaleCentre ? 0.35f : fp.RampBias, ColorSpan = oid && fp.PaleCentre ? 0.5f : fp.RampSpan,
                        ColorJitter = g.Range(-0.06f, 0.06f), RingDepth01 = depth, Extra1 = oid && fp.PaleCentre ? 1 : 0, Emissive = oid && fp.PaleCentre ? 0.03f : 0,
                        Type = (int)(oid ? PartType.Petaloid : PartType.Petal), RingIndex = r, FlowerId = f, PartId = petals.Count,
                    },
                });
                poses.Add(new PetalPose
                {
                    Delay = oid ? Math.Min(r, fp.Layers) * 0.085f + g.Range(0, 0.06f) : (r + shell) * 0.085f, Dur = oid ? g.Range(0.5f, 0.75f) : 0.48f,
                    CloseDelay = (1 - depth) * 0.33f + (oid ? g.Range(0, 0.07f) : 0.06f * (1 - shell)),
                    BudTilt = oid ? tilt * 0.25f : 90 * Deg, OpenTilt = tilt,
                    BudCurl = oid ? -0.3f : -span, OpenCurl = ring.CurlDegrees * Deg * g.Range(0.8f, 1.2f),
                    BudCup = oid ? 0.5f : half * budScale / budR, OpenCup = ring.Cup * g.Range(0.85f, 1.15f),
                    OpenTwist = (oid ? g.Range(-15, 15) : g.Range(16, 20)) * Deg, BudScale = budScale, BudAttach = oid ? 0.3f : 0,
                });
            }
        }

        var extras = new List<PartParams>();
        var extraPoses = new List<PetalPose>();
        // sepals
        for (int i = 0; i < fs.Sepals; i++)
        {
            var g = Rng.Substream(seed, f, 20000 + i);
            float budR = fs.BudRadius * R * 1.02f, len = R * g.Range(0.66f, 0.8f), half = R * g.Range(0.2f, 0.25f);
            extras.Add(new PartParams
            {
                Azimuth = i * MathF.Tau / fs.Sepals + g.Range(-8, 8) * Deg, AttachRadius = 0.03f * R, AttachHeight = -0.02f * R, Seed = g.Range(0, 60),
                L = len, W = half, Scale = 1, Fade = 1, TextSlot = -1, Thickness = 0.8f, ColorJitter = g.Range(-0.1f, 0.1f),
                Type = (int)PartType.Sepal, FlowerId = f, PartId = 3000 + i,
            });
            extraPoses.Add(new PetalPose
            {
                Dur = 0.35f, CloseDelay = 0.4f, BudTilt = 92 * Deg, OpenTilt = g.Range(112, 135) * Deg, BudCurl = -len / budR, OpenCurl = 0.5f,
                BudCup = half / budR, OpenCup = 0.35f, BudScale = 1,
            });
        }
        // stamens
        int stamens = Rng.Substream(seed, f, 30000).Int(fs.Stamens[0], fs.Stamens[1]);
        for (int i = 0; i < stamens; i++)
        {
            var g = Rng.Substream(seed, f, 30001 + i);
            float theta = g.Range(0.15f, 1) * fs.DomeDegrees * Deg;
            extras.Add(new PartParams
            {
                Azimuth = g.Range(0, MathF.Tau), AttachRadius = fs.DomeRadius * R * MathF.Sin(theta), AttachHeight = fs.DomeRadius * R * MathF.Cos(theta),
                L = R * g.Range(fs.StamenLength), W = 0.016f * R, Seed = g.Range(0, 60), Scale = 1, Fade = 1, TextSlot = -1, Thickness = 1,
                Emissive = 0.6f, RingIndex = last, RingDepth01 = 1, Type = (int)PartType.Stamen, FlowerId = f, PartId = 3100 + i,
            });
            extraPoses.Add(new PetalPose
            { Delay = g.Range(0.83f, 0.87f), Dur = 0.15f, BudTilt = theta * 0.5f, OpenTilt = theta, OpenCurl = g.Range(-0.5f, 0.5f), BudCup = 0.5f, OpenCup = 0.5f });
        }

        return new Flower
        {
            Petals = [.. petals], Poses = [.. poses], Shapes = [.. petals.Select(p => p.Part)],
            Extras = [.. extras], ExtraShapes = [.. extras], ExtraPoses = [.. extraPoses],
        };
    }
}
