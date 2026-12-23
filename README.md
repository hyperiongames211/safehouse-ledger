# Safehouse Ledger

**Safehouse Ledger** is a MelonLoader mod for **The Long Dark** that automatically catalogs every base you set up across Great Bear Island and writes a live, itemised inventory directly into your in-game **Journal → General Notes**.

Whether you stash gear in lockers, drawers, safes, rock caches, or travois—or arrange stacks of tools, firewood, food, and water on floors and shelves—**Safehouse Ledger** tracks it all per region and updates automatically whenever you add, remove, move, or consume items.

It also includes an optional **Container Peek** overlay for registered bases: hover your crosshair over any non-empty drawer, storage locker, cabinet, or **Meat Curing Box** to see a compact dark translucent summary of its contents, weights, and condition `%` without opening it—while empty storage keeps the default game overlay.

---

## Screenshots

### 1. Register & Name Any Base In-Game
Press **`F4`** inside a safehouse (or near an outdoor camp) to open the native naming prompt pre-filled with the detected location:

![Naming a base inside Quonset Garage](docs/screenshots/name-base-prompt.jpg)

### 2. Automatic Itemised Inventory in Journal → General Notes
Your base's name, region/location, day updated, summary totals, and categorized item list are written cleanly into your Journal's **General Notes**:

![Itemised base inventory in Journal Notes](docs/screenshots/journal-notes-ledger.jpg)

### 3. Optional Container Peek Overlay (Registered Bases Only)
When inside a registered base, hovering your crosshair over a non-empty file cabinet drawer, locker, or Meat Curing Box shows a dark translucent panel with item counts, total weight, and condition `%` (low-condition items highlighted in amber, water in cyan, ruined in red, cured in green). Empty containers keep the default game overlay.

![Container Peek overlay on a File Cabinet drawer](docs/screenshots/container-peek-file-cabinet.jpg)

![Container Peek overlay on a Storage Locker](docs/screenshots/container-peek-locker.jpg)

### 4. Customizable in Mod Settings
Configure keybinds (`F4` / `F3`), auto-update behavior, layout, sorting, formatting style, ruined item handling, and Container Peek options in **Options → Mod Settings → Safehouse Ledger**:

![Safehouse Ledger Mod Settings](docs/screenshots/mod-settings.jpg)

![Container Peek Mod Settings](docs/screenshots/container-peek-settings.jpg)

---

## Features

- **Containers + Placed / Floor Items**: Scans both searched containers (lockers, cabinets, drawers, fridges, safes, rock caches, travois) and loose/placed gear on floors, tables, and shelves.
- **Live Automatic Updates**: Whenever you pick up, drop, place, store, take, craft, repair, or consume items at a registered base—or close a container, open your Journal, save, or exit the building—your Notes section refreshes automatically.
- **Smart Survival Categories**: Automatically organizes items into `[Weapons & Ammo]`, `[Tools & Repair]`, `[Cooking & Lighting]`, `[Firestarting & Fuel]`, `[Water & Drinks]`, `[Food]`, `[First Aid]`, `[Clothing]`, `[Hides, Gut & Materials]`, `[Other]`, and `[Ruined]`.
- **Summary Header**: Displays total **Water (L)**, **Fuel (L)**, **Food (kcal)**, item count, and **Weight (kg)** at the top of every base's ledger.
- **Ruined Section & Variant Merging**: Separates ruined items into `[Ruined]` at the bottom (or hides/keeps them inline) and merges dynamic fuel/variant suffixes (e.g. Storm Lanterns at 0%/10%/99% fuel) into a single clean line.
- **Sorting & Formatting Options**: Sort by Alphabetical, Quantity (High → Low), or Weight (Heavy → Light), and format lines as Quantity-First (`3x Hacksaw`), Standard (`- Hacksaw x3`), or Compact (comma-separated per category).
- **Multi-Region & Safe for Manual Notes**: Each base is stored inside its own `=== [Base: ...] ===` block, preserving your personal notes and every other region's bases.
- **Optional Container Peek Overlay (Bases Only)**: Inside registered bases, displays a dark translucent contents panel near the crosshair when hovering over non-empty drawers, storage lockers, cabinets, and **Meat Curing Boxes** (including salt levels and curing progress). Can be enabled/disabled or bound to a toggle key in Mod Settings; empty storage keeps the default game overlay.
- **No Unsearched Loot Spoilers**: Unopened/unpopulated containers are skipped by default until you search them.
- **Per-Save Isolation**: Base registrations are stored per save slot (`UserData/SafehouseLedger/bases.json`), so separate survival runs stay cleanly separated.
- **Long-Notes Support**: Automatically expands the Journal Notes field limit so multi-region inventories are never truncated.

