using Miner.Engine.Player;
using Miner.Engine.Input;
using Miner.Engine.Sfx;
using Unity.Entities;
using Unity.Burst;
using Unity.Mathematics;
using Unity.Transforms;

namespace Miner.Engine.Camera
{

  public struct FollowCameraComponent : IComponentData
  {
    public float3 Position;

    public float3 Offset;

    public quaternion Rotation;

    public float Pitch;
  }

  [BurstCompile]
  [UpdateInGroup(typeof(SimulationSystemGroup))]
  [UpdateBefore(typeof(TransformSystemGroup))]
  [UpdateAfter(typeof(InputSystem))]
  [UpdateAfter(typeof(FootstepSystem))]
  public partial class CameraSystem : SystemBase
  {

    UnityEngine.Camera camera;

    protected override void OnCreate()
    {
      RequireForUpdate<FollowCameraComponent>();
      RequireForUpdate<InputState>();
      RequireForUpdate<FootstepState>();
    }

    [BurstCompile]
    protected override void OnUpdate()
    {
      var inputState = SystemAPI.GetSingleton<InputState>();
      var footstepState = SystemAPI.GetSingleton<FootstepState>();
      var movementAmount = math.saturate(
        math.length(new float2(inputState.Horizontal, inputState.Vertical)));
      var playerPosition = float3.zero;
      foreach (var transform in SystemAPI.Query<RefRO<LocalTransform>>()
        .WithAll<PlayerComponent>())
      {
        playerPosition = transform.ValueRO.Position;
        break;
      }

      var job = new CameraMovementJob
      {
        MouseDelta = inputState.MouseDelta,
        PlayerPosition = playerPosition,
        BobOffset = math.sin(footstepState.Phase) * 0.1f * movementAmount,
        DeltaTime = SystemAPI.Time.DeltaTime,
        FollowSmoothing = 12f,
        Sensitivity = 0.0025f,
        MinPitch = math.radians(-89f),
        MaxPitch = math.radians(89f)
      };
      Dependency = job.ScheduleParallel(Dependency);
      Dependency.Complete();

      var cameraComponent = SystemAPI.GetSingleton<FollowCameraComponent>();
      if (camera == null)
      {
        camera = UnityEngine.Camera.main;
      }
      camera.transform.SetPositionAndRotation(
        cameraComponent.Position,
        new UnityEngine.Quaternion(
          cameraComponent.Rotation.value.x,
          cameraComponent.Rotation.value.y,
          cameraComponent.Rotation.value.z,
          cameraComponent.Rotation.value.w));

      UnityEngine.GameObject.Find("PlayerMesh").transform.position = cameraComponent.Position + new float3(0f, -1f, 0f);
    }

    [BurstCompile]
    private partial struct CameraMovementJob : IJobEntity
    {
      public float2 MouseDelta;
      public float Sensitivity;
      public float MinPitch;
      public float MaxPitch;

      public float3 PlayerPosition;
      public float BobOffset;
      public float DeltaTime;
      public float FollowSmoothing;

      private void Execute(ref LocalTransform localTransform, ref FollowCameraComponent camera)
      {
        localTransform.Rotation = math.mul(
          quaternion.RotateY(MouseDelta.x * Sensitivity),
          localTransform.Rotation);
        camera.Pitch = math.clamp(
          camera.Pitch - MouseDelta.y * Sensitivity,
          MinPitch,
          MaxPitch);
        camera.Rotation = math.mul(
          localTransform.Rotation,
          quaternion.RotateX(camera.Pitch));
        var targetPosition = PlayerPosition + camera.Offset + new float3(0f, BobOffset, 0f);
        var smoothing = 1f - math.exp(-FollowSmoothing * DeltaTime);
        camera.Position = math.lerp(camera.Position, targetPosition, smoothing);
        localTransform.Position = camera.Position - PlayerPosition;
      }
    }
  }

}