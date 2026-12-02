using System.Numerics;

namespace PeonyBloom.Interaction;

public struct InputState
{
    public Vector2 Mouse, Viewport;
    public bool HasMouse, LeftDown, RightDown;
    public bool LeftClicked;
    public float Wheel;
}

public sealed class Camera
{
    public Vector3 Target = new(0, 19.5f, 0);
    public float Yaw, Pitch = 12 * Core.Easing.Deg, Distance = 68, FovY = 40 * Core.Easing.Deg;
    public float Near = 5, Far = 400;
    public float Aspect = 16f / 9f;

    public void FrameVertical() { Target = new(1, 9, 0); Distance = 124; }

    public Vector3 Eye => Target + Distance * new Vector3(
        MathF.Sin(Yaw) * MathF.Cos(Pitch), MathF.Sin(Pitch), MathF.Cos(Yaw) * MathF.Cos(Pitch));
    public Matrix4x4 View => Matrix4x4.CreateLookAt(Eye, Target, Vector3.UnitY);
    public Matrix4x4 Proj => Matrix4x4.CreatePerspectiveFieldOfView(FovY, Aspect, Near, Far);

    public Vector2 ToScreen(Vector3 p)
    {
        var c = Vector4.Transform(new Vector4(p, 1), View * Proj);
        return new(c.X / c.W * 0.5f + 0.5f, 0.5f - c.Y / c.W * 0.5f);
    }
}
