
using Unity.Entities;
using Unity.Mathematics;

namespace Miner.Engine.Vfx
{
  public struct VfxEvent : IComponentData
  {
    public VfxType Type;
    public float3 Position;
  }
}