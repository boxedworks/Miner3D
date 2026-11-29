using System;
using Unity.Entities;
using UnityEngine;

namespace Miner.Engine.Harvestable
{
  public struct HarvestablePrefabComponent : IComponentData
  {
  }

  public struct HarvestableDefinition : IBufferElementData
  {
    public HarvestableId Id;
    public Entity Prefab;
  }

  public class HarvestablePrefabBaker : Baker<HarvestablePrefabAuthoring>
  {
    public override void Bake(HarvestablePrefabAuthoring authoring)
    {
      var entity = GetEntity(TransformUsageFlags.None);
      AddComponent<HarvestablePrefabComponent>(entity);

      var definitions = AddBuffer<HarvestableDefinition>(entity);
      foreach (Transform harvestable in authoring.HarvestablePrefab.transform)
      {
        if (!Enum.TryParse(harvestable.name, true, out HarvestableId id) ||
          id == HarvestableId.NONE)
        {
          continue;
        }

        definitions.Add(new HarvestableDefinition
        {
          Id = id,
          Prefab = GetEntity(harvestable.gameObject, TransformUsageFlags.Dynamic)
        });
      }
    }
  }
}
