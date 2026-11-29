using Miner.Engine.Camera;
using Miner.Engine.Input;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Physics.Systems;
using Unity.Transforms;

namespace Miner.Engine.Player
{
  [UpdateInGroup(typeof(PhysicsSystemGroup))]
  [UpdateBefore(typeof(PhysicsInitializeGroup))]
  [BurstCompile]
  public partial class PlayerSystem : SystemBase
  {
    protected override void OnCreate()
    {
      RequireForUpdate<InputState>();
      RequireForUpdate<PlayerComponent>();
      RequireForUpdate<FollowCameraComponent>();
      RequireForUpdate<PhysicsWorldSingleton>();
    }

    [BurstCompile]
    protected override void OnUpdate()
    {
      var inputState = SystemAPI.GetSingleton<InputState>();
      var camera = SystemAPI.GetSingleton<FollowCameraComponent>();
      var physicsWorld = SystemAPI.GetSingleton<PhysicsWorldSingleton>();
      var forward = math.mul(camera.Rotation, new float3(0f, 0f, 1f));
      var right = math.mul(camera.Rotation, new float3(1f, 0f, 0f));
      forward.y = 0f;
      right.y = 0f;
      forward = math.normalizesafe(forward);
      right = math.normalizesafe(right);

      Dependency = new PlayerMovementJob
      {
        Movement = right * inputState.Horizontal + forward * inputState.Vertical,
        Speed = 5f,
        JumpPressed = inputState.JumpPressed,
        JumpHeld = inputState.JumpHeld,
        DeltaTime = SystemAPI.Time.DeltaTime,
        CollisionWorld = physicsWorld.CollisionWorld
      }.ScheduleParallel(Dependency);
    }

    [BurstCompile]
    private partial struct PlayerMovementJob : IJobEntity
    {
      private const float JumpVelocity = 2f;
      private const float JumpHoldAcceleration = 10f;
      private const float MaxJumpHoldTime = 0.18f;
      private const float JumpBufferDuration = 0.15f;

      public float3 Movement;
      public float Speed;
      public bool JumpPressed;
      public bool JumpHeld;
      public float DeltaTime;
      [ReadOnly] public CollisionWorld CollisionWorld;

      private void Execute(
        ref PhysicsVelocity velocity,
        ref PhysicsMass mass,
        ref PlayerComponent player,
        in LocalTransform transform,
        in Entity entity)
      {
        velocity.Linear.x = Movement.x * Speed;
        velocity.Linear.z = Movement.z * Speed;

        var grounded = IsGrounded(transform.Position, entity);
        if (JumpPressed)
          player.JumpBufferTime = JumpBufferDuration;
        else
          player.JumpBufferTime = math.max(0f, player.JumpBufferTime - DeltaTime);

        if (grounded && player.JumpBufferTime > 0f)
        {
          velocity.Linear.y = JumpVelocity;
          player.JumpHoldTime = 0f;
          player.JumpBufferTime = 0f;
        }

        if (JumpHeld && velocity.Linear.y > 0f && player.JumpHoldTime < MaxJumpHoldTime)
        {
          velocity.Linear.y += JumpHoldAcceleration * DeltaTime;
          player.JumpHoldTime += DeltaTime;
        }
        else if (!JumpHeld || velocity.Linear.y <= 0f)
        {
          player.JumpHoldTime = MaxJumpHoldTime;
        }

        mass.InverseInertia = float3.zero;
      }

      private bool IsGrounded(float3 position, Entity playerEntity)
      {
        var collector = new GroundCollector
        {
          PlayerEntity = playerEntity,
          MaxFraction = 1f
        };

        return CollisionWorld.BoxCastCustom(
          position + new float3(0f, -0.9f, 0f),
          quaternion.identity,
          new float3(0.4f, 0.05f, 0.4f),
          new float3(0f, -1f, 0f),
          0.1f,
          ref collector,
          CollisionFilter.Default);
      }
    }

    private struct GroundCollector : ICollector<ColliderCastHit>
    {
      public Entity PlayerEntity;
      public float MaxFraction { get; set; }
      public bool EarlyOutOnFirstHit => true;
      public int NumHits { get; private set; }

      public bool AddHit(ColliderCastHit hit)
      {
        if (hit.Entity == PlayerEntity)
          return false;

        NumHits++;
        return true;
      }
    }
  }
}
