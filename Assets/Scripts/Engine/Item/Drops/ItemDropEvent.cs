using Unity.Entities;
using Unity.Mathematics;

namespace Miner.Engine.Item.Drops
{
  public struct ItemDropEvent : IComponentData
  {
    public ItemId Id;
    public int Amount;
    public float3 Position;
  }
}
