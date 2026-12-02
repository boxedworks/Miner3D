using Unity.Entities;

namespace Miner.Engine.Item
{
  public struct EquipEvent : IComponentData
  {
    public ItemId Id;
    public EquipHand Hand;
  }
}
