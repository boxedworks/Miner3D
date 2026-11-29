using Miner.Engine.Camera;
using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Miner.Engine.Harvestable
{
  [BurstCompile]
  [UpdateInGroup(typeof(SimulationSystemGroup))]
  [UpdateAfter(typeof(CameraSystem))]
  [UpdateBefore(typeof(TransformSystemGroup))]
  public partial class HarvestableBillboardSystem : SystemBase
  {
    protected override void OnCreate()
    {
      RequireForUpdate<FollowCameraComponent>();
      RequireForUpdate<HarvestableComponent>();
    }

    [BurstCompile]
    protected override void OnUpdate()
    {
      var camera = SystemAPI.GetSingleton<FollowCameraComponent>();

      Dependency = new BillboardJob
      {
        CameraRotation = camera.Rotation
      }.ScheduleParallel(Dependency);
    }

    [BurstCompile]
    private partial struct BillboardJob : IJobEntity
    {
      public quaternion CameraRotation;

      private void Execute(ref LocalTransform transform, in HarvestableComponent harvestable)
      {
        var forward = math.mul(CameraRotation, new float3(0f, 0f, 1f));
        forward.y = 0f;
        forward = math.normalizesafe(forward, new float3(0f, 0f, 1f));
        transform.Rotation = quaternion.LookRotationSafe(
          forward,
          new float3(0f, 1f, 0f));
      }
    }
  }
}
