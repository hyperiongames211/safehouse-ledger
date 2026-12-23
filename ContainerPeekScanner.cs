using Il2Cpp;
using Il2CppTLD.IntBackedUnit;

namespace SafehouseLedger;

internal enum PeekItemTone
{
    Normal = 0,
    Water = 1,
    LowCondition = 2,
    Ruined = 3,
    Cured = 4,
    Salt = 5,
}

internal sealed class PeekRow
{
    public string Name { get; set; }
    public string RightText { get; set; }
    public PeekItemTone Tone { get; set; }
}

internal sealed class PeekSnapshot
{
    public string Title { get; init; } = "Storage";
    public string Summary { get; init; } = string.Empty;
    public List<PeekRow> VisibleRows { get; } = new();
    public int HiddenCount { get; set; }
    public bool IsEmpty => VisibleRows.Count == 0 && HiddenCount == 0;
}

internal sealed class PeekAggregatedItem
{
    public string Name { get; }
    public bool IsWater { get; }
    public bool IsRuined { get; }
    public int Count { get; set; }
    public float Liters { get; set; }
    public bool HasLiquid { get; set; }
    public float WeightKg { get; set; }
    public int ConditionSum { get; set; }
    public int ConditionCount { get; set; }
    public int MinConditionPct { get; set; } = 100;
    public int MaxConditionPct { get; set; } = 0;

    public PeekAggregatedItem(string name, bool isWater, bool isRuined)
    {
        Name = name;
        IsWater = isWater;
        IsRuined = isRuined;
    }

    public int Add(GearItem gi)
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
                return 1;
            }
            return 0;
        }

        if (gi.m_LiquidItem != null)
        {
            HasLiquid = true;
            Liters += Math.Max(0f, gi.m_LiquidItem.m_Liquid.ToQuantity(1f));
            Count += 1;
            TrackCondition(gi);
            return 1;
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
            return 1;
        }

        if (gi.m_StackableItem != null)
        {
            int units = Math.Max(1, gi.m_StackableItem.m_Units);
            Count += units;
            TrackCondition(gi);
            return units;
        }

        Count += 1;
        TrackCondition(gi);
        return 1;
    }

    private void TrackCondition(GearItem gi)
    {
        if (gi.m_WaterSupply != null || !AggregatedItem.HasMeaningfulCondition(gi))
            return;

        int pct = Math.Clamp(gi.GetRoundedCondition(), 0, 100);
        ConditionSum += pct;
        ConditionCount += 1;
        if (pct < MinConditionPct)
            MinConditionPct = pct;
        if (pct > MaxConditionPct)
            MaxConditionPct = pct;
    }

    public PeekRow ToRow(Settings settings)
    {
        string displayName = Name;
        if (!IsWater && HasLiquid)
            displayName += Liters > 0.001f ? $" ({Liters:0.##} L)" : " (Empty)";

        string condPart = string.Empty;
        if (settings.ConditionDisplay != ConditionDisplayMode.Off && ConditionCount > 0)
        {
            if (IsRuined)
            {
                condPart = " 0%";
            }
            else if (settings.ConditionDisplay == ConditionDisplayMode.Range && MinConditionPct != MaxConditionPct)
            {
                condPart = $" {MinConditionPct}%-{MaxConditionPct}%";
            }
            else
            {
                int avg = (int)Math.Round((double)ConditionSum / ConditionCount);
                condPart = $" {avg}%";
            }
        }

        string qtyPart = IsWater ? $"{Liters:0.##} L" : $"x{Count}";
        PeekItemTone tone = PeekItemTone.Normal;
        if (settings.PeekColorCodeItems)
        {
            if (IsWater)
                tone = PeekItemTone.Water;
            else if (IsRuined)
                tone = PeekItemTone.Ruined;
            else if (ConditionCount > 0 && MinConditionPct < 40)
                tone = PeekItemTone.LowCondition;
        }

        return new PeekRow
        {
            Name = displayName,
            RightText = $"{qtyPart}{condPart}",
            Tone = tone,
        };
    }
}

