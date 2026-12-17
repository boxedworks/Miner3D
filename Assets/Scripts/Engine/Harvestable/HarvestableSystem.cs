using System.Collections.Generic;
using Miner.Engine.Item;
using Miner.Engine.Item.Drops;
using Miner.Engine.Vfx;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Miner.Engine.Harvestable
{
  [UpdateInGroup(typeof(SimulationSystemGroup))]
  [UpdateAfter(typeof(PickaxeSwingSystem))]
  [UpdateBefore(typeof(HarvestableBillboardSystem))]
  public partial class HarvestableDamageSystem : SystemBase
  {
    private const float ShakeDuration = 0.5f;
    private const float ShakeFrequency = 35f;
    private const float ShakeAmount = 0.03f;
    private Unity.Mathematics.Random random;

    private DropTableSystem _dropTableSystem;

    protected override void OnCreate()
    {
      RequireForUpdate<HarvestableComponent>();
      random = new Unity.Mathematics.Random(0x6E624EB7u);

      _dropTableSystem = new DropTableSystem();
    }

    protected override void OnUpdate()
    {
      var deltaTime = SystemAPI.Time.DeltaTime;
      using var commands = new EntityCommandBuffer(Allocator.Temp);
      var destroyedHarvestables = new HashSet<Entity>();

      foreach (var (damageEvent, eventEntity) in SystemAPI
        .Query<RefRO<HarvestableDamageEvent>>()
        .WithEntityAccess())
      {
        var harvestableEntity = damageEvent.ValueRO.Harvestable;
        if (EntityManager.Exists(harvestableEntity) &&
          !destroyedHarvestables.Contains(harvestableEntity) &&
          EntityManager.HasComponent<HarvestableComponent>(harvestableEntity) &&
          EntityManager.HasComponent<LocalTransform>(harvestableEntity))
        {
          var harvestable = EntityManager.GetComponentData<HarvestableComponent>(harvestableEntity);
          var transform = EntityManager.GetComponentData<LocalTransform>(harvestableEntity);

          var dropPerHit = 1;
          var dropOnBreak = 5;
          var dropAmount = dropPerHit;

          // Break
          harvestable.Health -= damageEvent.ValueRO.Damage;
          if (harvestable.Health <= 0f)
          {
            dropAmount += dropOnBreak;

            commands.DestroyEntity(harvestableEntity);
            destroyedHarvestables.Add(harvestableEntity);

            var harvestEvent = commands.CreateEntity();
            commands.AddComponent(harvestEvent, new HarvestSpawnEvent
            {
              Id = HarvestableId.ROCK,
              Position = new float3(
                random.NextFloat(-5f, 5f),
                -4.33f,
                random.NextFloat(-5f, 5f))
            });

            var vfxEvent = commands.CreateEntity();
            commands.AddComponent(vfxEvent, new VfxEvent
            {
              Type = VfxType.ROCK_BREAK,
              Position = transform.Position
            });

            vfxEvent = commands.CreateEntity();
            commands.AddComponent(vfxEvent, new VfxEvent
            {
              Type = VfxType.ROCK_HIT,
              Position = transform.Position
            });
          }

          // Damage
          else
          {
            EntityManager.SetComponentData(harvestableEntity, harvestable);

            var vfxEvent = commands.CreateEntity();
            commands.AddComponent(vfxEvent, new VfxEvent
            {
              Type = VfxType.ROCK_HIT,
              Position = transform.Position
            });

            if (EntityManager.HasComponent<HarvestableDamageState>(harvestableEntity))
            {
              var state = EntityManager.GetComponentData<HarvestableDamageState>(harvestableEntity);
              state.RemainingTime = ShakeDuration;
              state.ElapsedTime = 0f;
              EntityManager.SetComponentData(harvestableEntity, state);
            }
            else
            {
              commands.AddComponent(harvestableEntity, new HarvestableDamageState
              {
                RemainingTime = ShakeDuration,
                BasePosition = transform.Position
              });
            }
          }

          // Drop loot
          DropItems(commands, EntityManager.GetComponentData<LocalTransform>(harvestableEntity), harvestable.Id, dropAmount);
        }

        commands.DestroyEntity(eventEntity);
      }

      foreach (var (transform, state, entity) in SystemAPI
        .Query<RefRW<LocalTransform>, RefRW<HarvestableDamageState>>()
        .WithEntityAccess())
      {
        if (destroyedHarvestables.Contains(entity))
        {
          continue;
        }

        state.ValueRW.RemainingTime -= deltaTime;
        state.ValueRW.ElapsedTime += deltaTime;
        if (state.ValueRO.RemainingTime <= 0f)
        {
          transform.ValueRW.Position = state.ValueRO.BasePosition;
          commands.RemoveComponent<HarvestableDamageState>(entity);
          continue;
        }

        var fade = state.ValueRO.RemainingTime / ShakeDuration;
        var shake = new float3(
          math.sin(state.ValueRO.ElapsedTime * ShakeFrequency),
          0f,
          math.cos(state.ValueRO.ElapsedTime * ShakeFrequency));
        transform.ValueRW.Position =
          state.ValueRO.BasePosition + shake * (ShakeAmount * fade);
      }

      commands.Playback(EntityManager);
    }

    private void DropItems(EntityCommandBuffer commands, LocalTransform transform, HarvestableId harvestableId, int dropAmount)
    {
      if (dropAmount == 0)
        return;

      var drops = _dropTableSystem.GetDrops(harvestableId, dropAmount);
      if (drops.Count == 0)
        return;

      foreach (var dropEntry in drops)
      {
        var itemDropEvent = commands.CreateEntity();
        commands.AddComponent(itemDropEvent, new ItemDropEvent
        {
          Id = dropEntry.Id,
          Amount = dropEntry.Amount,
          Position = transform.Position
        });
      }

    }

  }
}
