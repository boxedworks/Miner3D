using Unity.Entities;
using Unity.Mathematics;

namespace Miner.Engine.Harvestable
{
  public struct HarvestableDamageState : IComponentData
  {
    public float RemainingTime;
    public float ElapsedTime;
    public float3 BasePosition;
  }
}
