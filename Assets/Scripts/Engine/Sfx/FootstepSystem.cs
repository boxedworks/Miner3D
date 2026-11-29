using Miner.Engine.Input;
using Miner.Engine.Player;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;

namespace Miner.Engine.Sfx
{
  public struct FootstepState : IComponentData
  {
    public float Phase;
    public bool WasGrounded;
    public bool Initialized;
  }

  [UpdateInGroup(typeof(SimulationSystemGroup))]
  [UpdateAfter(typeof(InputSystem))]
  public partial class FootstepSystem : SystemBase
  {
    private const float HandSwayFrequency = 8f;
    private const float StepPhase = math.PI;
    private const float MovementThreshold = 0.01f;

    protected override void OnCreate()
    {
      EntityManager.CreateEntity(typeof(FootstepState));
      RequireForUpdate<InputState>();
      RequireForUpdate<PlayerComponent>();
      RequireForUpdate<PhysicsWorldSingleton>();
    }

    protected override void OnUpdate()
    {
      var input = SystemAPI.GetSingleton<InputState>();
      var movementAmount = math.saturate(
        math.length(new float2(input.Horizontal, input.Vertical)));
      var state = SystemAPI.GetSingletonRW<FootstepState>();
      var collisionWorld = SystemAPI.GetSingleton<PhysicsWorldSingleton>().CollisionWorld;

      var playerPosition = float3.zero;
      var playerEntity = Entity.Null;
      foreach (var (transform, entity) in SystemAPI.Query<RefRO<LocalTransform>>()
        .WithAll<PlayerComponent>()
        .WithEntityAccess())
      {
        playerPosition = transform.ValueRO.Position;
        playerEntity = entity;
        break;
      }

      if (playerEntity == Entity.Null)
      {
        return;
      }

      var grounded = IsGrounded(collisionWorld, playerPosition, playerEntity);
      var commands = new EntityCommandBuffer(Allocator.Temp);

      if (!state.ValueRO.Initialized)
      {
        state.ValueRW.Initialized = true;
        state.ValueRW.WasGrounded = grounded;
      }

      if (!grounded)
      {
        state.ValueRW.Phase = 0f;
        state.ValueRW.WasGrounded = false;
        commands.Playback(EntityManager);
        commands.Dispose();
        return;
      }

      if (!state.ValueRO.WasGrounded)
      {
        CreateFootstepEvent(ref commands, playerPosition);
        state.ValueRW.Phase = 0f;
      }

      state.ValueRW.WasGrounded = true;
      if (movementAmount <= MovementThreshold)
      {
        state.ValueRW.Phase = 0f;
        commands.Playback(EntityManager);
        commands.Dispose();
        return;
      }

      state.ValueRW.Phase +=
        HandSwayFrequency * movementAmount * SystemAPI.Time.DeltaTime;
      while (state.ValueRO.Phase >= StepPhase)
      {
        state.ValueRW.Phase -= StepPhase;
        CreateFootstepEvent(ref commands, playerPosition);
      }

      commands.Playback(EntityManager);
      commands.Dispose();
    }

    private static void CreateFootstepEvent(
      ref EntityCommandBuffer commands,
      float3 position)
    {
      var eventEntity = commands.CreateEntity();
      commands.AddComponent(eventEntity, new SfxEvent
      {
        Id = SfxId.FOOTSTEP,
        Position = position
      });
    }

    private static bool IsGrounded(
      CollisionWorld collisionWorld,
      float3 position,
      Entity playerEntity)
    {
      var collector = new FootstepGroundCollector
      {
        PlayerEntity = playerEntity,
        MaxFraction = 1f
      };

      return collisionWorld.BoxCastCustom(
        position + new float3(0f, -0.9f, 0f),
        quaternion.identity,
        new float3(0.4f, 0.05f, 0.4f),
        new float3(0f, -1f, 0f),
        0.1f,
        ref collector,
        CollisionFilter.Default);
    }

    private struct FootstepGroundCollector : ICollector<ColliderCastHit>
    {
      public Entity PlayerEntity;
      public float MaxFraction { get; set; }
      public bool EarlyOutOnFirstHit => true;
      public int NumHits { get; private set; }

      public bool AddHit(ColliderCastHit hit)
      {
        if (hit.Entity == PlayerEntity)
        {
          return false;
        }

        NumHits++;
        return true;
      }
    }
  }
}
