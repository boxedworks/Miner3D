using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;

namespace Miner.Engine.Harvestable
{
  public struct HarvestableComponent : IComponentData
  {
    public const float DefaultHealth = 3f;

    public HarvestableId Id;
    public float Health;
  }

  [BurstCompile]
  public partial class HarvestableSpawnSystem : SystemBase
  {
    protected override void OnCreate()
    {
      RequireForUpdate<HarvestablePrefabComponent>();
      RequireForUpdate<HarvestableDefinition>();
    }

    [BurstCompile]
    protected override void OnUpdate()
    {
      var definitions = SystemAPI.GetSingletonBuffer<HarvestableDefinition>(true);
      using var commands = new EntityCommandBuffer(Allocator.Temp);

      foreach (var (spawnEvent, eventEntity) in SystemAPI
        .Query<RefRO<HarvestSpawnEvent>>()
        .WithEntityAccess())
      {
        foreach (var definition in definitions)
        {
          if (definition.Id != spawnEvent.ValueRO.Id)
          {
            continue;
          }

          var entity = commands.Instantiate(definition.Prefab);
          commands.SetComponent(
            entity,
            LocalTransform.FromPosition(spawnEvent.ValueRO.Position));
          commands.AddComponent(entity, new HarvestableComponent
          {
            Id = definition.Id,
            Health = HarvestableComponent.DefaultHealth
          });
          break;
        }

        commands.DestroyEntity(eventEntity);
      }

      commands.Playback(EntityManager);
    }
  }
}
