using Miner.Engine.Input;
using Miner.Engine.Player.Hand;
using Miner.Engine.Sfx;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Miner.Engine.Item
{
  [UpdateInGroup(typeof(SimulationSystemGroup))]
  [UpdateAfter(typeof(InputSystem))]
  [UpdateBefore(typeof(HandSystem))]
  public partial class ItemUseSystem : SystemBase
  {
    protected override void OnCreate()
    {
      RequireForUpdate<InputState>();
      RequireForUpdate<HandComponent>();
    }

    protected override void OnUpdate()
    {
      var input = SystemAPI.GetSingleton<InputState>();
      var deltaTime = SystemAPI.Time.DeltaTime;
      using var commands = new EntityCommandBuffer(Allocator.Temp);

      foreach (var (hand, handEntity) in SystemAPI
        .Query<RefRW<HandComponent>>()
        .WithEntityAccess())
      {
        if (hand.ValueRO.IsUsing)
        {
          hand.ValueRW.UseElapsed += deltaTime;
          if (hand.ValueRO.UseType == ItemUseType.PICKAXE_SWING &&
            !hand.ValueRO.SwingSfxTriggered &&
            hand.ValueRO.UseElapsed >= hand.ValueRO.UseDuration * 0.8f)
          {
            var position = float3.zero;
            if (EntityManager.HasComponent<LocalToWorld>(handEntity))
            {
              position = EntityManager
                .GetComponentData<LocalToWorld>(handEntity)
                .Position;
            }

            var eventEntity = commands.CreateEntity();
            commands.AddComponent(eventEntity, new SfxEvent
            {
              Id = SfxId.PICKAXE_SWING,
              Position = position
            });
            hand.ValueRW.SwingSfxTriggered = true;
          }

          if (!hand.ValueRO.UseEffectTriggered &&
            hand.ValueRO.UseElapsed >= hand.ValueRO.UseDuration)
          {
            if (hand.ValueRO.UseType == ItemUseType.PICKAXE_SWING)
            {
              var eventEntity = commands.CreateEntity();
              commands.AddComponent(eventEntity, new PickaxeSwingEvent
              {
                Hand = handEntity
              });
            }

            hand.ValueRW.UseEffectTriggered = true;
          }

          if (hand.ValueRO.UseElapsed <
            hand.ValueRO.UseDuration + hand.ValueRO.UseCooldownDuration)
          {
            continue;
          }

          hand.ValueRW.IsUsing = false;
          hand.ValueRW.UseElapsed = 0f;
          hand.ValueRW.UseDuration = 0f;
          hand.ValueRW.UseCooldownDuration = 0f;
          hand.ValueRW.UseEffectTriggered = false;
          hand.ValueRW.SwingSfxTriggered = false;
          hand.ValueRW.UseType = ItemUseType.NONE;
          continue;
        }

        var useHeld = hand.ValueRO.Side < 0f
          ? input.LeftUseHeld
          : input.RightUseHeld;
        if (!useHeld)
        {
          continue;
        }

        foreach (var (Item, parent) in SystemAPI
          .Query<RefRO<ItemComponent>, RefRO<Parent>>())
        {
          if (parent.ValueRO.Value != handEntity ||
            Item.ValueRO.UseType == ItemUseType.NONE)
          {
            continue;
          }

          hand.ValueRW.IsUsing = true;
          hand.ValueRW.UseElapsed = 0f;
          hand.ValueRW.UseType = Item.ValueRO.UseType;
          hand.ValueRW.UseDuration =
            ItemUseCatalog.GetUseDuration(Item.ValueRO.UseType);
          hand.ValueRW.UseCooldownDuration =
            ItemUseCatalog.GetCooldownDuration(Item.ValueRO.UseType);
          hand.ValueRW.UseEffectTriggered = false;
          hand.ValueRW.SwingSfxTriggered = false;
          break;
        }
      }

      commands.Playback(EntityManager);
    }
  }
}
