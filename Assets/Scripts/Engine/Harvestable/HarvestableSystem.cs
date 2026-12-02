using Miner.Engine.Item;
using Miner.Engine.Item.Drops;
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

    protected override void OnCreate()
    {
      RequireForUpdate<HarvestableComponent>();
    }

    protected override void OnUpdate()
    {
      var deltaTime = SystemAPI.Time.DeltaTime;
      using var commands = new EntityCommandBuffer(Allocator.Temp);

      foreach (var (damageEvent, eventEntity) in SystemAPI
        .Query<RefRO<HarvestableDamageEvent>>()
        .WithEntityAccess())
      {
        var harvestableEntity = damageEvent.ValueRO.Harvestable;
        if (EntityManager.Exists(harvestableEntity) &&
          EntityManager.HasComponent<HarvestableComponent>(harvestableEntity) &&
          EntityManager.HasComponent<LocalTransform>(harvestableEntity))
        {
          var transform = EntityManager.GetComponentData<LocalTransform>(harvestableEntity);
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

          for (var i = 0; i < 10; i++)
          {
            var itemDropEvent = commands.CreateEntity();
            commands.AddComponent(itemDropEvent, new ItemDropEvent
            {
              Id = ItemId.STONE,
              Position = transform.Position
            });
          }
        }

        commands.DestroyEntity(eventEntity);
      }

      foreach (var (transform, state, entity) in SystemAPI
        .Query<RefRW<LocalTransform>, RefRW<HarvestableDamageState>>()
        .WithEntityAccess())
      {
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
  }
}
