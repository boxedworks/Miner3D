using System;
using System.Collections.Generic;
using UnityEngine;

namespace Miner.Engine.Item.Drops
{
  [Serializable]
  public struct DropTable
  {
    public float RollChance;

    public List<DropTableEntry> Entries;
  }
}