internal static class ContainerPeekScanner
{
    public static PeekSnapshot ScanContainer(Container container)
    {
        if (container == null)
            return null;

        var items = container.m_Items;
        if (items == null || items.Count == 0)
            return null;

        Settings settings = Settings.Instance;
        bool hideRuined = settings.RuinedItems == RuinedHandling.Hide;
        var grouped = new Dictionary<string, PeekAggregatedItem>(StringComparer.OrdinalIgnoreCase);
        int totalUnits = 0;
        float totalWeightKg = 0f;

        for (int i = 0; i < items.Count; i++)
        {
            GearItem gi = items[i]?.m_GearItem;
            if (gi == null)
                continue;

            bool isRuined = gi.IsWornOut();
            if (isRuined && hideRuined)
                continue;

            if (gi.m_WaterSupply != null)
            {
                float liters = gi.m_WaterSupply.m_VolumeInLiters.ToQuantity(1f);
                if (liters <= 0.001f)
                    continue;

                string quality = gi.m_WaterSupply.m_WaterQuality == LiquidQuality.Potable ? "Potable" : "Unsafe";
                string key = $"WATER|{quality}";
                if (!grouped.TryGetValue(key, out PeekAggregatedItem waterEntry))
                {
                    waterEntry = new PeekAggregatedItem($"Water ({quality})", isWater: true, isRuined: false);
                    grouped[key] = waterEntry;
                }

                totalUnits += waterEntry.Add(gi);
                totalWeightKg += Math.Max(0f, gi.GetItemWeightKG(ignoreClothingBonus: true).ToQuantity(1f));
                continue;
            }

            string cleanName = InventoryScanner.ResolveCleanItemName(gi);
            string groupKey = $"{(isRuined ? "R" : "N")}|{cleanName}";
            if (!grouped.TryGetValue(groupKey, out PeekAggregatedItem entry))
            {
                entry = new PeekAggregatedItem(cleanName, isWater: false, isRuined: isRuined);
                grouped[groupKey] = entry;
            }

            totalUnits += entry.Add(gi);
            totalWeightKg += Math.Max(0f, gi.GetItemWeightKG(ignoreClothingBonus: true).ToQuantity(1f));
        }

        if (grouped.Count == 0)
            return null;

        List<PeekAggregatedItem> sorted = SortEntries(grouped.Values, settings.SortMode);

        string title = InventoryScanner.GetContainerDisplayName(container);
        string unitWord = totalUnits == 1 ? "item" : "items";
        string summary = settings.PeekShowTotalWeight
            ? $"{totalUnits} {unitWord}  ·  {totalWeightKg:0.0} kg"
            : $"{totalUnits} {unitWord}";

        var snapshot = new PeekSnapshot
        {
            Title = title,
            Summary = summary,
        };

        int maxRows = Math.Max(1, settings.PeekMaxVisibleItems);
        int visible = Math.Min(sorted.Count, maxRows);
        for (int i = 0; i < visible; i++)
            snapshot.VisibleRows.Add(sorted[i].ToRow(settings));

        snapshot.HiddenCount = Math.Max(0, sorted.Count - visible);
        return snapshot;
    }

