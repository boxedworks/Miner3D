
using Unity.Entities;

namespace Miner.Engine.Item
{
  public struct ItemComponent : IComponentData
  {
    public ItemId Id;
    public EquipSlot Slot;
    public ItemUseType UseType;
  }

}