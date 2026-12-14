using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Slafurry.Systems.Save;

/// <summary>One party member's numbers for a single battle.</summary>
[Serializable]
public class BattleCharacterStat
{
    public string characterId;
    public string characterName;
    public float damageDealt;
    public int kills;
    public float damageTaken;
    public float healingReceived;
    public float fieldSeconds;
}

/// <summary>A finished (or in-progress) battle: level, result and per-character stats.</summary>
[Serializable]
public class BattleRecord
{
    public string levelId;
    public string levelName;
    public bool victory;
    public bool storyBattle;
    public float durationSeconds;
    public string finishedAtUtc;
    public int powerUpsCollected;
    public List<BattleCharacterStat> characters = new List<BattleCharacterStat>();

    [JsonIgnore]
    public float TotalDamage
    {
        get
        {
            float total = 0f;
            foreach (BattleCharacterStat stat in characters)
                if (stat != null) total += stat.damageDealt;
            return total;
        }
    }

    [JsonIgnore]
    public DateTime FinishedAtLocal =>
        DateTime.TryParse(finishedAtUtc, null, System.Globalization.DateTimeStyles.RoundtripKind, out DateTime t)
            ? t.ToLocalTime()
            : DateTime.MinValue;
}

[Serializable]
public class BattleHistorySaveData
{
    public List<BattleRecord> records = new List<BattleRecord>();
}

/// <summary>
/// The last <see cref="MaxRecords"/> battles, newest first, saved to
/// battle_history.json. Written by <see cref="BattleStatsTracker"/> when a
/// battle ends; read by <see cref="BattleHistoryUI"/>.
/// </summary>
public static class BattleHistory
{
    public const string SaveFileName = "battle_history";
    public const int MaxRecords = 20;

    private static BattleHistorySaveData data;

    public static IReadOnlyList<BattleRecord> Records
    {
        get
        {
            EnsureLoaded();
            return data.records;
        }
    }

    public static void Add(BattleRecord record)
    {
        if (record == null)
            return;

        EnsureLoaded();
        data.records.Insert(0, record);

        if (data.records.Count > MaxRecords)
            data.records.RemoveRange(MaxRecords, data.records.Count - MaxRecords);

        Save.To(data, SaveFileName);
    }

    private static void EnsureLoaded()
    {
        if (data != null)
            return;

        data = Save.From(SaveFileName, new BattleHistorySaveData()) ?? new BattleHistorySaveData();
        data.records ??= new List<BattleRecord>();
        data.records.RemoveAll(r => r == null);
    }
}
