# Dude Wheres My Boat — Proposed Improvements

**An unofficial proposed update to [DFG's original DudeWheresMyBoat mod](https://thunderstore.io/c/valheim/p/DFG/DudeWheresMyBoat/), prepared for possible integration into the main mod.** These changes have not been merged upstream or released by DFG.

Dude Wheres My Boat helps you find your boats and carts by marking their locations on the map and following them as they move. This repository contains a testable build of the proposed additions below.

**Version 1.2.2 · Author: Swiftfingers**

Original mod and design: **DFG**. Proposed additions and this test build: **Swiftfingers**.

## Proposed improvements

- **More tracked vehicles:** add the drakkar, battering ram and catapult alongside the original boats and carts. Siege-engine tracking has its own setting.
- **Eight distinct vehicle icons:** optional built-in artwork for raft, karve, longship, drakkar, Harpoon Longboat, cart, battering ram and catapult. Simplified silhouettes help distinguish them at map scale. Turn custom icons off to use native artwork.
- **Preset and custom colors:** choose White, Gold, Blue, Green, Red or Purple, or enter a custom `#RRGGBB` / `#RRGGBBAA` value. Give individual vehicle types their own color overrides, or let them inherit the global color.
- **One map control for everything:** a **“Dude, where's my boat?”** checkbox shows or hides all tracked items, synchronized with the master Enabled setting. Its text, visibility and position are configurable. It uses the native grey Cartography Table indicator and translucent row background, with native-size text and spacing alongside controls such as Portal Lines.
- **Cartography-table protection:** keep generated vehicle pins local and reassert their unsaved state before recording the table. User-created markers are unaffected; existing recorded pins are not deleted.
- **Cleaner configuration:** group tracking, global icon/color settings, the map control and per-vehicle colors. Place Track siege engines directly below Track carts. Preserve existing settings during migration and remove the old icon-file fields.
- **Predictable pin cleanup:** clear this mod's pins when tracking is disabled, remove missing vehicles and restore tracking when re-enabled without changing category preferences.
- **Current-game icon compatibility:** use per-pin artwork with a valid built-in pin type, avoiding out-of-range custom pin IDs and icon-registry collisions.

## Original mod features

The published DFG mod provides the foundation:

- Automatic map and minimap markers for ships and cargo carts.
- Live position updates as vehicles move.
- Tracking for rafts, karves, longships and carts, plus the Harpoon Longboat when a mod providing it is installed.
- Vehicle positions read from Valheim's ZDO tracking data.
- Configurable master enable, ship tracking, cart tracking and refresh interval.

See [the original mod's description and download](https://thunderstore.io/c/valheim/p/DFG/DudeWheresMyBoat/) for DFG's published version.

## Try the proposed build

Requires **BepInEx** and **Jotunn**. This is a client-side mod; no server installation is required.

1. Download [DudeWheresMyBoat 1.2.2](https://github.com/jps60/dudewheresmyboat/releases/tag/v1.2.2).
2. Disable DFG's original package and the obsolete BoatPins companion. Keep only one enabled DudeWheresMyBoat copy.
3. Import the release ZIP as a local mod in r2modman, then restart Valheim.
4. Press **F1 → DudeWheresMyBoat** with Configuration Manager installed, or edit `BepInEx/config/com.dfg.dudewheresmyboat.cfg` while the game is closed.

The original plugin ID and configuration file remain in use. The Harpoon Longboat requires a separate mod supplying that vehicle.

## Configuration at a glance

| Section | Settings |
| --- | --- |
| General | Enabled, Track ships, Track carts, Track siege engines, Update interval |
| Icons | Use custom icons, Color preset, Custom hex color |
| Map toggle | Show map toggle, Map toggle text, Map toggle offset |
| Color overrides | Optional hex color for each of the eight vehicle types |

White preserves the artwork. The final two digits in an eight-digit hex value control opacity. Blank or invalid per-type overrides inherit the global color. Artwork is embedded; there are no icon-file paths to configure.

## Upstream review and development

The proposed integration preserves the original tracking coroutine and method flow, with new settings, artwork and map UI in separate helpers. [The upstream proposal](publishing/upstream-pr.md) documents the integration points and validation coverage. The author's source repository and PR destination still need to be confirmed; no upstream PR has been submitted.

Build with .NET 8 SDK and PowerShell:

```powershell
./scripts/build.ps1 -ManagedDirectory 'path/to/Valheim/valheim_Data/Managed'
```

The checked build runs color/layout, package and profile-installation checks. Runtime probes use private saves/plugins and muted audio and must not run alongside a normal Valheim instance. The latest grey-control/background styling still needs visual confirmation in game.

Original Valheim-inspired artwork and its generation prompts are included in this repository. See [UPSTREAM.txt](UPSTREAM.txt) for attribution and provenance.
