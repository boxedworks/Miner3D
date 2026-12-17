using System;

namespace Miner.Engine.Item.Drops
{
  [Serializable]
  public struct DropTableEntry
  {
    public ItemId ItemId;
    public float DropChance; // 0-100
    public int MinAmount;
    public int MaxAmount;
  }
}
