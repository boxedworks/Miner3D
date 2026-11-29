using Miner.Engine.Player;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;

namespace Miner.Engine.Equippable
{
  [BurstCompile]
  public partial class EquippableSpawnSystem : SystemBase
  {
    protected override void OnCreate()
    {
      RequireForUpdate<EquippablePrefabComponent>();
      RequireForUpdate<EquippableDefinition>();
      RequireForUpdate<HandComponent>();
    }

    [BurstCompile]
    protected override void OnUpdate()
    {
      var leftHand = Entity.Null;
      var rightHand = Entity.Null;
      foreach (var (hand, entity) in SystemAPI
        .Query<RefRO<HandComponent>>()
        .WithEntityAccess())
      {
        if (hand.ValueRO.Side < 0f)
        {
          leftHand = entity;
        }
        else if (hand.ValueRO.Side > 0f)
        {
          rightHand = entity;
        }
      }

      var definitions = SystemAPI.GetSingletonBuffer<EquippableDefinition>(true);
      using var commands = new EntityCommandBuffer(Allocator.Temp);

      foreach (var (equipEvent, eventEntity) in SystemAPI
        .Query<RefRO<EquipEvent>>()
        .WithEntityAccess())
      {
        var targetHand = equipEvent.ValueRO.Hand == EquipHand.LEFT
          ? leftHand
          : rightHand;

        if (targetHand == Entity.Null)
        {
          continue;
        }

        foreach (var (equippable, parent, entity) in SystemAPI
          .Query<RefRO<EquippableComponent>, RefRO<Parent>>()
          .WithEntityAccess())
        {
          if (parent.ValueRO.Value == targetHand)
          {
            commands.DestroyEntity(entity);
          }
        }

        foreach (var definition in definitions)
        {
          if (definition.Id != equipEvent.ValueRO.Id)
          {
            continue;
          }

          var entity = commands.Instantiate(definition.Prefab);
          commands.AddComponent(entity, new EquippableComponent
          {
            Id = definition.Id,
            Slot = definition.Slot,
            UseType = definition.UseType
          });
          commands.AddComponent(entity, new Parent { Value = targetHand });
          break;
        }

        commands.DestroyEntity(eventEntity);
      }

      commands.Playback(EntityManager);
    }
  }
}
