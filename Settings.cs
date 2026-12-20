using ModSettings;
using UnityEngine;

namespace SafehouseLedger;

internal enum ListingLayout
{
    Combined = 0,
    ContainersVsFloor = 1,
    ByContainer = 2,
}

internal enum ItemSortMode
{
    Alphabetical = 0,
    QuantityDescending = 1,
    WeightDescending = 2,
}

internal enum ItemLineStyle
{
    QuantityFirst = 0,
    Standard = 1,
    Compact = 2,
}

internal enum RuinedHandling
{
    SeparateSection = 0,
    KeepInline = 1,
    Hide = 2,
}

internal enum ConditionDisplayMode
{
    Range = 0,
    Average = 1,
    Off = 2,
}

internal sealed class Settings : JsonModSettings
{
    public static readonly Settings Instance = new();

    [Section("Controls")]
    [Name("Register / Update Base Key")]
    [Description("Press this key inside a base (or near an outdoor base) to register, rename, and sync it to your Journal Notes.")]
    public KeyCode RegisterBaseKey = KeyCode.F4;

    [Name("Remove Base Key")]
    [Description("Press this key at a registered base to stop tracking it and remove its section from your Journal Notes.")]
    public KeyCode RemoveBaseKey = KeyCode.F3;

    [Name("Prompt for Custom Base Name")]
    [Description("If enabled, pressing the Register Base key opens a rename popup pre-filled with the location name. If disabled, it registers immediately using the auto-detected name.")]
    public bool PromptForBaseName = true;

    [Section("Automatic Updates")]
    [Name("Auto-Update Active Base")]
    [Description("Automatically refresh the current base's Notes section whenever you pick up, drop, move, store, or use items.")]
    public bool AutoUpdate = true;

    [Name("Auto-Update Debounce (Seconds)")]
    [Description("Wait briefly after item changes before rewriting Notes, reducing redundant updates during bulk transfers.")]
    [Slider(0.1f, 3.0f, 30)]
    public float AutoUpdateDelaySeconds = 0.5f;

    [Name("Show HUD Toast on Manual Update")]
    [Description("Show a brief HUD message when you manually register, rename, or remove a base.")]
    public bool ShowHudNotifications = true;

    [Section("Organization & Formatting")]
    [Name("Itemised Layout")]
    [Description("Combined: totals every item across floor and containers. Containers vs Floor: two sections. By Container: lists each container separately plus floor items.")]
    [Choice("Combined", "Containers vs Floor", "By Container")]
    public ListingLayout Layout = ListingLayout.Combined;

    [Name("Group Items by Category")]
    [Description("Group items into Weapons & Ammo, Tools & Repair, Cooking & Lighting, Firestarting & Fuel, Water & Drinks, Food, First Aid, Clothing, Hides & Materials, and Other.")]
    public bool GroupByCategory = true;

    [Name("Sort Items By")]
    [Description("Order items within each category alphabetically, by highest quantity first, or by heaviest total weight first.")]
    [Choice("Alphabetical", "Quantity (High to Low)", "Weight (Heavy to Light)")]
    public ItemSortMode SortMode = ItemSortMode.Alphabetical;

    [Name("Line Formatting Style")]
    [Description("Quantity First (3x Item), Standard (- Item x3), or Compact (comma-separated per category).")]
    [Choice("Quantity First (3x Item)", "Standard (- Item x3)", "Compact (Comma-Separated)")]
    public ItemLineStyle LineStyle = ItemLineStyle.QuantityFirst;

    [Name("Ruined Items")]
    [Description("Place ruined items in a separate [Ruined] section at the bottom, keep them in normal categories, or hide them.")]
    [Choice("Separate [Ruined] Section", "Keep in Categories", "Hide Ruined Items")]
    public RuinedHandling RuinedItems = RuinedHandling.SeparateSection;

    [Name("Show Base Summary Header")]
    [Description("Display total Water (L), Fuel (L), Food (kcal), and Weight (kg) at the top of each base's ledger.")]
    public bool ShowSummaryHeader = true;

    [Name("Merge Fuel / Variant Suffixes")]
    [Description("Combine items with dynamic suffixes (e.g. Storm Lantern 0%/10%/99% Fuel) into one line instead of splitting them.")]
    public bool MergeVariants = true;

    [Name("Show Item Condition %")]
    [Description("Range: shows [84%] or [45%-95%] when stacked items differ. Average: shows [73%]. Off: hides condition %.")]
    [Choice("Range (45%-95%)", "Average (73%)", "Off")]
    public ConditionDisplayMode ConditionDisplay = ConditionDisplayMode.Range;

    [Section("Scanning Scope")]
    [Name("Include Loose / Floor Items")]
    [Description("Scan items placed or dropped on floors, shelves, tables, etc.")]
    public bool IncludeLooseItems = true;

    [Name("Include Containers")]
    [Description("Scan lockers, cabinets, drawers, safes, rock caches, travois, etc.")]
    public bool IncludeContainers = true;

    [Name("Include Unsearched Containers")]
    [Description("If disabled (recommended), unopened containers are skipped so unsearched loot is not spoiled.")]
    public bool IncludeUnsearchedContainers = false;

    [Name("Include Corpses")]
    [Description("Include searched corpse containers if you store items in them.")]
    public bool IncludeCorpses = false;

    [Name("Outdoor Base Scan Radius (Meters)")]
    [Description("Radius around an outdoor base's anchor point to scan for containers and loose items.")]
    [Slider(10f, 100f, 19)]
    public float OutdoorScanRadius = 35f;

    public static void Initialize()
    {
        Instance.AddToModSettings("Safehouse Ledger");
    }

    protected override void OnConfirm()
    {
        base.OnConfirm();
        SafehouseLedgerMod.RequestActiveBaseRefresh(immediate: true);
    }
}
