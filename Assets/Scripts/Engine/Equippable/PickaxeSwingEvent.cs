using Unity.Entities;
using Miner.Engine.Sfx;

namespace Miner.Engine.Equippable
{
  public struct PickaxeSwingEvent : IComponentData
  {
    public Entity Hand;
  }
}
