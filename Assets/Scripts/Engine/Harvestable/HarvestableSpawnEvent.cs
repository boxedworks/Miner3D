using Unity.Entities;
using Unity.Mathematics;

namespace Miner.Engine.Harvestable
{

  public struct HarvestSpawnEvent : IComponentData
  {
    public HarvestableId Id;
    public float3 Position;
  }
}