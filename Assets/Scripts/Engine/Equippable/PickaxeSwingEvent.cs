using Unity.Entities;

namespace Miner.Engine.Equippable
{
  public struct PickaxeSwingEvent : IComponentData
  {
    public Entity Hand;
  }
}
