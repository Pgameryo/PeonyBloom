namespace PeonyBloom.Config;

public sealed class WindSettings
{
    public float Strength { get; set; } = 1.0f;
    public float BreezeSpeed { get; set; } = 0.6f;
    public float[] GustInterval { get; set; } = [6, 14];
    public float[] GustStrength { get; set; } = [1.5f, 2.5f];
}

public sealed class CursorSettings
{
    public string LightColor { get; set; } = "#FFE3EC";
    public float LightRadius { get; set; } = 18;
    public float LightIntensity { get; set; } = 1.2f;
    public float WindInjection { get; set; } = 1.0f;
    public float ClickRadius { get; set; } = 10;
    public int[] PetalsPerClick { get; set; } = [1, 3];
}

public sealed class TextSettings
{
    public bool Enabled { get; set; } = true;
    public string[] Phrases { get; set; } = ["let it bloom", "peony", "soft"];
    public float Chance { get; set; } = 0.035f;
    public float MinShowSeconds { get; set; } = 3.0f;
    public float MaxShowSeconds { get; set; } = 6.0f;
    public float CooldownSeconds { get; set; } = 9.0f;
    public int MaxConcurrent { get; set; } = 2;
    public string[] EligibleRings { get; set; } = ["guard", "outerMiddle", "middle"];
    public float RequireOpenness { get; set; } = 0.85f;
}
