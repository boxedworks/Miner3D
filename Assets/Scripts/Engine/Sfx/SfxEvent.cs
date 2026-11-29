using Unity.Entities;
using Unity.Mathematics;

namespace Miner.Engine.Sfx
{
  public struct SfxEvent : IComponentData
  {
    public SfxId Id;
    public float3 Position;
    public float PitchVariationMin;
    public float PitchVariationMax;
  }
}
