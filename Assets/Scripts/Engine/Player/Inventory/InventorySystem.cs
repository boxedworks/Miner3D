using Miner.Engine.Item;
using Miner.Engine.Item.Drops;
using Unity.Entities;

namespace Miner.Engine.Player.Inventory
{
  public struct InventoryItem : IBufferElementData
  {
    public ItemId Id;
    public int Amount;
  }

  [UpdateInGroup(typeof(SimulationSystemGroup))]
  [UpdateBefore(typeof(ItemDropSystem))]
  public partial class InventorySystem : SystemBase
  {
    protected override void OnCreate()
    {
      RequireForUpdate<PlayerComponent>();
      RequireForUpdate<InventoryItem>();
    }

    protected override void OnUpdate()
    {
      var inventory = SystemAPI.GetSingletonBuffer<InventoryItem>();

      foreach (var dropEvent in SystemAPI.Query<RefRO<ItemDropEvent>>())
      {
        var item = dropEvent.ValueRO;
        if (item.Id == ItemId.NONE || item.Amount <= 0)
        {
          continue;
        }

        var found = false;
        for (var i = 0; i < inventory.Length; i++)
        {
          if (inventory[i].Id != item.Id)
          {
            continue;
          }

          var inventoryItem = inventory[i];
          inventoryItem.Amount += item.Amount;
          inventory[i] = inventoryItem;
          found = true;
          break;
        }

        if (!found)
        {
          inventory.Add(new InventoryItem
          {
            Id = item.Id,
            Amount = item.Amount
          });
        }

        UnityEngine.Debug.Log($"Added {item.Amount} of {item.Id} to inventory.");
      }
    }
  }
}