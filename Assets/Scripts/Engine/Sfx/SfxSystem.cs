using System.Collections.Generic;
using Miner.Engine.Item;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

namespace Miner.Engine.Sfx
{
  [UpdateInGroup(typeof(SimulationSystemGroup))]
  [UpdateAfter(typeof(PickaxeSwingSystem))]
  [UpdateAfter(typeof(FootstepSystem))]
  public partial class SfxSystem : SystemBase
  {
    private const float DefaultPitchVariationMin = -0.15f;
    private const float DefaultPitchVariationMax = 0.15f;

    private readonly Dictionary<SfxId, SfxData> sounds = new();
    private AudioSourcePool audioSourcePool;
    private bool initialized;

    protected override void OnCreate()
    {
      RequireForUpdate<SfxCatalogComponent>();
      RequireForUpdate<SfxDefinition>();
    }

    protected override void OnUpdate()
    {
      if (!initialized && !TryInitialize())
      {
        return;
      }

      using var commands = new EntityCommandBuffer(Allocator.Temp);
      foreach (var (sfxEvent, eventEntity) in SystemAPI
        .Query<RefRO<SfxEvent>>()
        .WithEntityAccess())
      {
        if (sounds.TryGetValue(sfxEvent.ValueRO.Id, out var sound))
        {
          var source = audioSourcePool.Get();
          source.transform.position = sfxEvent.ValueRO.Position;
          source.volume = sound.Volume;
          source.pitch = sound.Pitch + GetPitchVariation(sfxEvent.ValueRO);
          source.PlayOneShot(sound.Clip);
        }

        commands.DestroyEntity(eventEntity);
      }

      commands.Playback(EntityManager);
    }

    protected override void OnDestroy()
    {
      audioSourcePool?.Dispose();
    }

    private bool TryInitialize()
    {
      if (!SystemAPI.TryGetSingleton<SfxCatalogComponent>(out var catalog))
      {
        return false;
      }

      var definitions = SystemAPI.GetSingletonBuffer<SfxDefinition>(true);
      foreach (var definition in definitions)
      {
        var clip = definition.Clip.Value;
        if (clip == null)
        {
          continue;
        }

        sounds[definition.Id] = new SfxData
        {
          Clip = clip,
          Volume = definition.Volume,
          Pitch = definition.Pitch
        };
      }

      audioSourcePool = new AudioSourcePool(
        new GameObject("AudioSourcePool").transform,
        catalog.InitialAudioSourcePoolSize);
      initialized = true;
      return true;
    }

    private static float GetPitchVariation(SfxEvent sfxEvent)
    {
      var min = sfxEvent.PitchVariationMin;
      var max = sfxEvent.PitchVariationMax;
      if (min == 0f && max == 0f)
      {
        min = DefaultPitchVariationMin;
        max = DefaultPitchVariationMax;
      }

      return UnityEngine.Random.Range(min, max);
    }

    private struct SfxData
    {
      public AudioClip Clip;
      public float Volume;
      public float Pitch;
    }
  }
}
