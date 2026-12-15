using System.Text.Json;
using System.Text.Json.Serialization;
using Il2Cpp;
using MelonLoader.Utils;
using UnityEngine;

namespace SafehouseLedger;

internal sealed class BaseRecord
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Region { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string SceneName { get; set; } = string.Empty;
    public bool IsOutdoor { get; set; }
    public float AnchorX { get; set; }
    public float AnchorY { get; set; }
    public float AnchorZ { get; set; }
    public float Radius { get; set; } = 35f;

    [JsonIgnore]
    public Vector3 AnchorPosition => new(AnchorX, AnchorY, AnchorZ);
}

internal sealed class BaseRegistry
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _storageDir;
    private Dictionary<string, List<BaseRecord>> _basesBySave = new(StringComparer.OrdinalIgnoreCase);

    public BaseRegistry()
    {
        _storageDir = Path.Combine(MelonEnvironment.UserDataDirectory, "SafehouseLedger");
        Directory.CreateDirectory(_storageDir);
        Load();
    }

    private string RegistryPath => Path.Combine(_storageDir, "bases.json");

    public static string GetCurrentSaveKey()
    {
        uint gameId = SaveGameSystem.m_CurrentGameId;
        if (gameId != 0)
            return $"game_{gameId}";

        string saveName = SaveGameSystem.GetCurrentSaveName();
        return string.IsNullOrWhiteSpace(saveName) ? "default" : saveName.Trim();
    }

    public IReadOnlyList<BaseRecord> GetBasesForCurrentSave()
    {
        string saveKey = GetCurrentSaveKey();
        return _basesBySave.TryGetValue(saveKey, out List<BaseRecord> list)
            ? list
            : Array.Empty<BaseRecord>();
    }

    public BaseRecord FindMatchingBase(string sceneName, Vector3 playerPos)
    {
        if (string.IsNullOrEmpty(sceneName))
            return null;

        IReadOnlyList<BaseRecord> bases = GetBasesForCurrentSave();
        BaseRecord bestOutdoor = null;
        float bestDistSq = float.MaxValue;

        foreach (BaseRecord record in bases)
        {
            if (!string.Equals(record.SceneName, sceneName, StringComparison.OrdinalIgnoreCase))
                continue;

            if (!record.IsOutdoor)
                return record;

            float radius = Math.Max(record.Radius, Settings.Instance.OutdoorScanRadius);
            float distSq = (playerPos - record.AnchorPosition).sqrMagnitude;
            if (distSq <= radius * radius && distSq < bestDistSq)
            {
                bestDistSq = distSq;
                bestOutdoor = record;
            }
        }

        return bestOutdoor;
    }

    public BaseRecord UpsertBase(
        string sceneName,
        bool isOutdoor,
        Vector3 anchorPos,
        string name,
        string region,
        string location,
        out string previousName)
    {
        string saveKey = GetCurrentSaveKey();
        if (!_basesBySave.TryGetValue(saveKey, out List<BaseRecord> list))
        {
            list = new List<BaseRecord>();
            _basesBySave[saveKey] = list;
        }

        BaseRecord existing = FindMatchingBase(sceneName, anchorPos);
        if (existing is not null)
        {
            previousName = existing.Name;
            existing.Name = name;
            existing.Region = region;
            existing.Location = location;
            if (isOutdoor)
            {
                existing.AnchorX = anchorPos.x;
                existing.AnchorY = anchorPos.y;
                existing.AnchorZ = anchorPos.z;
                existing.Radius = Settings.Instance.OutdoorScanRadius;
            }

            Save();
            return existing;
        }

        previousName = null;
        string id = isOutdoor
            ? $"{sceneName}_{Guid.NewGuid():N}"[..Math.Min(sceneName.Length + 9, 64)]
            : sceneName;

        var created = new BaseRecord
        {
            Id = id,
            Name = name,
            Region = region,
            Location = location,
            SceneName = sceneName,
            IsOutdoor = isOutdoor,
            AnchorX = anchorPos.x,
            AnchorY = anchorPos.y,
            AnchorZ = anchorPos.z,
            Radius = Settings.Instance.OutdoorScanRadius,
        };

        list.Add(created);
        Save();
        return created;
    }

    public bool RemoveBase(BaseRecord record)
    {
        string saveKey = GetCurrentSaveKey();
        if (!_basesBySave.TryGetValue(saveKey, out List<BaseRecord> list))
            return false;

        bool removed = list.Remove(record);
        if (removed)
            Save();

        return removed;
    }

    private void Load()
    {
        try
        {
            string sourcePath = RegistryPath;
            if (!File.Exists(sourcePath))
            {
                string legacyPath = Path.Combine(MelonEnvironment.UserDataDirectory, "BaseInventoryNotes", "bases.json");
                if (File.Exists(legacyPath))
                    sourcePath = legacyPath;
                else
                    return;
            }

            string json = File.ReadAllText(sourcePath);
            var loaded = JsonSerializer.Deserialize<Dictionary<string, List<BaseRecord>>>(json, JsonOptions);
            if (loaded is not null)
                _basesBySave = new Dictionary<string, List<BaseRecord>>(loaded, StringComparer.OrdinalIgnoreCase);

            if (!File.Exists(RegistryPath) && _basesBySave.Count > 0)
                Save();
        }
        catch (Exception ex)
        {
            MelonLoader.MelonLogger.Warning($"Failed to load base registry: {ex.Message}");
        }
    }

    private void Save()
    {
        try
        {
            string json = JsonSerializer.Serialize(_basesBySave, JsonOptions);
            File.WriteAllText(RegistryPath, json);
        }
        catch (Exception ex)
        {
            MelonLoader.MelonLogger.Warning($"Failed to save base registry: {ex.Message}");
        }
    }
}
