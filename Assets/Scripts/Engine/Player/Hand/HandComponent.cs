
using Miner.Engine.Item;
using Unity.Entities;

namespace Miner.Engine.Player.Hand
{
  public struct HandComponent : IComponentData
  {
    public float Side;
    public bool IsUsing;
    public float UseElapsed;
    public float UseDuration;
    public float UseCooldownDuration;
    public bool UseEffectTriggered;
    public bool SwingSfxTriggered;
    public ItemUseType UseType;
    public float SwayPhase;
  }
}