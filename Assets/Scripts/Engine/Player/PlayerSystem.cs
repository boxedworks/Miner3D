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
        ForwardMovement = forward * inputState.Vertical,
        RightMovement = right * inputState.Horizontal,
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
      private const float JumpBufferDuration = 0.3f;
      private const float LandBobDuration = 0.3f;
      private static readonly float3 PlayerBoxHalfExtents = new(0.5f, 0.95f, 0.5f);

      public float3 ForwardMovement;
      public float3 RightMovement;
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
        ApplyMovement(ref velocity, transform.Position, entity);
        ApplyJump(ref velocity, ref player, transform.Position, entity);

        mass.InverseInertia = float3.zero;
      }

      private void ApplyMovement(
        ref PhysicsVelocity velocity,
        float3 position,
        Entity entity)
      {
        var forwardDisplacement = ForwardMovement * Speed * DeltaTime;
        var rightDisplacement = RightMovement * Speed * DeltaTime;
        var movementPosition = position;
        var horizontalVelocity = float3.zero;

        if (CanMove(movementPosition, entity, forwardDisplacement))
        {
          horizontalVelocity += ForwardMovement * Speed;
          movementPosition += forwardDisplacement;
        }

        if (CanMove(movementPosition, entity, rightDisplacement))
          horizontalVelocity += RightMovement * Speed;

        velocity.Linear.x = horizontalVelocity.x;
        velocity.Linear.z = horizontalVelocity.z;
      }

      private void ApplyJump(
        ref PhysicsVelocity velocity,
        ref PlayerComponent player,
        float3 position,
        Entity entity)
      {
        var wasGrounded = player.IsGrounded;
        player.IsGrounded = IsGrounded(position, entity);
        player.LandBobTime = player.IsGrounded && !wasGrounded
          ? LandBobDuration
          : math.max(0f, player.LandBobTime - DeltaTime);
        if (JumpPressed)
          player.JumpBufferTime = JumpBufferDuration;
        else
          player.JumpBufferTime = math.max(0f, player.JumpBufferTime - DeltaTime);

        if (player.IsGrounded && player.JumpBufferTime > 0f)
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
      }

      private bool CanMove(float3 position, Entity playerEntity, float3 displacement)
      {
        var distance = math.length(displacement);
        if (distance <= 0f)
          return true;

        var collector = new MovementCollector
        {
          PlayerEntity = playerEntity,
          MaxFraction = 1f
        };

        return !CollisionWorld.BoxCastCustom(
          position,
          quaternion.identity,
          PlayerBoxHalfExtents,
          displacement / distance,
          distance,
          ref collector,
          CollisionFilter.Default);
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

    private struct MovementCollector : ICollector<ColliderCastHit>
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
