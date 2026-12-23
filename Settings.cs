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

internal enum PeekPanelAnchor
{
    RightOfCrosshair = 0,
    BelowCrosshair = 1,
    LeftOfCrosshair = 2,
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

    [Section("Container Peek (Registered Bases Only)")]
    [Name("Enable Container Peek Overlay")]
    [Description("When inside a registered base, show a dark translucent contents panel near the crosshair for non-empty drawers, lockers, storage containers, and meat curing boxes. Empty storage keeps the default overlay.")]
    public bool EnableContainerPeek = true;

    [Name("Toggle Container Peek Key")]
    [Description("Optional hotkey to toggle the Container Peek overlay on or off during gameplay. Set to None to disable.")]
    public KeyCode ContainerPeekToggleKey = KeyCode.None;

    [Name("Include Meat Curing Boxes")]
    [Description("Show contents, salt level, and curing progress when hovering over a non-empty Meat Curing Box inside a registered base.")]
    public bool PeekIncludeCuringBoxes = true;

    [Name("Hide Default Hover Text")]
    [Description("When the Container Peek panel is shown for non-empty storage, hide the game's duplicate hover text. Empty and hidden storage always keep the default overlay.")]
    public bool PeekHideNativePrompt = false;

    [Name("Panel Position")]
    [Description("Where to anchor the overlay relative to the crosshair.")]
    [Choice("Right of Crosshair", "Below Crosshair", "Left of Crosshair")]
    public PeekPanelAnchor PeekAnchor = PeekPanelAnchor.RightOfCrosshair;

    [Name("Horizontal Offset (px @ 1080p)")]
    [Description("Horizontal offset from the crosshair (scaled automatically to your screen resolution).")]
    [Slider(-200f, 300f, 100)]
    public float PeekOffsetX = 110f;

    [Name("Vertical Offset (px @ 1080p)")]
    [Description("Vertical offset from the crosshair (scaled automatically to your screen resolution).")]
    [Slider(-200f, 300f, 100)]
    public float PeekOffsetY = 0f;

    [Name("Panel Width (px @ 1080p)")]
    [Description("Width of the translucent contents panel.")]
    [Slider(220f, 480f, 52)]
    public float PeekPanelWidth = 310f;

    [Name("Font Size (px @ 1080p)")]
    [Description("Text size inside the overlay panel.")]
    [Slider(11, 22)]
    public int PeekFontSize = 14;

    [Name("Background Opacity")]
    [Description("How dark/opaque the panel background is.")]
    [Slider(0.40f, 0.96f, 28)]
    public float PeekBackgroundOpacity = 0.80f;

    [Name("Max Visible Items")]
    [Description("Maximum number of rows shown before displaying a '+N more' summary line.")]
    [Slider(3, 30)]
    public int PeekMaxVisibleItems = 12;

    [Name("Show Container Header")]
    [Description("Show the container name and item/weight summary at the top of the panel.")]
    public bool PeekShowHeader = true;

    [Name("Show Total Weight")]
    [Description("Show combined item weight in the container header.")]
    public bool PeekShowTotalWeight = true;

    [Name("Color-Code Items")]
    [Description("Tint water cyan, low-condition items (<40%) amber, ruined items muted red, cured items soft green, and salt icy blue-white.")]
    public bool PeekColorCodeItems = true;

    [Name("Show Unsearched Containers")]
    [Description("Disabled by default so unopened loot in a base is not spoiled.")]
    public bool PeekIncludeUnsearched = false;

    [Name("Show Locked Containers")]
    [Description("Disabled by default so locked containers keep their normal prompt until unlocked.")]
    public bool PeekIncludeLocked = false;

    [Name("Include Corpses")]
    [Description("Also show the overlay for searched corpse containers inside a registered base.")]
    public bool PeekIncludeCorpses = false;

    public static void Initialize()
    {
        Instance.AddToModSettings("Safehouse Ledger");
    }

    protected override void OnConfirm()
    {
        base.OnConfirm();
        SafehouseLedgerMod.MarkPeekDirty();
        SafehouseLedgerMod.RequestActiveBaseRefresh(immediate: true);
    }
}
