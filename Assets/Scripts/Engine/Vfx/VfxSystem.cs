
using Unity.Collections;
using Unity.Entities;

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
          case VfxType.ROCK_BREAK:

            // Gather and play VFX graph

            //

            break;
        }

        commands.DestroyEntity(entity);
      }
    }
  }

}