using System.Numerics;

namespace PeonyBloom.Core;

public static class Noise
{
    public static Vector3 Curl(Vector3 p)
    {
        var (sx, cx) = MathF.SinCos(p.X); var (sy, cy) = MathF.SinCos(p.Y); var (sz, cz) = MathF.SinCos(p.Z);
        return new Vector3(sz + cy, sx + cz, sy + cx) * 0.5f;
    }
}
