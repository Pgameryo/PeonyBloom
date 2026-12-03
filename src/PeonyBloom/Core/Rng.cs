namespace PeonyBloom.Core;

public struct Rng
{
    ulong _state;
    readonly ulong _inc;

    public Rng(ulong seed, ulong stream = 0)
    {
        _inc = (stream << 1) | 1;
        _state = 0;
        NextUInt();
        _state += seed;
        NextUInt();
    }

    public static Rng Substream(ulong seed, int a, int b = 0) => new(seed, ((ulong)(uint)a << 32) | (uint)b);

    public uint NextUInt()
    {
        ulong old = _state;
        _state = old * 6364136223846793005UL + _inc;
        uint x = (uint)(((old >> 18) ^ old) >> 27);
        return uint.RotateRight(x, (int)(old >> 59));
    }

    public float Next() => (NextUInt() >> 8) * (1f / (1 << 24));
    public float Range(float a, float b) => a + (b - a) * Next();
    public float Range(float[] r) => Range(r[0], r[1]);
    public int Int(int a, int b) => Math.Min(a, b) + (int)(NextUInt() % (uint)(Math.Abs(b - a) + 1));
}
