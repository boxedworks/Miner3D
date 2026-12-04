using Miner.Engine.Camera;
using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Miner.Engine.Item.Drops
{
  [BurstCompile]
  [UpdateInGroup(typeof(SimulationSystemGroup))]
  [UpdateAfter(typeof(CameraSystem))]
  [UpdateAfter(typeof(ItemDropSystem))]
  [UpdateBefore(typeof(TransformSystemGroup))]
  public partial class ItemDropBillboardSystem : SystemBase
  {
    protected override void OnCreate()
    {
      RequireForUpdate<FollowCameraComponent>();
      RequireForUpdate<ItemDropComponent>();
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

      private void Execute(ref LocalTransform transform, in ItemDropComponent drop)
      {
        transform.Rotation = math.mul(
          CameraRotation,
          quaternion.RotateZ(drop.RotationZ));
      }
    }
  }
}
