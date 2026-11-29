using Unity.Entities;

namespace Miner.Engine.Player
{
  public struct PlayerComponent : IComponentData
  {
    public float JumpHoldTime;
    public float JumpBufferTime;
  }
}