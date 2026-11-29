
using Unity.Entities;
using Unity.Mathematics;

namespace Miner.Engine.Input
{
  public struct InputState : IComponentData
  {
    public float Horizontal;
    public float Vertical;

    public float2 MouseDelta;

    public bool LeftUseHeld;
    public bool RightUseHeld;

    public bool JumpPressed;
    public bool JumpHeld;
  }

}