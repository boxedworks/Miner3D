using System;
using Unity.Entities;
using UnityEngine;

namespace Miner.Engine.Item
{
  public struct ItemPrefabComponent : IComponentData
  {
  }

  public struct ItemDefinition : IBufferElementData
  {
    public ItemId Id;
    public EquipSlot Slot;
    public ItemUseType UseType;
    public Entity Prefab;
  }

  public class ItemPrefabBaker : Baker<ItemPrefabAuthoring>
  {
    public override void Bake(ItemPrefabAuthoring authoring)
    {
      var entity = GetEntity(TransformUsageFlags.None);
      AddComponent<ItemPrefabComponent>(entity);

      var definitions = AddBuffer<ItemDefinition>(entity);
      var catalogRoot = authoring.ItemPrefab.transform;

      foreach (Transform slotGroup in catalogRoot)
      {
        if (!Enum.TryParse(slotGroup.name, true, out EquipSlot slot) ||
          slot == EquipSlot.NONE)
        {
          continue;
        }

        foreach (Transform Item in slotGroup)
        {
          if (!Enum.TryParse(Item.name, true, out ItemId id) ||
            id == ItemId.NONE)
          {
            continue;
          }

          definitions.Add(new ItemDefinition
          {
            Id = id,
            Slot = slot,
            UseType = ItemUseCatalog.GetUseType(id),
            Prefab = GetEntity(Item.gameObject, TransformUsageFlags.Dynamic)
          });
        }
      }
    }
  }
}
