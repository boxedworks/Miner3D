using System;
using System.Collections.Generic;
using System.IO;
using Miner.Engine.Harvestable;
using Unity.Plastic.Newtonsoft.Json;
using Unity.Plastic.Newtonsoft.Json.Converters;
using UnityEngine;

namespace Miner.Engine.Item.Drops
{
  public class DropTableSystem
  {

    // Stored as a string-keyed dictionary for human-readable JSON
    private readonly JsonSerializerSettings s_JsonSettings = new()
    {
      Formatting = Formatting.Indented,
      Converters = { new StringEnumConverter() }
    };
    private string DropTableFilePath => Path.Combine(Application.dataPath, "..", "drop_tables.json");
    private string HarvestableDropTableFilePath => Path.Combine(Application.dataPath, "..", "harvestable_drop_tables.json");

    private DropTablesData _dropTables = new();
    private HarvestableDropTablesData _harvestableDropTables = new();

    [Serializable]
    private sealed class DropTablesData
    {

      [SerializeField]
      public Dictionary<DropTableId, DropTable> Tables;
    }

    [Serializable]
    private sealed class HarvestableDropTablesData
    {

      [SerializeField]
      public Dictionary<HarvestableId, List<DropTableId>> Tables;
    }


    public DropTableSystem()
    {
      // _dropTables.Tables = new()
      // {
      //   { DropTableId.ROCK, new()
      //     {
      //       RollChance = 100f,
      //       Entries = new()
      //       {
      //         {
      //           new DropEntry
      //           {
      //             ItemId = ItemId.STONE,
      //             DropChance = 100f,
      //             MinAmount = 1,
      //             MaxAmount = 1
      //           }
      //         }
      //       }
      //     }
      //   }
      // };

      // _harvestableDropTables.Tables = new()
      // {
      //   { HarvestableId.ROCK, new() { DropTableId.ROCK } }
      // };

      // Save();

      Load();
    }

    public void Load()
    {
      if (!File.Exists(DropTableFilePath))
      {
        Debug.LogWarning($"Drop tables file not found at {DropTableFilePath}");
        return;
      }

      var json = File.ReadAllText(DropTableFilePath);
      _dropTables = JsonConvert.DeserializeObject<DropTablesData>(json, s_JsonSettings);

      if (!File.Exists(HarvestableDropTableFilePath))
      {
        Debug.LogWarning($"Harvestable drop tables file not found at {HarvestableDropTableFilePath}");
        return;
      }

      var harvestableJson = File.ReadAllText(HarvestableDropTableFilePath);
      _harvestableDropTables = JsonConvert.DeserializeObject<HarvestableDropTablesData>(harvestableJson, s_JsonSettings);
    }

    public void Save()
    {
      var json = JsonConvert.SerializeObject(_dropTables, s_JsonSettings);
      File.WriteAllText(DropTableFilePath, json);

      var harvestableJson = JsonConvert.SerializeObject(_harvestableDropTables, s_JsonSettings);
      File.WriteAllText(HarvestableDropTableFilePath, harvestableJson);
    }

    public List<DropResult> GetDrops(HarvestableId harvestableId, int rollAmount)
    {
      var result = new List<DropResult>();
      for (var i = 0; i < rollAmount; i++)
      {

        if (!_harvestableDropTables.Tables.TryGetValue(harvestableId, out var dropTableIds))
        {
          return result;
        }

        foreach (var dropTableId in dropTableIds)
        {
          if (!_dropTables.Tables.TryGetValue(dropTableId, out var dropTable))
          {
            continue;
          }

          // if (UnityEngine.Random.value * 100f > dropTable.RollChance)
          // {
          //   continue;
          // }

          var dropRoll = UnityEngine.Random.value * 100f;
          var cumulativeChance = 0f;
          foreach (var entry in dropTable.Entries)
          {

            if (dropRoll > cumulativeChance + entry.DropChance)
            {
              cumulativeChance += entry.DropChance;
              continue;
            }

            var amount = UnityEngine.Random.Range(entry.MinAmount, entry.MaxAmount + 1);
            var resultIndex = result.FindIndex(drop => drop.Id == entry.ItemId);
            if (resultIndex >= 0)
            {
              result[resultIndex] = new DropResult
              {
                Id = entry.ItemId,
                Amount = result[resultIndex].Amount + amount
              };
            }
            else
            {
              result.Add(new DropResult
              {
                Id = entry.ItemId,
                Amount = amount
              });
            }
            break;
          }
        }
      }

      return result;
    }

  }
}