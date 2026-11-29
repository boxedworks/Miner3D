using Unity.Entities;

namespace Miner.Engine.Equippable
{
  public struct EquipEvent : IComponentData
  {
    public EquippableId Id;
    public EquipHand Hand;
  }
}
