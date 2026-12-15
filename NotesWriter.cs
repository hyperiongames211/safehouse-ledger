using System.Text;
using System.Text.RegularExpressions;
using Il2Cpp;

namespace SafehouseLedger;

internal static class NotesWriter
{
    private static readonly LedgerCategory[] CategoryOrder =
    {
        LedgerCategory.WeaponsAndAmmo,
        LedgerCategory.ToolsAndRepair,
        LedgerCategory.CookingAndLighting,
        LedgerCategory.FirestartingAndFuel,
        LedgerCategory.WaterAndDrinks,
        LedgerCategory.Food,
        LedgerCategory.FirstAid,
        LedgerCategory.Clothing,
        LedgerCategory.HidesAndMaterials,
        LedgerCategory.Other,
        LedgerCategory.Ruined,
    };

    public static void WriteBaseNote(BaseRecord baseRecord, BaseScanResult scan, string previousName = null)
    {
        Log log = GameManager.GetLogComponent();
        if (log == null)
            return;

        string notes = log.m_GeneralNotes ?? string.Empty;

        if (!string.IsNullOrWhiteSpace(previousName) &&
            !string.Equals(previousName, baseRecord.Name, StringComparison.Ordinal))
        {
            notes = RemoveBaseBlock(notes, previousName);
        }

        string formattedBlock = FormatBaseBlock(baseRecord, scan);
        string updated = UpsertBaseBlock(notes, baseRecord.Name, formattedBlock);

        ApplyNotesToGame(log, updated);
    }

    public static void RemoveBaseNote(BaseRecord baseRecord)
    {
        Log log = GameManager.GetLogComponent();
        if (log == null)
            return;

        string notes = log.m_GeneralNotes ?? string.Empty;
        string updated = RemoveBaseBlock(notes, baseRecord.Name);
        ApplyNotesToGame(log, updated);
    }

    private static string BuildStartMarker(string baseName) => $"=== [Base: {baseName}] ===";
    private static string BuildEndMarker(string baseName) => $"=== [/Base: {baseName}] ===";

    private static string UpsertBaseBlock(string notes, string baseName, string newBlock)
    {
        string pattern = BuildBlockPattern(baseName);
        if (Regex.IsMatch(notes, pattern, RegexOptions.Singleline))
            return Regex.Replace(notes, pattern, newBlock.Replace("$", "$$"), RegexOptions.Singleline).Trim();

        if (string.IsNullOrWhiteSpace(notes))
            return newBlock;

        return $"{notes.TrimEnd()}\n\n{newBlock}";
    }

    private static string RemoveBaseBlock(string notes, string baseName)
    {
        if (string.IsNullOrWhiteSpace(notes))
            return string.Empty;

        string pattern = BuildBlockPattern(baseName);
        string stripped = Regex.Replace(notes, pattern, string.Empty, RegexOptions.Singleline);
        stripped = Regex.Replace(stripped, @"\n{3,}", "\n\n");
        return stripped.Trim();
    }

    private static string BuildBlockPattern(string baseName)
    {
        string start = Regex.Escape(BuildStartMarker(baseName));
        string end = Regex.Escape(BuildEndMarker(baseName));
        return $@"{start}.*?{end}";
    }

    private static string FormatBaseBlock(BaseRecord baseRecord, BaseScanResult scan)
    {
        var sb = new StringBuilder();
        sb.AppendLine(BuildStartMarker(baseRecord.Name));

        string locationLine = string.Equals(baseRecord.Region, baseRecord.Location, StringComparison.OrdinalIgnoreCase)
            ? baseRecord.Region
            : $"{baseRecord.Region} - {baseRecord.Location}";
        sb.AppendLine($"Location: {locationLine}");

        TimeOfDay tod = GameManager.GetTimeOfDayComponent();
        int day = tod != null ? tod.GetDayNumber() : 1;

        Settings settings = Settings.Instance;
        if (settings.ShowSummaryHeader)
        {
            sb.AppendLine($"Updated: Day {day} | {scan.TotalItemEntries:N0} items | {scan.TotalWeightKg:0.#} kg");
            string summary = BuildSummaryLine(scan);
            if (!string.IsNullOrEmpty(summary))
                sb.AppendLine(summary);
        }
        else
        {
            sb.AppendLine($"Updated: Day {day} | {scan.TotalItemEntries:N0} items ({scan.TotalWeightKg:0.#} kg)");
        }

        if (scan.Combined.Count == 0)
        {
            sb.AppendLine("(No stored or placed items found)");
        }
        else
        {
            switch (settings.Layout)
            {
                case ListingLayout.Combined:
                    AppendItemDictionary(sb, scan.Combined, settings);
                    break;

                case ListingLayout.ContainersVsFloor:
                    if (scan.ContainerItems.Count > 0)
                    {
                        sb.AppendLine();
                        sb.AppendLine("== Containers ==");
                        AppendItemDictionary(sb, scan.ContainerItems, settings);
                    }
                    if (scan.LooseItems.Count > 0)
                    {
                        sb.AppendLine();
                        sb.AppendLine("== Placed / Floor ==");
                        AppendItemDictionary(sb, scan.LooseItems, settings);
                    }
                    break;

                case ListingLayout.ByContainer:
                    foreach (ContainerGroup group in scan.ByContainer)
                    {
                        sb.AppendLine();
                        sb.AppendLine($"== {group.Title} ==");
                        AppendItemDictionary(sb, group.Items, settings);
                    }
                    if (scan.LooseItems.Count > 0)
                    {
                        sb.AppendLine();
                        sb.AppendLine("== Placed / Floor ==");
                        AppendItemDictionary(sb, scan.LooseItems, settings);
                    }
                    break;
            }
        }

        sb.Append(BuildEndMarker(baseRecord.Name));
        return sb.ToString();
    }