    public static PeekSnapshot ScanCuringStorage(CuringStorage curing)
    {
        if (curing == null)
            return null;

        Settings settings = Settings.Instance;
        float saltKg = Math.Max(0f, curing.CurrentSaltStorage.ToQuantity(1f));
        float saltCapKg = Math.Max(0f, curing.SaltStorageCapacity.ToQuantity(1f));
        var curingItems = curing.CuringItems;
        int itemCount = curingItems?.Count ?? 0;

        if (itemCount == 0 && saltKg <= 0.001f)
            return null;

        float totalWeightKg = Math.Max(0f, curing.TotalWeight.ToQuantity(1f));
        float hoursUntilCured = curing.m_HoursUntilCured;
        bool hideRuined = settings.RuinedItems == RuinedHandling.Hide;

        var rows = new List<PeekRow>();
        var grouped = new Dictionary<string, (string Name, string Status, int Count, int CondSum, int CondMin, int CondMax, bool IsCured, bool IsRuined)>(StringComparer.OrdinalIgnoreCase);
        int visibleItemTotal = 0;

        if (curingItems != null)
        {
            for (int i = 0; i < curingItems.Count; i++)
            {
                CuringStorageState.CuringItem ci = curingItems[i];
                if (ci == null)
                    continue;

                int condPct = Math.Clamp((int)Math.Round(ci.m_NormalizedCondition * 100f), 0, 100);
                bool isRuined = condPct <= 0;
                if (isRuined && hideRuined)
                    continue;

                bool isCured = ci.m_HasFinishedCuring;
                string itemName = ResolveCuringItemName(ci, isCured);
                string status = isCured
                    ? "Cured"
                    : hoursUntilCured > 0.01f
                        ? $"{Math.Clamp((int)Math.Round(ci.m_HoursCured / hoursUntilCured * 100f), 0, 99)}% cured"
                        : "Curing";

                string key = $"{itemName}|{status}|{(isRuined ? "R" : "N")}";
                if (grouped.TryGetValue(key, out var existing))
                {
                    grouped[key] = (
                        existing.Name,
                        existing.Status,
                        existing.Count + 1,
                        existing.CondSum + condPct,
                        Math.Min(existing.CondMin, condPct),
                        Math.Max(existing.CondMax, condPct),
                        isCured,
                        isRuined);
                }
                else
                {
                    grouped[key] = (itemName, status, 1, condPct, condPct, condPct, isCured, isRuined);
                }

                visibleItemTotal += 1;
            }
        }

        if (visibleItemTotal == 0 && saltKg <= 0.001f)
            return null;

        if (saltKg > 0.001f)
        {
            string saltRight = saltCapKg > 0.001f
                ? $"{saltKg:0.##} / {saltCapKg:0.##} kg"
                : $"{saltKg:0.##} kg";

            rows.Add(new PeekRow
            {
                Name = "Salt",
                RightText = saltRight,
                Tone = settings.PeekColorCodeItems ? PeekItemTone.Salt : PeekItemTone.Normal,
            });
        }

        foreach (var entry in grouped.Values
            .OrderByDescending(g => g.IsCured)
            .ThenBy(g => g.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(g => g.Status, StringComparer.OrdinalIgnoreCase))
        {
            string name = entry.Count > 1 ? $"{entry.Name} x{entry.Count}" : entry.Name;
            string condPart = string.Empty;
            if (settings.ConditionDisplay != ConditionDisplayMode.Off)
            {
                if (entry.IsRuined)
                    condPart = " 0%";
                else if (settings.ConditionDisplay == ConditionDisplayMode.Range && entry.CondMin != entry.CondMax)
                    condPart = $" {entry.CondMin}%-{entry.CondMax}%";
                else
                    condPart = $" {(int)Math.Round((double)entry.CondSum / entry.Count)}%";
            }

            PeekItemTone tone = PeekItemTone.Normal;
            if (settings.PeekColorCodeItems)
            {
                if (entry.IsRuined)
                    tone = PeekItemTone.Ruined;
                else if (entry.IsCured)
                    tone = PeekItemTone.Cured;
                else if (entry.CondMin < 40)
                    tone = PeekItemTone.LowCondition;
            }

            rows.Add(new PeekRow
            {
                Name = name,
                RightText = $"{entry.Status}{condPart}",
                Tone = tone,
            });
        }

        string unitWord = visibleItemTotal == 1 ? "item" : "items";
        string summary = settings.PeekShowTotalWeight
            ? $"{visibleItemTotal} {unitWord}  ·  {totalWeightKg:0.0} kg"
            : $"{visibleItemTotal} {unitWord}";

        var snapshot = new PeekSnapshot
        {
            Title = "Meat Curing Box",
            Summary = summary,
        };

        int maxRows = Math.Max(1, settings.PeekMaxVisibleItems);
        int visible = Math.Min(rows.Count, maxRows);
        for (int i = 0; i < visible; i++)
            snapshot.VisibleRows.Add(rows[i]);

        snapshot.HiddenCount = Math.Max(0, rows.Count - visible);
        return snapshot;
    }

    private static string ResolveCuringItemName(CuringStorageState.CuringItem ci, bool isCured)
    {
        if (ci.m_InstantiatedItem != null)
        {
            string resolved = InventoryScanner.ResolveCleanItemName(ci.m_InstantiatedItem);
            if (!string.IsNullOrWhiteSpace(resolved))
                return resolved;
        }

        if (isCured)
            return ci.m_IsFish ? "Cured Fish" : "Cured Meat";

        return ci.m_IsFish ? "Fish" : "Meat";
    }

    private static List<PeekAggregatedItem> SortEntries(IEnumerable<PeekAggregatedItem> entries, ItemSortMode mode)
    {
        return mode switch
        {
            ItemSortMode.QuantityDescending => entries
                .OrderByDescending(e => e.IsWater ? 1 : e.Count)
                .ThenBy(e => e.Name, StringComparer.OrdinalIgnoreCase)
                .ToList(),
            ItemSortMode.WeightDescending => entries
                .OrderByDescending(e => e.WeightKg)
                .ThenBy(e => e.Name, StringComparer.OrdinalIgnoreCase)
                .ToList(),
            _ => entries
                .OrderBy(e => e.IsRuined ? 1 : 0)
                .ThenBy(e => e.Name, StringComparer.OrdinalIgnoreCase)
                .ToList(),
        };
    }
}
