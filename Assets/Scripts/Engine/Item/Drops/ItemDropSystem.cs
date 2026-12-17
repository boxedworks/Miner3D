using System;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Miner.Engine.Item.Drops
{
  public struct ItemDropComponent : IComponentData
  {
    public float3 Velocity;
    public float Gravity;
    public float RotationZ;
    public float InitialScale;
    public float Lifetime;
    public float RemainingTime;
  }

  [UpdateInGroup(typeof(SimulationSystemGroup))]
  [UpdateBefore(typeof(TransformSystemGroup))]
  public partial class ItemDropSystem : SystemBase
  {
    private const float Lifetime = 1.25f;
    private const float Gravity = -8f;
    private const float InitialVerticalVelocity = 3.5f;
    private const float InitialHorizontalSpeed = 0.4f;
    private Unity.Mathematics.Random random;

    protected override void OnCreate()
    {
      RequireForUpdate<ItemPrefabComponent>();
      RequireForUpdate<ItemDefinition>();

      random = new(unchecked((uint)DateTime.UtcNow.Ticks));
    }

    protected override void OnUpdate()
    {
      var deltaTime = SystemAPI.Time.DeltaTime;
      var definitions = SystemAPI.GetSingletonBuffer<ItemDefinition>(true);
      using var commands = new EntityCommandBuffer(Allocator.Temp);

      foreach (var (dropEvent, eventEntity) in SystemAPI
        .Query<RefRO<ItemDropEvent>>()
        .WithEntityAccess())
      {
        foreach (var definition in definitions)
        {
          if (definition.Id != dropEvent.ValueRO.Id)
          {
            continue;
          }

          var prefabTransform =
            EntityManager.GetComponentData<LocalTransform>(definition.Prefab);
          for (var i = 0; i < dropEvent.ValueRO.Amount; i++)
          {
            var entity = commands.Instantiate(definition.Prefab);
            commands.SetComponent(
              entity,
              LocalTransform.FromPositionRotationScale(
                dropEvent.ValueRO.Position,
                prefabTransform.Rotation,
                prefabTransform.Scale));
            var lifetime = GetRandomizedValue(Lifetime);
            var gravity = GetRandomizedValue(math.abs(Gravity));
            var verticalVelocity = GetRandomizedValue(InitialVerticalVelocity);
            commands.AddComponent(entity, new ItemDropComponent
            {
              Velocity = GetInitialVelocity(GetRandomizedValue(InitialHorizontalSpeed)) +
                new float3(0f, verticalVelocity, 0f),
              Gravity = -gravity,
              RotationZ = random.NextFloat(0f, math.PI * 2f),
              InitialScale = prefabTransform.Scale,
              Lifetime = lifetime,
              RemainingTime = lifetime
            });
          }
          break;
        }

        commands.DestroyEntity(eventEntity);
      }

      foreach (var (transform, drop, entity) in SystemAPI
        .Query<RefRW<LocalTransform>, RefRW<ItemDropComponent>>()
        .WithEntityAccess())
      {
        drop.ValueRW.RemainingTime -= deltaTime;
        if (drop.ValueRO.RemainingTime <= 0f)
        {
          commands.DestroyEntity(entity);
          continue;
        }

        drop.ValueRW.Velocity.y += drop.ValueRO.Gravity * deltaTime;
        transform.ValueRW.Position += drop.ValueRO.Velocity * deltaTime;
        transform.ValueRW.Scale = drop.ValueRO.InitialScale *
          math.saturate(drop.ValueRO.RemainingTime / drop.ValueRO.Lifetime);
      }

      commands.Playback(EntityManager);
    }

    private float GetRandomizedValue(float value)
    {
      return value * random.NextFloat(0.9f, 1.1f);
    }

    private float3 GetInitialVelocity(float speed)
    {
      var angle = random.NextFloat(0f, math.PI * 2f);
      return new float3(
        math.cos(angle) * speed,
        0f,
        math.sin(angle) * speed);
    }
  }
}
