using System;
using Unity.Entities;
using UnityEngine;

namespace Miner.Engine.Sfx
{
  public struct SfxCatalogComponent : IComponentData
  {
    public int InitialAudioSourcePoolSize;
  }

  public struct SfxDefinition : IBufferElementData
  {
    public SfxId Id;
    public UnityObjectRef<AudioClip> Clip;
    public float Volume;
    public float Pitch;
  }

  public class SfxPrefabBaker : Baker<SfxPrefabAuthoring>
  {
    public override void Bake(SfxPrefabAuthoring authoring)
    {
      var entity = GetEntity(TransformUsageFlags.None);
      AddComponent(entity, new SfxCatalogComponent
      {
        InitialAudioSourcePoolSize = authoring.InitialAudioSourcePoolSize
      });

      var definitions = AddBuffer<SfxDefinition>(entity);
      foreach (Transform sfx in authoring.SfxPrefab.transform)
      {
        if (!Enum.TryParse(sfx.name, true, out SfxId id) ||
          id == SfxId.NONE)
        {
          continue;
        }

        var source = sfx.GetComponentInChildren<AudioSource>();
        if (source == null || source.clip == null)
        {
          continue;
        }

        definitions.Add(new SfxDefinition
        {
          Id = id,
          Clip = source.clip,
          Volume = source.volume,
          Pitch = source.pitch
        });
      }
    }
  }
}
