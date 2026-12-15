using Il2Cpp;
using Il2CppTLD.BigCarry;
using Il2CppTLD.Gear;
using Il2CppTLD.IntBackedUnit;
using UnityEngine;

namespace SafehouseLedger;

internal sealed class AggregatedItem
{
    public string Name { get; }
    public GearType Category { get; }
    public int Count { get; set; }
    public float Liters { get; set; }
    public bool HasLiquid { get; set; }
    public float WeightKg { get; set; }
    public float ConditionSum { get; set; }
    public int ConditionCount { get; set; }

    public AggregatedItem(string name, GearType category)
    {
        Name = name;
        Category = category;
    }

    public void Add(GearItem gi)
    {
        float weight = gi.GetItemWeightKG(ignoreClothingBonus: true).ToQuantity(1f);
        WeightKg += Math.Max(0f, weight);

        if (gi.m_WaterSupply != null)
        {
            float liters = gi.m_WaterSupply.m_VolumeInLiters.ToQuantity(1f);
            if (liters > 0.001f)
            {
                HasLiquid = true;
                Liters += liters;
                Count += 1;
            }
            return;
        }

        if (gi.m_LiquidItem != null)
        {
            HasLiquid = true;
            Liters += Math.Max(0f, gi.m_LiquidItem.m_Liquid.ToQuantity(1f));
            Count += 1;
            TrackCondition(gi);
            return;
        }

        if (gi.m_StackableItem != null)
        {
            Count += Math.Max(1, gi.m_StackableItem.m_Units);
            TrackCondition(gi);
            return;
        }

        Count += 1;
        TrackCondition(gi);
    }

    private void TrackCondition(GearItem gi)
    {
        if (!Settings.Instance.ShowCondition)
            return;

        GearItemData data = gi.m_GearItemData;
        if (data != null && data.m_ConditionType == ConditionTableType.Unknown)
            return;

        ConditionSum += Mathf.Clamp01(gi.GetNormalizedCondition());
        ConditionCount += 1;
    }

    public string FormatLine()
    {
        string qtyPart;
        if (HasLiquid && Name.StartsWith("Water (", StringComparison.Ordinal))
        {
            qtyPart = $"{Liters:0.##} L";
        }
        else if (HasLiquid)
        {
            qtyPart = Liters > 0.001f
                ? $"x{Count} ({Liters:0.##} L)"
                : $"x{Count} (Empty)";
        }
        else
        {
            qtyPart = $"x{Count}";
        }

        string condPart = string.Empty;
        if (Settings.Instance.ShowCondition && ConditionCount > 0)
        {
            int avgPct = Mathf.RoundToInt((ConditionSum / ConditionCount) * 100f);
            condPart = $" [{avgPct}%]";
        }

        return HasLiquid && Name.StartsWith("Water (", StringComparison.Ordinal)
            ? $"- {Name}: {qtyPart}{condPart}"
            : $"- {Name} {qtyPart}{condPart}";
    }
}

internal sealed class ContainerGroup
{
    public string Title { get; }
    public Dictionary<string, AggregatedItem> Items { get; } = new(StringComparer.OrdinalIgnoreCase);

    public ContainerGroup(string title)
    {
        Title = title;
    }
}

