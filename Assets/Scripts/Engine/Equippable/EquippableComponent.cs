
using Unity.Entities;

namespace Miner.Engine.Equippable
{
  public struct EquippableComponent : IComponentData
  {
    public EquippableId Id;
    public EquipSlot Slot;
    public EquippableUseType UseType;
  }

}