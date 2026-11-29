using Miner.Engine.Sfx;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace Miner.Engine.Equippable
{
  [UpdateInGroup(typeof(SimulationSystemGroup))]
  [UpdateAfter(typeof(EquippableUseSystem))]
  public partial class PickaxeSwingSystem : SystemBase
  {
    protected override void OnUpdate()
    {
      using var commands = new EntityCommandBuffer(Allocator.Temp);

      foreach (var (swingEvent, eventEntity) in SystemAPI
        .Query<RefRO<PickaxeSwingEvent>>()
        .WithEntityAccess())
      {
        var position = float3.zero;
        if (EntityManager.HasComponent<LocalToWorld>(swingEvent.ValueRO.Hand))
        {
          position = EntityManager
            .GetComponentData<LocalToWorld>(swingEvent.ValueRO.Hand)
            .Position;
        }

        var sfxEventEntity = commands.CreateEntity();
        commands.AddComponent(sfxEventEntity, new SfxEvent
        {
          Id = SfxId.PICKAXE_SWING,
          Position = position
        });
        commands.DestroyEntity(eventEntity);
      }

      commands.Playback(EntityManager);
    }
  }
}