internal sealed class BaseScanResult
{
    public Dictionary<string, AggregatedItem> Combined { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, AggregatedItem> ContainerItems { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, AggregatedItem> LooseItems { get; } = new(StringComparer.OrdinalIgnoreCase);
    public List<ContainerGroup> ByContainer { get; } = new();

    public int TotalItemEntries { get; set; }
    public float TotalWeightKg { get; set; }
}

internal static class InventoryScanner
{
    public static BaseScanResult Scan(BaseRecord baseRecord)
    {
        var result = new BaseScanResult();
        Settings settings = Settings.Instance;
        float radiusSq = baseRecord.IsOutdoor
            ? Math.Max(baseRecord.Radius, settings.OutdoorScanRadius)
            : float.MaxValue;
        if (baseRecord.IsOutdoor)
            radiusSq *= radiusSq;

        if (settings.IncludeContainers)
            ScanContainers(baseRecord, radiusSq, result);

        if (settings.IncludeLooseItems)
            ScanLooseGear(baseRecord, radiusSq, result);

        return result;
    }

    private static void ScanContainers(BaseRecord baseRecord, float radiusSq, BaseScanResult result)
    {
        var seenIds = new HashSet<int>();
        var containerNameCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var pendingGroups = new List<(string BaseName, List<GearItem> Items)>();

        void ConsiderContainer(Container c, string overrideName = null)
        {
            if (c == null || !c.gameObject.activeInHierarchy)
                return;

            int instanceId = c.GetInstanceID();
            if (!seenIds.Add(instanceId))
                return;

            if (c.m_IsCorpse && !Settings.Instance.IncludeCorpses)
                return;

            if (!Settings.Instance.IncludeUnsearchedContainers && !c.IsInspected() && c.m_NotPopulated)
                return;

            if (baseRecord.IsOutdoor &&
                (c.transform.position - baseRecord.AnchorPosition).sqrMagnitude > radiusSq)
            {
                return;
            }

            var items = c.m_Items;
            if (items == null || items.Count == 0)
                return;

            var validItems = new List<GearItem>(items.Count);
            for (int i = 0; i < items.Count; i++)
            {
                GearItem gi = items[i]?.m_GearItem;
                if (gi != null)
                    validItems.Add(gi);
            }

            if (validItems.Count == 0)
                return;

            string baseName = !string.IsNullOrWhiteSpace(overrideName)
                ? overrideName.Trim()
                : GetContainerDisplayName(c);

            containerNameCounts[baseName] = containerNameCounts.TryGetValue(baseName, out int prev)
                ? prev + 1
                : 1;

            pendingGroups.Add((baseName, validItems));
        }

        var containers = ContainerManager.m_Containers;
        if (containers != null)
        {
            for (int i = 0; i < containers.Count; i++)
                ConsiderContainer(containers[i]);
        }

        var rockCaches = RockCacheManager.s_RockCacheList;
        if (rockCaches != null)
        {
            for (int i = 0; i < rockCaches.Count; i++)
            {
                RockCache rc = rockCaches[i];
                if (rc == null)
                    continue;
                string rcName = RockCacheManager.GetRockCacheName(rc);
                ConsiderContainer(rc.m_Container, string.IsNullOrWhiteSpace(rcName) ? "Rock Cache" : rcName);
            }
        }

        var travoisObjects = UnityEngine.Object.FindObjectsOfType<TravoisBigCarryItem>();
        if (travoisObjects != null)
        {
            for (int i = 0; i < travoisObjects.Length; i++)
            {
                TravoisBigCarryItem travois = travoisObjects[i];
                if (travois != null)
                    ConsiderContainer(travois.m_Container, "Travois");
            }
        }

        var runningIndex = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach ((string baseName, List<GearItem> items) in pendingGroups)
        {
            string title = baseName;
            if (containerNameCounts[baseName] > 1)
            {
                int idx = runningIndex.TryGetValue(baseName, out int cur) ? cur + 1 : 1;
                runningIndex[baseName] = idx;
                title = $"{baseName} #{idx}";
            }

            var group = new ContainerGroup(title);
            foreach (GearItem gi in items)
            {
                AddItem(result.Combined, gi, countTotals: true, result);
                AddItem(result.ContainerItems, gi, countTotals: false, result);
                AddItem(group.Items, gi, countTotals: false, result);
            }

            if (group.Items.Count > 0)
                result.ByContainer.Add(group);
        }
    }

    private static void ScanLooseGear(BaseRecord baseRecord, float radiusSq, BaseScanResult result)
    {
        var allGear = GearManager.m_Gear;
        if (allGear == null)
            return;

        Transform playerTransform = GameManager.GetPlayerTransform();

        for (int i = 0; i < allGear.Count; i++)
        {
            GearItem gi = allGear[i];
            if (gi == null || !gi.gameObject.activeInHierarchy)
                continue;

            if (gi.m_InPlayerInventory || gi.m_InsideContainer)
                continue;

            if (playerTransform != null && gi.transform.IsChildOf(playerTransform))
                continue;

            if (baseRecord.IsOutdoor &&
                (gi.transform.position - baseRecord.AnchorPosition).sqrMagnitude > radiusSq)
            {
                continue;
            }

            AddItem(result.Combined, gi, countTotals: true, result);
            AddItem(result.LooseItems, gi, countTotals: false, result);
        }
    }

    private static void AddItem(
        Dictionary<string, AggregatedItem> target,
        GearItem gi,
        bool countTotals,
        BaseScanResult result)
    {
        if (gi.m_WaterSupply != null && gi.m_WaterSupply.m_VolumeInLiters.ToQuantity(1f) <= 0.001f)
            return;

        (string key, string displayName, GearType category) = DescribeGearItem(gi);

        if (!target.TryGetValue(key, out AggregatedItem entry))
        {
            entry = new AggregatedItem(displayName, category);
            target[key] = entry;
        }

        int beforeCount = entry.Count;
        float beforeWeight = entry.WeightKg;
        entry.Add(gi);

        if (countTotals)
        {
            result.TotalItemEntries += Math.Max(0, entry.Count - beforeCount);
            result.TotalWeightKg += Math.Max(0f, entry.WeightKg - beforeWeight);
        }
    }

    private static (string Key, string DisplayName, GearType Category) DescribeGearItem(GearItem gi)
    {
        GearType category = gi.m_GearItemData != null ? gi.m_GearItemData.m_Type : GearType.Other;

        if (gi.m_WaterSupply != null)
        {
            string quality = gi.m_WaterSupply.m_WaterQuality == LiquidQuality.Potable
                ? "Potable"
                : "Unsafe";
            string name = $"Water ({quality})";
            return ($"WATER|{quality}", name, GearType.Food);
        }

        string displayName = gi.GetDisplayNameWithoutConditionForInventoryInterfaces();
        if (string.IsNullOrWhiteSpace(displayName))
            displayName = gi.DisplayName;
        if (string.IsNullOrWhiteSpace(displayName))
            displayName = gi.name.Replace("(Clone)", string.Empty).Trim();

        string cleanName = displayName.Trim();

        // Include insulated flask contents if any, while keeping identical flasks grouped.
        InsulatedFlask flask = gi.GetComponent<InsulatedFlask>();
        if (flask != null && flask.m_VolumeLitres.ToQuantity(1f) > 0.001f)
        {
            string contents = flask.GetFullnessLabelWithContents();
            if (!string.IsNullOrWhiteSpace(contents))
                cleanName = $"{cleanName} ({contents.Trim()})";
        }

        string key = $"{(int)category}|{cleanName}";
        return (key, cleanName, category);
    }

    private static string GetContainerDisplayName(Container container)
    {
        string name = container.LocalizedDisplayName?.Text();
        if (!string.IsNullOrWhiteSpace(name))
            return name.Trim();

        RockCache rc = container.GetComponent<RockCache>();
        if (rc != null)
        {
            string rcName = RockCacheManager.GetRockCacheName(rc);
            if (!string.IsNullOrWhiteSpace(rcName))
                return rcName.Trim();
            return "Rock Cache";
        }

        return "Container";
    }
}
