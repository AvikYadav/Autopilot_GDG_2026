using System.Collections.Generic;
using UnityEngine;

// NEW: spawn timing sent by backend under "spawnSettings"
[System.Serializable]
public class SpawnSettings
{
    public float interArrivalTime;
    public float timeDecreaseRate;
    public float minInterArrivalTime;
    public int[] spawnSequence; // NEW: enemyIds in spawn order, null/empty = random

    public SpawnSettings Copy()
    {
        SpawnSettings copy = new SpawnSettings();
        copy.interArrivalTime = interArrivalTime;
        copy.timeDecreaseRate = timeDecreaseRate;
        copy.minInterArrivalTime = minInterArrivalTime;
        copy.spawnSequence = spawnSequence; // NEW
        return copy;
    }
}

// NEW: mirrors the root key of the level JSON
[System.Serializable]
public class SpawnSettingsEnvelope
{
    public SpawnSettings spawnSettings;
}

// NEW: pure spawn rules (rows, wait floor, settings overlay)
public static class SpawnRules
{
    public const string RowsWarningPrefix = "[Spawn] ";

    // valid rows in 0..maxRow, or null = all rows
    public static List<int> ResolveRows(List<int> allowedRows, int maxRow, string label)
    {
        if (allowedRows == null || allowedRows.Count == 0)
        {
            return null;
        }

        List<int> result = new List<int>();
        foreach (int row in allowedRows)
        {
            if (row >= 0 && row <= maxRow)
            {
                result.Add(row);
            }
            else
            {
                Debug.LogWarning($"{RowsWarningPrefix}{label}: row {row} outside 0..{maxRow}, ignored");
            }
        }

        if (result.Count == 0)
        {
            Debug.LogWarning($"{RowsWarningPrefix}{label}: no valid allowedRows, using all rows");
            return null;
        }
        return result;
    }

    // null = any row (same random call as before)
    public static int PickRow(List<int> validRows, int maxRow)
    {
        if (validRows == null)
        {
            return UnityEngine.Random.Range(0, maxRow + 1);
        }
        return validRows[UnityEngine.Random.Range(0, validRows.Count)];
    }

    // wait never drops below the floor
    public static float NextWait(float timeLeft, float minInterArrivalTime)
    {
        return Mathf.Max(timeLeft, minInterArrivalTime);
    }

    // fields missing from JSON keep their default value
    public static SpawnSettings ParseSpawnSettings(string levelJson, SpawnSettings defaults)
    {
        if (string.IsNullOrWhiteSpace(levelJson))
        {
            return defaults.Copy();
        }

        SpawnSettingsEnvelope envelope = new SpawnSettingsEnvelope();
        envelope.spawnSettings = defaults.Copy();
        try
        {
            JsonUtility.FromJsonOverwrite(levelJson, envelope);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning(RowsWarningPrefix + "invalid spawnSettings JSON, using inspector values: " + e.Message);
            return defaults.Copy();
        }

        if (envelope.spawnSettings == null)
        {
            return defaults.Copy();
        }
        return envelope.spawnSettings;
    }
}
