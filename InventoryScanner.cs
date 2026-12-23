using System.Text.RegularExpressions;
using Il2Cpp;
using Il2CppTLD.BigCarry;
using Il2CppTLD.Gear;
using Il2CppTLD.IntBackedUnit;
using UnityEngine;

namespace SafehouseLedger;

internal enum LedgerCategory
{
    WeaponsAndAmmo = 0,
    ToolsAndRepair = 1,
    CookingAndLighting = 2,
    FirestartingAndFuel = 3,
    WaterAndDrinks = 4,
    Food = 5,
    FirstAid = 6,
    Clothing = 7,
    HidesAndMaterials = 8,
    Other = 9,
    Ruined = 10,
}

internal sealed class AggregatedItem
{
    public string Name { get; }
    public LedgerCategory Category { get; }
    public bool IsWater { get; }
    public int Count { get; set; }
    public float Liters { get; set; }
    public bool HasLiquid { get; set; }
    public float WeightKg { get; set; }
    public int ConditionSum { get; set; }
    public int ConditionCount { get; set; }
    public int MinConditionPct { get; set; } = 100;
    public int MaxConditionPct { get; set; } = 0;

    public AggregatedItem(string name, LedgerCategory category, bool isWater = false)
    {
        Name = name;
        Category = category;
        IsWater = isWater;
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

        if (gi.m_KeroseneLampItem != null)
        {
            float lampFuel = Math.Max(0f, gi.m_KeroseneLampItem.m_CurrentFuelLiters.ToQuantity(1f));
            if (lampFuel > 0.001f || Settings.Instance.MergeVariants)
            {
                HasLiquid = true;
                Liters += lampFuel;
            }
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
        if (Settings.Instance.ConditionDisplay == ConditionDisplayMode.Off)
            return;

        if (!HasMeaningfulCondition(gi))
            return;

        int pct = Math.Clamp(gi.GetRoundedCondition(), 0, 100);
        ConditionSum += pct;
        ConditionCount += 1;
        if (pct < MinConditionPct)
            MinConditionPct = pct;
        if (pct > MaxConditionPct)
            MaxConditionPct = pct;
    }

    internal static bool HasMeaningfulCondition(GearItem gi)
    {
        if (gi.m_WaterSupply != null)
            return false;

        string withCond = gi.DisplayNameWithCondition;
        if (!string.IsNullOrEmpty(withCond) && withCond.Contains('%'))
            return true;

        string invWithCond = gi.GetDisplayNameForInventoryInterfaces();
        if (!string.IsNullOrEmpty(invWithCond) && invWithCond.Contains('%'))
            return true;

        if (gi.GetRoundedCondition() < 100)
            return true;

        GearItemData data = gi.m_GearItemData;
        if (data != null && (data.m_DailyHPDecay > 0f || data.m_ConditionType != ConditionTableType.Unknown))
            return true;

        return gi.m_Repairable != null ||
               gi.m_ToolsItem != null ||
               gi.m_ClothingItem != null ||
               gi.m_FoodItem != null ||
               gi.m_GunItem != null ||
               gi.m_BowItem != null ||
               gi.m_KeroseneLampItem != null ||
               gi.m_Sharpenable != null ||
               gi.m_Cleanable != null ||
               gi.m_FirstAidItem != null;
    }

    public string Format(ItemLineStyle style)
    {
        string condPart = string.Empty;
        ConditionDisplayMode condMode = Settings.Instance.ConditionDisplay;
        if (condMode != ConditionDisplayMode.Off && ConditionCount > 0)
        {
            if (condMode == ConditionDisplayMode.Range && MinConditionPct != MaxConditionPct)
            {
                condPart = $" [{MinConditionPct}%-{MaxConditionPct}%]";
            }
            else
            {
                int avgPct = (int)Math.Round((double)ConditionSum / ConditionCount);
                condPart = $" [{avgPct}%]";
            }
        }

        if (IsWater)
        {
            return style switch
            {
                ItemLineStyle.QuantityFirst => $"{Liters:0.##} L {Name}{condPart}",
                ItemLineStyle.Compact => $"{Name} {Liters:0.##} L{condPart}",
                _ => $"- {Name}: {Liters:0.##} L{condPart}",
            };
        }

        string liquidSuffix = string.Empty;
        if (HasLiquid)
        {
            liquidSuffix = Liters > 0.001f
                ? $" ({Liters:0.##} L)"
                : " (Empty)";
        }

        return style switch
        {
            ItemLineStyle.QuantityFirst => $"{Count}x {Name}{liquidSuffix}{condPart}",
            ItemLineStyle.Compact => $"{Name} x{Count}{liquidSuffix}{condPart}",
            _ => $"- {Name} x{Count}{liquidSuffix}{condPart}",
        };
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
    public float TotalWaterLiters { get; set; }
    public float TotalFuelLiters { get; set; }
    public float TotalFoodCalories { get; set; }
}

internal static class InventoryScanner
{
    private static readonly Regex TrailingFuelRegex = new(@"\s*\(\d+%\s*Fuel\)\s*$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex TrailingRuinedRegex = new(@"\s*\(Ruined\)\s*$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex TrailingStackCountRegex = new(@"\s*\(\d+\)\s*$", RegexOptions.Compiled);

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

        bool isRuined = IsRuined(gi);
        if (isRuined && Settings.Instance.RuinedItems == RuinedHandling.Hide)
            return;

        (string key, string displayName, LedgerCategory category, bool isWater) = DescribeGearItem(gi, isRuined);

        if (!target.TryGetValue(key, out AggregatedItem entry))
        {
            entry = new AggregatedItem(displayName, category, isWater);
            target[key] = entry;
        }

        int beforeCount = entry.Count;
        float beforeWeight = entry.WeightKg;
        entry.Add(gi);

        if (countTotals)
        {
            result.TotalItemEntries += Math.Max(0, entry.Count - beforeCount);
            result.TotalWeightKg += Math.Max(0f, entry.WeightKg - beforeWeight);
            AccumulateSummaryTotals(gi, isRuined, result);
        }
    }

    private static void AccumulateSummaryTotals(GearItem gi, bool isRuined, BaseScanResult result)
    {
        if (gi.m_WaterSupply != null)
        {
            result.TotalWaterLiters += Math.Max(0f, gi.m_WaterSupply.m_VolumeInLiters.ToQuantity(1f));
            return;
        }

        if (gi.m_LiquidItem != null && IsFuelLiquid(gi.m_LiquidItem))
        {
            result.TotalFuelLiters += Math.Max(0f, gi.m_LiquidItem.m_Liquid.ToQuantity(1f));
        }

        if (gi.m_KeroseneLampItem != null)
        {
            result.TotalFuelLiters += Math.Max(0f, gi.m_KeroseneLampItem.m_CurrentFuelLiters.ToQuantity(1f));
        }

        if (!isRuined && gi.m_FoodItem != null && !gi.m_FoodItem.m_IsDrink)
        {
            result.TotalFoodCalories += Math.Max(0f, gi.m_FoodItem.m_CaloriesRemaining);
        }
    }

    private static bool IsRuined(GearItem gi)
    {
        if (gi.IsWornOut() || gi.m_WornOut)
            return true;

        string raw = gi.GetDisplayNameWithoutConditionForInventoryInterfaces();
        return !string.IsNullOrEmpty(raw) && TrailingRuinedRegex.IsMatch(raw);
    }

    private static (string Key, string DisplayName, LedgerCategory Category, bool IsWater) DescribeGearItem(
        GearItem gi,
        bool isRuined)
    {
        if (gi.m_WaterSupply != null)
        {
            string quality = gi.m_WaterSupply.m_WaterQuality == LiquidQuality.Potable
                ? "Potable"
                : "Unsafe";
            string name = $"Water ({quality})";
            return ($"WATER|{quality}", name, LedgerCategory.WaterAndDrinks, true);
        }

        string cleanName = ResolveCleanItemName(gi);
        LedgerCategory category = isRuined && Settings.Instance.RuinedItems == RuinedHandling.SeparateSection
            ? LedgerCategory.Ruined
            : ClassifyItem(gi, cleanName);

        string key = $"{(int)category}|{cleanName}";
        return (key, cleanName, category, false);
    }

    internal static string ResolveCleanItemName(GearItem gi)
    {
        string raw = null;
        if (Settings.Instance.MergeVariants)
            raw = gi.GetBasicDisplayNameForInventoryInterfaces();

        if (string.IsNullOrWhiteSpace(raw))
            raw = gi.GetDisplayNameWithoutConditionForInventoryInterfaces();
        if (string.IsNullOrWhiteSpace(raw))
            raw = gi.DisplayName;
        if (string.IsNullOrWhiteSpace(raw))
            raw = gi.name.Replace("(Clone)", string.Empty);

        string clean = raw.Trim();

        if (Settings.Instance.MergeVariants || Settings.Instance.RuinedItems == RuinedHandling.SeparateSection)
        {
            clean = TrailingRuinedRegex.Replace(clean, string.Empty).Trim();
        }

        if (Settings.Instance.MergeVariants)
        {
            clean = TrailingFuelRegex.Replace(clean, string.Empty).Trim();
            clean = TrailingStackCountRegex.Replace(clean, string.Empty).Trim();
        }

        // Preserve insulated flask contents when filled.
        InsulatedFlask flask = gi.GetComponent<InsulatedFlask>();
        if (flask != null && flask.m_VolumeLitres.ToQuantity(1f) > 0.001f)
        {
            string contents = flask.GetFullnessLabelWithContents();
            if (!string.IsNullOrWhiteSpace(contents))
                clean = $"{clean} ({contents.Trim()})";
        }

        return clean;
    }

    private static LedgerCategory ClassifyItem(GearItem gi, string cleanName)
    {
        // 1. Weapons & Ammo
        if (gi.m_GunItem != null ||
            gi.m_BowItem != null ||
            gi.m_ArrowItem != null ||
            gi.m_AmmoItem != null ||
            gi.m_AmmoCasingItem != null ||
            gi.m_FlareGunRoundItem != null ||
            (gi.m_PowderItem != null && cleanName.Contains("Gunpowder", StringComparison.OrdinalIgnoreCase)))
        {
            return LedgerCategory.WeaponsAndAmmo;
        }

        // 2. First Aid (checked before LiquidItem so Antiseptic stays in First Aid)
        if (gi.m_FirstAidItem != null || gi.m_PurifyWater != null)
            return LedgerCategory.FirstAid;

        if (gi.m_LiquidItem != null && !IsFuelLiquid(gi.m_LiquidItem))
            return LedgerCategory.FirstAid;

        // 3. Cooking & Lighting
        if (gi.m_CookingPotItem != null ||
            gi.m_KeroseneLampItem != null ||
            gi.m_FlareItem != null ||
            gi.m_FlashlightItem != null ||
            gi.m_TorchItem != null ||
            cleanName.Contains("Cooking", StringComparison.OrdinalIgnoreCase) ||
            cleanName.Contains("Recycled Can", StringComparison.OrdinalIgnoreCase))
        {
            return LedgerCategory.CookingAndLighting;
        }

        // 4. Firestarting & Fuel
        if (gi.m_FireStarterItem != null ||
            gi.m_FuelSourceItem != null ||
            gi.m_MatchesItem != null ||
            (gi.m_LiquidItem != null && IsFuelLiquid(gi.m_LiquidItem)))
        {
            return LedgerCategory.FirestartingAndFuel;
        }

        // 5. Water & Drinks
        if (gi.m_WaterSupply != null ||
            gi.GetComponent<InsulatedFlask>() != null ||
            (gi.m_FoodItem != null && gi.m_FoodItem.m_IsDrink))
        {
            return LedgerCategory.WaterAndDrinks;
        }

        // 6. Food
        if (gi.m_FoodItem != null)
            return LedgerCategory.Food;

        // 7. Clothing
        if (gi.m_ClothingItem != null)
            return LedgerCategory.Clothing;

        // 8. Tools & Repair
        if (gi.m_ToolsItem != null ||
            gi.m_Sharpenable != null ||
            gi.m_Cleanable != null ||
            gi.m_SnareItem != null)
        {
            return LedgerCategory.ToolsAndRepair;
        }

        // 9. Hides, Gut & Materials
        if (gi.m_CharcoalItem != null)
            return LedgerCategory.HidesAndMaterials;

        GearType fallback = gi.m_GearItemData != null ? gi.m_GearItemData.m_Type : GearType.Other;
        return fallback switch
        {
            GearType.Food => LedgerCategory.Food,
            GearType.Clothing => LedgerCategory.Clothing,
            GearType.Material => LedgerCategory.HidesAndMaterials,
            GearType.Tool => LedgerCategory.ToolsAndRepair,
            GearType.FirstAid => LedgerCategory.FirstAid,
            GearType.Firestarting => LedgerCategory.FirestartingAndFuel,
            _ => LedgerCategory.Other,
        };
    }

    private static bool IsFuelLiquid(LiquidItem liquid)
    {
        LiquidType type = liquid.LiquidType;
        if (type == null)
            return false;

        LiquidType kerosene = LiquidType.GetKerosene();
        LiquidType whaleOil = LiquidType.GetWhaleOil();
        return type == kerosene || type == whaleOil;
    }

    internal static string GetContainerDisplayName(Container container)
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