---

## How to Use In-Game

### 1. Register a Base
1. Walk inside a building you use as a base (for example, **Quonset Garage** in **Coastal Highway** or **Camp Office** in **Mystery Lake**), or stand at the center of an outdoor camp/rock cache.
2. Press **`F4`** (default keybind).
3. A **Name This Base** dialog appears pre-filled with the current location name. Keep the suggested name or type a custom name (e.g., `Coastal Main Base`), then confirm.
4. Safehouse Ledger immediately scans the base and writes its section into **Journal → General Notes**.

### 2. Automatic Syncing as You Play
Once a base is registered:
- **Adding or dropping items**: Placing gear on the floor, putting items into lockers, or building a stockpile updates that base's ledger automatically after a short debounce (`0.5s` by default).
- **Taking, using, or moving items elsewhere**: Removing items from containers/floors, eating/consuming supplies, or carrying loot to another region removes those items from the source base's note. When you drop or store them at another registered base, they appear in that base's note.
- **Renaming a base**: Press **`F4`** again inside an already-registered base to rename it—the old block in Notes is cleanly replaced with the new name.

### 3. Remove a Base from Your Notes
- Stand inside (or near) a registered base and press **`F3`** (default keybind) to stop tracking it and remove its `=== [Base: ...] ===` block from your Journal Notes.

