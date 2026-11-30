using System;
using System.Collections.Generic;
using Miner.Engine.Equippable;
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
      var authoring = UnityEngine.Object.FindAnyObjectByType<SfxPrefabAuthoring>();
      if (authoring == null || authoring.SfxPrefab == null)
      {
        return false;
      }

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

        sounds[id] = new SfxData
        {
          Clip = source.clip,
          Volume = source.volume,
          Pitch = source.pitch
        };
      }

      audioSourcePool = new AudioSourcePool(
        new GameObject("AudioSourcePool").transform,
        authoring.InitialAudioSourcePoolSize);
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
