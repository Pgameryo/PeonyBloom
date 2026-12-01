using System.Globalization;
using System.Numerics;

namespace PeonyBloom.Core;

public static class Palette
{
    public static Vector3 HexToLinear(string hex)
    {
        int v = int.Parse(hex.AsSpan().TrimStart('#'), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return new(ToLinear((v >> 16 & 255) / 255f), ToLinear((v >> 8 & 255) / 255f), ToLinear((v & 255) / 255f));
    }

    public static string LinearToHex(Vector3 c)
    {
        static int B(float x) => (int)MathF.Round(Math.Clamp(ToSrgb(x), 0f, 1f) * 255);
        return $"#{B(c.X):X2}{B(c.Y):X2}{B(c.Z):X2}";
    }

    static float ToLinear(float c) => c <= 0.04045f ? c / 12.92f : MathF.Pow((c + 0.055f) / 1.055f, 2.4f);
    static float ToSrgb(float c) => c <= 0.0031308f ? c * 12.92f : 1.055f * MathF.Pow(c, 1 / 2.4f) - 0.055f;

    public static Vector3 LinearToOklab(Vector3 c)
    {
        float l = MathF.Cbrt(0.4122214708f * c.X + 0.5363325363f * c.Y + 0.0514459929f * c.Z);
        float m = MathF.Cbrt(0.2119034982f * c.X + 0.6806995451f * c.Y + 0.1073969566f * c.Z);
        float s = MathF.Cbrt(0.0883024619f * c.X + 0.2817188376f * c.Y + 0.6299787005f * c.Z);
        return new(0.2104542553f * l + 0.7936177850f * m - 0.0040720468f * s,
                   1.9779984951f * l - 2.4285922050f * m + 0.4505937099f * s,
                   0.0259040371f * l + 0.7827717662f * m - 0.8086757660f * s);
    }

    public static Vector3 OklabToLinear(Vector3 c)
    {
        float l = c.X + 0.3963377774f * c.Y + 0.2158037573f * c.Z;
        float m = c.X - 0.1055613458f * c.Y - 0.0638541728f * c.Z;
        float s = c.X - 0.0894841775f * c.Y - 1.2914855480f * c.Z;
        l = l * l * l; m = m * m * m; s = s * s * s;
        return new(4.0767416621f * l - 3.3077115913f * m + 0.2309699292f * s,
                   -1.2684380046f * l + 2.6097574011f * m - 0.3413193965f * s,
                   -0.0041960863f * l - 0.7034186147f * m + 1.7076147010f * s);
    }

    public static Vector3[] Ramp(string[] hex) => Array.ConvertAll(hex, h => LinearToOklab(HexToLinear(h)));

    public static Vector3 Sample(Vector3[] ramp, float t)
    {
        float x = Math.Clamp(t, 0f, 1f) * (ramp.Length - 1);
        int i = Math.Min((int)x, ramp.Length - 2);
        return Vector3.Lerp(ramp[i], ramp[i + 1], x - i);
    }
}
