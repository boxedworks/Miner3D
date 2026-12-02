using Unity.Entities;
using Miner.Engine.Sfx;

namespace Miner.Engine.Item
{
  public struct PickaxeSwingEvent : IComponentData
  {
    public Entity Hand;
  }
}
