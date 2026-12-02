using Unity.Entities;
using Unity.Mathematics;

namespace Miner.Engine.Item.Drops
{
  public struct ItemDropEvent : IComponentData
  {
    public ItemId Id;
    public float3 Position;
  }
}
