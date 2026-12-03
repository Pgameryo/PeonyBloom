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
    public float OrbitYaw, OrbitPitch, Zoom = 1;

    public void FrameVertical() { Target = new(1, 9, 0); Distance = 124; }

    public Vector3 Eye => Target + Distance * Zoom * new Vector3(
        MathF.Sin(Yaw + OrbitYaw) * MathF.Cos(Pitch + OrbitPitch), MathF.Sin(Pitch + OrbitPitch),
        MathF.Cos(Yaw + OrbitYaw) * MathF.Cos(Pitch + OrbitPitch));
    public Matrix4x4 View => Matrix4x4.CreateLookAt(Eye, Target, Vector3.UnitY);
    public Matrix4x4 Proj => Matrix4x4.CreatePerspectiveFieldOfView(FovY, Aspect, Near, Far);

    public (Vector3 Right, Vector3 Up, Vector3 Forward) Basis
    {
        get { var v = View; return (new(v.M11, v.M21, v.M31), new(v.M12, v.M22, v.M32), -new Vector3(v.M13, v.M23, v.M33)); }
    }

    public Vector2 ToScreen(Vector3 p)
    {
        var c = Vector4.Transform(new Vector4(p, 1), View * Proj);
        return new(c.X / c.W * 0.5f + 0.5f, 0.5f - c.Y / c.W * 0.5f);
    }
}
