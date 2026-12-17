
using Miner.Engine.Sfx;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;
using UnityEngine.VFX;

namespace Miner.Engine.Vfx
{

  public partial class VfxSystem : SystemBase
  {
    protected override void OnUpdate()
    {
      using var commands = new EntityCommandBuffer(Allocator.Temp);

      foreach (var (drop, entity) in SystemAPI
        .Query<RefRW<VfxEvent>>()
        .WithEntityAccess())
      {
        switch (drop.ValueRO.Type)
        {
          case VfxType.ROCK_HIT:
            var hitVfx = GameObject.Find(drop.ValueRO.Type.ToString().ToLower()).GetComponent<VisualEffect>();
            hitVfx.transform.position = drop.ValueRO.Position;
            hitVfx.Play();

            var sfxEventEntity = commands.CreateEntity();
            commands.AddComponent(sfxEventEntity, new SfxEvent
            {
              Id = SfxId.PICKAXE_HIT,
              Position = drop.ValueRO.Position
            });

            break;

          case VfxType.ROCK_BREAK:
            var vfx = GameObject.Find(drop.ValueRO.Type.ToString().ToLower()).GetComponent<VisualEffect>();
            vfx.transform.position = drop.ValueRO.Position;
            vfx.Play();

            sfxEventEntity = commands.CreateEntity();
            commands.AddComponent(sfxEventEntity, new SfxEvent
            {
              Id = SfxId.ROCK_BREAK,
              Position = drop.ValueRO.Position
            });

            //

            break;
        }

        commands.DestroyEntity(entity);
      }

      commands.Playback(EntityManager);
    }
  }

}