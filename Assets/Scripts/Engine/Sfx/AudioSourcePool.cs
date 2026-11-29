using System.Collections.Generic;
using UnityEngine;

namespace Miner.Engine.Sfx
{
  public sealed class AudioSourcePool
  {
    private readonly Transform parent;
    private readonly List<AudioSource> sources = new();

    public AudioSourcePool(Transform parent, int initialSize)
    {
      this.parent = parent;
      for (var index = 0; index < Mathf.Max(0, initialSize); index++)
      {
        sources.Add(CreateSource());
      }
    }

    public AudioSource Get()
    {
      foreach (var source in sources)
      {
        if (!source.isPlaying)
        {
          return source;
        }
      }

      var sourceNew = CreateSource();
      sources.Add(sourceNew);
      return sourceNew;
    }

    public void Dispose()
    {
      foreach (var source in sources)
      {
        if (source != null)
        {
          Object.Destroy(source.gameObject);
        }
      }

      sources.Clear();
    }

    private AudioSource CreateSource()
    {
      var gameObject = new GameObject("SFX AudioSource");
      gameObject.transform.SetParent(parent);
      var source = gameObject.AddComponent<AudioSource>();
      source.playOnAwake = false;
      return source;
    }
  }
}
