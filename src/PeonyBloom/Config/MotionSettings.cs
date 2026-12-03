namespace PeonyBloom.Config;

public sealed class WindSettings
{
    public float Strength { get; set; } = 1.0f;
    public float BreezeSpeed { get; set; } = 0.6f;
    public float[] GustInterval { get; set; } = [6, 14];
    public float[] GustStrength { get; set; } = [1.5f, 2.5f];
    public float GustSeconds { get; set; } = 2.5f;
    public float[] StemHz { get; set; } = [0.35f, 0.5f];
    public float StemDamping { get; set; } = 0.25f;
    public float StemGain { get; set; } = 0.015f;
    public float HeadNod { get; set; } = 0.02f;
    public float[] LeafHz { get; set; } = [0.9f, 1.4f];
    public float LeafDamping { get; set; } = 0.18f;
    public float LeafGain { get; set; } = 0.12f;
    public float[] PetalHz { get; set; } = [2, 4];
    public float PetalDamping { get; set; } = 0.3f;
    public float[] PetalGain { get; set; } = [0.07f, 0.03f];
    public float Flutter { get; set; } = 0.2f;
    public int Pollen { get; set; } = 60;
}

public sealed class CursorSettings
{
    public string LightColor { get; set; } = "#FFE3EC";
    public float LightRadius { get; set; } = 18;
    public float LightIntensity { get; set; } = 1.2f;
    public float LightSpeedBoost { get; set; } = 0.6f;
    public float LightOffset { get; set; } = 8;
    public float IdleSeconds { get; set; } = 2.5f;
    public float WindInjection { get; set; } = 1.0f;
    public float HeadTurnDegrees { get; set; } = 6;
    public float ClickRadius { get; set; } = 10;
    public int[] PetalsPerClick { get; set; } = [1, 3];
    public float[] FallSeconds { get; set; } = [5, 7];
    public float FallSpeed { get; set; } = 8;
    public float RegrowSeconds { get; set; } = 2.5f;
    public float HoldTimeScale { get; set; } = 4;
    public float OrbitYawDegrees { get; set; } = 60;
    public float[] OrbitPitchDegrees { get; set; } = [-10, 35];
    public float[] Zoom { get; set; } = [0.5f, 1.6f];
    public float OrbitIdleSeconds { get; set; } = 8;
}

public sealed class TextSettings
{
    public bool Enabled { get; set; } = true;
    public string Name { get; set; } = "";
    public string[] Phrases { get; set; } = ["let it bloom", "peony", "soft"];
    [System.Text.Json.Serialization.JsonIgnore] public string[] Shown => Name.Length > 0 ? [Name] : Phrases ?? [];
    public float Chance { get; set; } = 0.035f;
    public float MinShowSeconds { get; set; } = 3.0f;
    public float MaxShowSeconds { get; set; } = 6.0f;
    public float CooldownSeconds { get; set; } = 9.0f;
    public int MaxConcurrent { get; set; } = 2;
    public string[] EligibleRings { get; set; } = ["guard", "outerMiddle"];
    public float RequireOpenness { get; set; } = 0.85f;
}

static class RangeExtensions
{
    public static T Lo<T>(this T[]? r, T fallback) where T : struct => r is { Length: > 0 } ? r[0] : fallback;
    public static T Hi<T>(this T[]? r, T fallback) where T : struct => r is { Length: > 0 } ? r[^1] : fallback;
}
