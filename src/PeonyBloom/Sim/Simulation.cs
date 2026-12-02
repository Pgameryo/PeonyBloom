using PeonyBloom.Config;
using PeonyBloom.Interaction;
using PeonyBloom.Scene;

namespace PeonyBloom.Sim;

public sealed class Simulation(Settings s, ulong seed, Bouquet bouquet, MotionState motion)
{
    public bool WindEnabled = true, TextEnabled = true;
    public void Step(float dt, in InputState input, Camera cam) { }
    public void Emit(SceneFrame frame, Camera cam) { }
}
