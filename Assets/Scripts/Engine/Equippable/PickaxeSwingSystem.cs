using Miner.Engine.Harvestable;
using Miner.Engine.Camera;
using Miner.Engine.Sfx;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

namespace Miner.Engine.Equippable
{
  [UpdateInGroup(typeof(SimulationSystemGroup))]
  [UpdateAfter(typeof(EquippableUseSystem))]
  [UpdateAfter(typeof(CameraSystem))]
  public partial class PickaxeSwingSystem : SystemBase
  {
    protected override void OnCreate()
    {
      RequireForUpdate<FollowCameraComponent>();
      RequireForUpdate<PhysicsWorldSingleton>();
    }

    protected override void OnUpdate()
    {
      var camera = SystemAPI.GetSingleton<FollowCameraComponent>();
      var collisionWorld = SystemAPI.GetSingleton<PhysicsWorldSingleton>().CollisionWorld;
      var collisionFilter = CollisionFilter.Default;
      collisionFilter.CollidesWith &= ~(1u << 2);
      using var commands = new EntityCommandBuffer(Allocator.Temp);

      foreach (var (swingEvent, eventEntity) in SystemAPI
        .Query<RefRO<PickaxeSwingEvent>>()
        .WithEntityAccess())
      {
        if (collisionWorld.SphereCast(
            camera.Position,
            0.01f,
            math.mul(camera.Rotation, new float3(0f, 0f, 1f)),
            1.5f,
            out var hit,
            collisionFilter))
        {
          var hitDistance = math.distance(camera.Position, hit.Position);
          if (EntityManager.HasComponent<HarvestableComponent>(hit.Entity))
          {
            var damageEventEntity = commands.CreateEntity();
            commands.AddComponent(damageEventEntity, new HarvestableDamageEvent
            {
              Harvestable = hit.Entity
            });
          }

          var position = float3.zero;
          if (EntityManager.HasComponent<LocalToWorld>(swingEvent.ValueRO.Hand))
          {
            position = EntityManager
              .GetComponentData<LocalToWorld>(swingEvent.ValueRO.Hand)
              .Position;
          }

          var sfxEventEntity = commands.CreateEntity();
          commands.AddComponent(sfxEventEntity, new SfxEvent
          {
            Id = SfxId.PICKAXE_HIT,
            Position = position
          });
        }

        commands.DestroyEntity(eventEntity);
      }

      commands.Playback(EntityManager);
    }
  }
}
