
using Unity.Entities;
using Unity.Burst;
using Unity.Collections;
using Miner.Engine.Item;
using Miner.Engine.Harvestable;
using Miner.Engine.Camera;
using Unity.Mathematics;
using Unity.Transforms;
using Miner.Engine.Player.Hand;
using Miner.Engine.Player.Inventory;

namespace Miner.Engine.Player
{
  [BurstCompile]
  public partial class PlayerSpawnSystem : SystemBase
  {
    protected override void OnCreate()
    {
      RequireForUpdate<PlayerPrefabComponent>();
    }

    [BurstCompile]
    protected override void OnUpdate()
    {
      using var commands = new EntityCommandBuffer(Allocator.Temp);
      foreach (var prefabComponent in SystemAPI.Query<PlayerPrefabComponent>())
      {
        var entity = commands.Instantiate(prefabComponent.PlayerEntityPrefab);

        commands.AddComponent<PlayerComponent>(entity);
        commands.AddBuffer<InventoryItem>(entity);
        var cameraPivot = commands.CreateEntity();
        commands.AddComponent(cameraPivot, LocalTransform.FromPositionRotation(
          float3.zero,
          quaternion.identity));
        commands.AddComponent<LocalToWorld>(cameraPivot);
        commands.AddComponent(cameraPivot, new FollowCameraComponent
        {
          Offset = new float3(0, 1, 0),
          Rotation = quaternion.identity
        });
        commands.AddComponent(cameraPivot, new Parent { Value = entity });

        var leftHand = commands.Instantiate(prefabComponent.HandPrefab);
        commands.AddComponent(leftHand, new HandComponent { Side = -1f });
        commands.AddComponent(leftHand, new Parent { Value = cameraPivot });

        var rightHand = commands.Instantiate(prefabComponent.HandPrefab);
        commands.AddComponent(rightHand, new HandComponent { Side = 1f });
        commands.AddComponent(rightHand, new Parent { Value = cameraPivot });

        var equipEvent = commands.CreateEntity();
        commands.AddComponent(equipEvent, new EquipEvent
        {
          Id = ItemId.PICKAXE,
          Hand = EquipHand.RIGHT
        });

        equipEvent = commands.CreateEntity();
        commands.AddComponent(equipEvent, new EquipEvent
        {
          Id = ItemId.STONE,
          Hand = EquipHand.LEFT
        });

        var harvestEvent = commands.CreateEntity();
        commands.AddComponent(harvestEvent, new HarvestSpawnEvent
        {
          Id = HarvestableId.ROCK,
          Position = new float3(0f, -4.33f, 0f)
        });

        harvestEvent = commands.CreateEntity();
        commands.AddComponent(harvestEvent, new HarvestSpawnEvent
        {
          Id = HarvestableId.ROCK,
          Position = new float3(2f, -4.33f, 0f)
        });

        harvestEvent = commands.CreateEntity();
        commands.AddComponent(harvestEvent, new HarvestSpawnEvent
        {
          Id = HarvestableId.ROCK,
          Position = new float3(0f, -4.33f, 2f)
        });
      }

      commands.Playback(EntityManager);
      Enabled = false;
    }
  }
}