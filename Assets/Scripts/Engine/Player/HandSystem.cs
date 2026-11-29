using Miner.Engine.Camera;
using Miner.Engine.Equippable;
using Miner.Engine.Input;
using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Miner.Engine.Player
{
  public struct HandComponent : IComponentData
  {
    public float Side;
    public bool IsUsing;
    public float UseElapsed;
    public float UseDuration;
    public float UseCooldownDuration;
    public bool UseEffectTriggered;
    public EquippableUseType UseType;
  }

  [BurstCompile]
  [UpdateInGroup(typeof(SimulationSystemGroup))]
  [UpdateBefore(typeof(TransformSystemGroup))]
  [UpdateAfter(typeof(CameraSystem))]
  public partial class HandSystem : SystemBase
  {
    protected override void OnCreate()
    {
      RequireForUpdate<FollowCameraComponent>();
      RequireForUpdate<InputState>();
      RequireForUpdate<HandComponent>();
    }

    [BurstCompile]
    protected override void OnUpdate()
    {
      var camera = SystemAPI.GetSingleton<FollowCameraComponent>();
      var input = SystemAPI.GetSingleton<InputState>();
      var movementAmount = math.saturate(math.length(new float2(input.Horizontal, input.Vertical)));

      Dependency = new HandMovementJob
      {
        CameraPitch = camera.Pitch,
        MovementAmount = movementAmount,
        DeltaTime = SystemAPI.Time.DeltaTime,
        PositionSmoothing = 12f,
        Time = (float)SystemAPI.Time.ElapsedTime,
        ForwardDistance = 0.8f,
        SideDistance = 0.43f,
        VerticalOffset = -0.25f,
        ForwardSwayAmount = 0.08f,
        VerticalSwayAmount = 0.04f,
        SwayFrequency = 8f
      }.ScheduleParallel(Dependency);
    }

    [BurstCompile]
    private partial struct HandMovementJob : IJobEntity
    {
      public float CameraPitch;
      public float MovementAmount;
      public float DeltaTime;
      public float PositionSmoothing;
      public float Time;
      public float ForwardDistance;
      public float SideDistance;
      public float VerticalOffset;
      public float ForwardSwayAmount;
      public float VerticalSwayAmount;
      public float SwayFrequency;

      private void Execute(ref LocalTransform transform, in HandComponent hand)
      {
        var cameraRotation = quaternion.RotateX(CameraPitch);
        var forward = math.mul(cameraRotation, new float3(0f, 0f, 1f));
        var right = math.mul(cameraRotation, new float3(1f, 0f, 0f));
        var up = math.mul(cameraRotation, new float3(0f, 1f, 0f));
        var sway = math.sin(Time * SwayFrequency) * MovementAmount;
        var forwardSway = sway * ForwardSwayAmount * hand.Side;
        var verticalSway = math.cos(Time * SwayFrequency) *
          VerticalSwayAmount *
          MovementAmount *
          hand.Side;
        var localOffset = new float3(0f, 0f, -0.25f);
        var targetPosition =
          forward * (ForwardDistance + forwardSway) +
          right * (hand.Side * SideDistance) +
          up * (VerticalOffset + verticalSway) +
          math.mul(cameraRotation, localOffset);
        var targetRotation = cameraRotation;

        if (hand.IsUsing && hand.UseType == EquippableUseType.PICKAXE_SWING)
        {
          var towardCenter = -right * hand.Side;
          var readyPosition = up * 0.2f - forward * 0.2f;
          var followThroughPosition =
            -up * 0.2f + forward * 0.25f + towardCenter * 0.3f;
          float swingAngle;
          float3 swingOffset;

          if (hand.UseElapsed < hand.UseDuration)
          {
            var progress = math.saturate(hand.UseElapsed / hand.UseDuration);
            if (progress < 0.8f)
            {
              var raiseProgress = progress / 0.8f;
              swingAngle = SmoothStep(0f, -95f, raiseProgress);
              swingOffset = math.lerp(float3.zero, readyPosition, SmoothStep01(raiseProgress));
            }
            else
            {
              var downProgress = (progress - 0.8f) / 0.2f;
              swingAngle = SmoothStep(-95f, 110f, downProgress);
              swingOffset = math.lerp(readyPosition, followThroughPosition, SmoothStep01(downProgress));
            }
          }
          else
          {
            var cooldownProgress = math.saturate(
              (hand.UseElapsed - hand.UseDuration) / hand.UseCooldownDuration);
            var smoothCooldownProgress = SmoothStep01(cooldownProgress);
            swingAngle = math.lerp(110f, 0f, smoothCooldownProgress);
            swingOffset = math.lerp(
              followThroughPosition,
              float3.zero,
              smoothCooldownProgress);
          }

          targetPosition += swingOffset;
          targetRotation = math.mul(cameraRotation, quaternion.RotateX(math.radians(swingAngle)));
        }

        var smoothing = 1f - math.exp(-PositionSmoothing * DeltaTime);

        transform.Position = math.lerp(transform.Position, targetPosition, smoothing);
        transform.Rotation = targetRotation;
      }

      private static float SmoothStep(float start, float end, float t)
      {
        return math.lerp(start, end, SmoothStep01(t));
      }

      private static float SmoothStep01(float t)
      {
        t = math.saturate(t);
        return t * t * (3f - 2f * t);
      }
    }
  }
}