    private static string BuildSummaryLine(BaseScanResult scan)
    {
        var parts = new List<string>(3);
        if (scan.TotalWaterLiters > 0.01f)
            parts.Add($"Water: {scan.TotalWaterLiters:0.##} L");
        if (scan.TotalFuelLiters > 0.01f)
            parts.Add($"Fuel: {scan.TotalFuelLiters:0.##} L");
        if (scan.TotalFoodCalories >= 1f)
            parts.Add($"Food: {(int)Math.Round(scan.TotalFoodCalories):N0} kcal");

        return parts.Count > 0 ? string.Join(" | ", parts) : string.Empty;
    }

    private static void AppendItemDictionary(
        StringBuilder sb,
        Dictionary<string, AggregatedItem> items,
        Settings settings)
    {
        if (!settings.GroupByCategory)
        {
            var normal = SortItems(items.Values.Where(i => i.Category != LedgerCategory.Ruined), settings.SortMode);
            var ruined = SortItems(items.Values.Where(i => i.Category == LedgerCategory.Ruined), settings.SortMode);

            AppendGroup(sb, null, normal, settings.LineStyle);
            if (ruined.Count > 0)
                AppendGroup(sb, "Ruined", ruined, settings.LineStyle);
            return;
        }

        foreach (LedgerCategory category in CategoryOrder)
        {
            var group = SortItems(items.Values.Where(i => i.Category == category), settings.SortMode);
            if (group.Count == 0)
                continue;

            AppendGroup(sb, GetCategoryLabel(category), group, settings.LineStyle);
        }
    }

    private static void AppendGroup(
        StringBuilder sb,
        string header,
        List<AggregatedItem> items,
        ItemLineStyle style)
    {
        if (items.Count == 0)
            return;

        if (style == ItemLineStyle.Compact)
        {
            string joined = string.Join(", ", items.Select(i => i.Format(ItemLineStyle.Compact)));
            sb.AppendLine(string.IsNullOrEmpty(header) ? joined : $"[{header}] {joined}");
            return;
        }

        if (!string.IsNullOrEmpty(header))
            sb.AppendLine($"[{header}]");

        foreach (AggregatedItem item in items)
            sb.AppendLine(item.Format(style));
    }

    private static List<AggregatedItem> SortItems(IEnumerable<AggregatedItem> source, ItemSortMode mode) => mode switch
    {
        ItemSortMode.QuantityDescending => source
            .OrderByDescending(i => i.IsWater ? i.Liters : i.Count)
            .ThenBy(i => i.Name, StringComparer.OrdinalIgnoreCase)
            .ToList(),

        ItemSortMode.WeightDescending => source
            .OrderByDescending(i => i.WeightKg)
            .ThenBy(i => i.Name, StringComparer.OrdinalIgnoreCase)
            .ToList(),

        _ => source
            .OrderBy(i => i.Name, StringComparer.OrdinalIgnoreCase)
            .ToList(),
    };

    private static string GetCategoryLabel(LedgerCategory category) => category switch
    {
        LedgerCategory.WeaponsAndAmmo => "Weapons & Ammo",
        LedgerCategory.ToolsAndRepair => "Tools & Repair",
        LedgerCategory.CookingAndLighting => "Cooking & Lighting",
        LedgerCategory.FirestartingAndFuel => "Firestarting & Fuel",
        LedgerCategory.WaterAndDrinks => "Water & Drinks",
        LedgerCategory.Food => "Food",
        LedgerCategory.FirstAid => "First Aid",
        LedgerCategory.Clothing => "Clothing",
        LedgerCategory.HidesAndMaterials => "Hides, Gut & Materials",
        LedgerCategory.Ruined => "Ruined",
        _ => "Other",
    };

    private static void ApplyNotesToGame(Log log, string updatedNotes)
    {
        log.m_GeneralNotes = updatedNotes;

        Panel_Log panelLog = InterfaceManager.GetPanel<Panel_Log>();
        if (panelLog != null && panelLog.m_NotesTextField != null)
        {
            EnsureUnlimitedNotesLength(panelLog);
            panelLog.m_CachedNotesString = updatedNotes;
            if (panelLog.gameObject.activeInHierarchy)
            {
                panelLog.m_NotesTextField.SetText(updatedNotes);
                panelLog.UpdateNotesSlider();
            }
        }
    }

    public static void EnsureUnlimitedNotesLength(Panel_Log panelLog)
    {
        if (panelLog.m_NotesTextField == null)
            return;

        if (panelLog.m_NotesTextField.m_MaxLength < 500_000)
            panelLog.m_NotesTextField.SetMaxLength(500_000);

        if (panelLog.m_NotesTextField.m_Input != null &&
            panelLog.m_NotesTextField.m_Input.characterLimit != 0 &&
            panelLog.m_NotesTextField.m_Input.characterLimit < 500_000)
        {
            panelLog.m_NotesTextField.m_Input.characterLimit = 500_000;
        }
    }
}
