using System.Text;
using System.Text.RegularExpressions;
using Il2Cpp;
using Il2CppTLD.Gear;

namespace SafehouseLedger;

internal static class NotesWriter
{
    private static readonly GearType[] CategoryOrder =
    {
        GearType.Tool,
        GearType.Firestarting,
        GearType.FirstAid,
        GearType.Food,
        GearType.Clothing,
        GearType.Material,
        GearType.Other,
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
        sb.AppendLine($"Updated: Day {day} | {scan.TotalItemEntries} items ({scan.TotalWeightKg:0.#} kg)");

        Settings settings = Settings.Instance;
        if (scan.Combined.Count == 0)
        {
            sb.AppendLine("(No stored or placed items found)");
        }
        else
        {
            switch (settings.Layout)
            {
                case ListingLayout.Combined:
                    AppendItemDictionary(sb, scan.Combined, settings.GroupByCategory);
                    break;

                case ListingLayout.ContainersVsFloor:
                    if (scan.ContainerItems.Count > 0)
                    {
                        sb.AppendLine();
                        sb.AppendLine("== Containers ==");
                        AppendItemDictionary(sb, scan.ContainerItems, settings.GroupByCategory);
                    }
                    if (scan.LooseItems.Count > 0)
                    {
                        sb.AppendLine();
                        sb.AppendLine("== Placed / Floor ==");
                        AppendItemDictionary(sb, scan.LooseItems, settings.GroupByCategory);
                    }
                    break;

                case ListingLayout.ByContainer:
                    foreach (ContainerGroup group in scan.ByContainer)
                    {
                        sb.AppendLine();
                        sb.AppendLine($"== {group.Title} ==");
                        AppendItemDictionary(sb, group.Items, settings.GroupByCategory);
                    }
                    if (scan.LooseItems.Count > 0)
                    {
                        sb.AppendLine();
                        sb.AppendLine("== Placed / Floor ==");
                        AppendItemDictionary(sb, scan.LooseItems, settings.GroupByCategory);
                    }
                    break;
            }
        }

        sb.Append(BuildEndMarker(baseRecord.Name));
        return sb.ToString();
    }

    private static void AppendItemDictionary(
        StringBuilder sb,
        Dictionary<string, AggregatedItem> items,
        bool groupByCategory)
    {
        if (!groupByCategory)
        {
            foreach (AggregatedItem item in items.Values.OrderBy(i => i.Name, StringComparer.OrdinalIgnoreCase))
                sb.AppendLine(item.FormatLine());
            return;
        }

        foreach (GearType category in CategoryOrder)
        {
            var group = items.Values
                .Where(i => NormalizeCategory(i.Category) == category)
                .OrderBy(i => i.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (group.Count == 0)
                continue;

            sb.AppendLine($"[{GetCategoryLabel(category)}]");
            foreach (AggregatedItem item in group)
                sb.AppendLine(item.FormatLine());
        }
    }

    private static GearType NormalizeCategory(GearType type) => type switch
    {
        GearType.Food => GearType.Food,
        GearType.Clothing => GearType.Clothing,
        GearType.Material => GearType.Material,
        GearType.Tool => GearType.Tool,
        GearType.FirstAid => GearType.FirstAid,
        GearType.Firestarting => GearType.Firestarting,
        _ => GearType.Other,
    };

    private static string GetCategoryLabel(GearType category) => category switch
    {
        GearType.Tool => "Tools",
        GearType.Firestarting => "Firestarting",
        GearType.FirstAid => "First Aid",
        GearType.Food => "Food & Water",
        GearType.Clothing => "Clothing",
        GearType.Material => "Materials",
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
