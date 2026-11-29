using System;
using Unity.Entities;
using UnityEngine;

namespace Miner.Engine.Equippable
{
  public struct EquippablePrefabComponent : IComponentData
  {
  }

  public struct EquippableDefinition : IBufferElementData
  {
    public EquippableId Id;
    public EquipSlot Slot;
    public EquippableUseType UseType;
    public Entity Prefab;
  }

  public class EquippablePrefabBaker : Baker<EquippablePrefabAuthoring>
  {
    public override void Bake(EquippablePrefabAuthoring authoring)
    {
      var entity = GetEntity(TransformUsageFlags.None);
      AddComponent<EquippablePrefabComponent>(entity);

      var definitions = AddBuffer<EquippableDefinition>(entity);
      var catalogRoot = authoring.EquippablePrefab.transform;

      foreach (Transform slotGroup in catalogRoot)
      {
        if (!Enum.TryParse(slotGroup.name, true, out EquipSlot slot) ||
          slot == EquipSlot.NONE)
        {
          continue;
        }

        foreach (Transform equippable in slotGroup)
        {
          if (!Enum.TryParse(equippable.name, true, out EquippableId id) ||
            id == EquippableId.NONE)
          {
            continue;
          }

          definitions.Add(new EquippableDefinition
          {
            Id = id,
            Slot = slot,
            UseType = EquippableUseCatalog.GetUseType(id),
            Prefab = GetEntity(equippable.gameObject, TransformUsageFlags.Dynamic)
          });
        }
      }
    }
  }
}