### 4. Indoor vs. Outdoor Bases
- **Indoor scenes** (e.g., Quonset Garage, Camp Office, Trapper's Homestead): Scans the entire interior automatically.
- **Outdoor bases** (e.g., Mountaineer's Hut, outdoor rock caches, camp sites): Scans within a configurable radius (**35 m** by default) around the anchor point where you pressed `F4`.

---

## Mod Settings (`Options → Mod Settings → Safehouse Ledger`)

| Setting | Default | Description |
| --- | --- | --- |
| **Register / Update Base Key** | `F4` | Register, rename, or manually sync the base at your current location. |
| **Remove Base Key** | `F3` | Unregister the current base and remove its block from Notes. |
| **Prompt for Custom Base Name** | `On` | Shows the rename popup when pressing `F4`. Turn off to register immediately with the auto-detected name. |
| **Auto-Update Active Base** | `On` | Automatically refreshes the active base's Notes whenever items change. |
| **Auto-Update Debounce (Seconds)** | `0.5` | Delay after item changes before rewriting Notes (reduces churn during bulk transfers). |
| **Show HUD Toast on Manual Update** | `On` | Displays a HUD message when registering, renaming, or removing a base. |
| **Itemised Layout** | `Combined` | Choose `Combined` (single list), `Containers vs Floor` (two sections), or `By Container` (each locker/container listed separately + floor items). |
| **Group Items by Category** | `On` | Groups items into survival categories (`Weapons & Ammo`, `Tools & Repair`, `Cooking & Lighting`, etc.). |
| **Sort Items By** | `Alphabetical` | Sort within categories by `Alphabetical`, `Quantity (High to Low)`, or `Weight (Heavy to Light)`. |
| **Line Formatting Style** | `Quantity First` | Format lines as `Quantity First (3x Item)`, `Standard (- Item x3)`, or `Compact (Comma-Separated)`. |
| **Ruined Items** | `Separate [Ruined] Section` | Place ruined items in a `[Ruined]` section at the bottom, keep inline, or hide them. |
| **Show Base Summary Header** | `On` | Shows total Water (L), Fuel (L), Food (kcal), and Weight (kg) at the top of each base's ledger. |
| **Merge Fuel / Variant Suffixes** | `On` | Merges items with dynamic suffixes (e.g. Storm Lantern fuel %) into one line. |
| **Include Loose / Floor Items** | `On` | Scans items placed or dropped outside containers. |
| **Include Containers** | `On` | Scans lockers, drawers, cabinets, safes, rock caches, travois, etc. |
| **Include Unsearched Containers** | `Off` | When off, unopened containers are skipped so unsearched loot is not spoiled. |
| **Include Corpses** | `Off` | Include searched corpse containers if you use them for storage. |
| **Show Item Condition %** | `Range (45%-95%)` | Show `[84%]` or `[45%-95%]` range, `Average (73%)`, or `Off`. |
| **Outdoor Base Scan Radius (Meters)** | `35` | Scan radius around an outdoor base's anchor position. |

#### Container Peek (Registered Bases Only)

| Setting | Default | Description |
| --- | --- | --- |
| **Enable Container Peek Overlay** | `On` | Shows a dark translucent contents panel near the crosshair for non-empty storage inside registered bases. Empty storage keeps the default overlay. |
| **Toggle Container Peek Key** | `None` | Optional hotkey to toggle the overlay on or off during gameplay. |
| **Include Meat Curing Boxes** | `On` | Shows contents, salt level, and curing progress on Meat Curing Boxes inside registered bases. |
| **Hide Default Hover Text** | `Off` | Hides the game's duplicate hover text while the Container Peek panel is shown (never hides for empty/hidden storage). |
| **Panel Position** | `Right of Crosshair` | Anchor relative to the crosshair (`Right of Crosshair`, `Below Crosshair`, or `Left of Crosshair`). |
| **Horizontal / Vertical Offset** | `110` / `0` | Fine-tune panel offset in pixels (scaled automatically from 1080p). |
| **Panel Width / Font Size** | `310` / `14` | Adjust panel width and text size (scaled automatically from 1080p). |
| **Background Opacity** | `0.80` | Adjust darkness/opacity of the panel background. |
| **Max Visible Items** | `12` | Maximum rows shown before summarizing extras as `+N more`. |
| **Show Container Header / Total Weight** | `On` / `On` | Toggle the container title row and combined weight display. |
| **Color-Code Items** | `On` | Tint water cyan, low-condition (`<40%`) amber, ruined red, cured soft green, and salt icy blue-white. |
| **Show Unsearched / Locked / Corpses** | `Off` / `Off` / `Off` | Spoiler toggles for unopened containers, locked containers, and searched corpses inside registered bases. |

Container Peek also reuses your existing **Show Item Condition %**, **Merge Fuel / Variant Suffixes**, **Sort Items By**, and **Ruined Items** settings.

---

## Requirements & Installation

### Requirements
- **The Long Dark** (IL2CPP / `net6` build)
- **MelonLoader** `v0.7.x`
- **ModSettings** (`Mods/ModSettings.dll`)

### Install
1. Download `SafehouseLedger.dll` from [Releases](../../releases) (or build from source below).
2. Copy `SafehouseLedger.dll` into `<TheLongDark>/Mods/SafehouseLedger.dll`.
3. Launch the game.

---

## Building from Source

Requires the **.NET 6 or .NET 8 SDK** (targets `net6.0`) and a local *The Long Dark* installation with MelonLoader `Il2CppAssemblies` generated (launch the game once with MelonLoader installed).

```powershell
dotnet build -c Release
```

If your game is installed in a non-default folder, pass `TldDir`:

```powershell
dotnet build -c Release -p:TldDir="D:\SteamLibrary\steamapps\common\TheLongDark"
```

The compiled DLL is output to `bin/Release/SafehouseLedger.dll`.
