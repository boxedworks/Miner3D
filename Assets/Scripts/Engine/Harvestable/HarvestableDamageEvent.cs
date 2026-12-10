using Unity.Entities;

namespace Miner.Engine.Harvestable
{
  public struct HarvestableDamageEvent : IComponentData
  {
    public Entity Harvestable;
    public float Damage;
  }
}
