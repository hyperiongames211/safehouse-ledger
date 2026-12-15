using ModSettings;
using UnityEngine;

namespace SafehouseLedger;

internal enum ListingLayout
{
    Combined = 0,
    ContainersVsFloor = 1,
    ByContainer = 2,
}

internal sealed class Settings : JsonModSettings
{
    public static readonly Settings Instance = new();

    [Section("Controls")]
    [Name("Register / Update Base Key")]
    [Description("Press this key inside a base (or near an outdoor base) to register, rename, and sync it to your Journal Notes.")]
    public KeyCode RegisterBaseKey = KeyCode.F8;

    [Name("Remove Base Key")]
    [Description("Press this key at a registered base to stop tracking it and remove its section from your Journal Notes.")]
    public KeyCode RemoveBaseKey = KeyCode.F9;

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

    [Section("Scanning & Formatting")]
    [Name("Itemised Layout")]
    [Description("Combined: totals every item across floor and containers. Containers vs Floor: two sections. By Container: lists each container separately plus floor items.")]
    [Choice("Combined", "Containers vs Floor", "By Container")]
    public ListingLayout Layout = ListingLayout.Combined;

    [Name("Group Items by Category")]
    [Description("Group items under Food & Water, Tools, Firestarting, First Aid, Clothing, Materials, and Other.")]
    public bool GroupByCategory = true;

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

    [Name("Show Item Condition")]
    [Description("Show average condition % for durable items (e.g. tools, clothing, food) when scanning.")]
    public bool ShowCondition = false;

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
