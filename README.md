# Dude Wheres My Boat

**Version 1.2.2 · Author: Swiftfingers**

Automatically track ships and carts on the map. Original mod by [DFG](https://thunderstore.io/c/valheim/p/DFG/DudeWheresMyBoat/); this maintained build adds optional vehicle artwork, colors, siege-engine tracking and a map checkbox while preserving the original tracking coroutine and method flow.

Tracks raft, karve, longship, drakkar, Harpoon Longboat, cart, battering ram and catapult. Moving pins follow their vehicles and are removed when vehicles disappear or tracking is disabled. Pins are local-only and excluded from cartography-table recordings. Existing recorded pins are not deleted.

## Map checkbox

The large map has one **Dude, where's my boat?** checkbox with the native Cartography Table grey indicator and translucent row background, above the native map controls, sharing the column with Portal Lines when installed. It controls **Enabled** for all tracked types. Switching it off clears only this mod's pins; switching it on restores tracking. Individual ship/cart/siege preferences remain unchanged.

In Configuration Manager you can hide this checkbox, change its text, or adjust its position relative to the automatic placement.

## Configuration

Press F1 with BepInEx Configuration Manager installed and select DudeWheresMyBoat. Without Configuration Manager, edit `BepInEx/config/com.dfg.dudewheresmyboat.cfg` while the game is closed.

1. **General:** Enabled, Track ships, Track carts, **Track siege engines**, Update interval. Siege engines appear immediately below carts. The interval controls vehicle discovery; existing pin positions update every frame.
2. **Icons:** Use custom icons, Color preset, Custom hex color. Presets are White, Gold, Blue, Green, Red, Purple and Custom. Select Custom for `#RRGGBB` or `#RRGGBBAA`, including opacity. White preserves the artwork; invalid hex falls back to white.
3. **Map toggle:** Show map toggle, Map toggle text, Map toggle offset. Default text: `Dude, where's my boat?`. Positive X moves right; positive Y moves up.
4. **Color overrides:** one optional hex field for each vehicle type. Blank or invalid values inherit the global color.

Artwork is built in. There are no icon-file configuration fields. Existing colors and siege settings migrate automatically to the organized sections; retired file-path entries are removed. Changes in F1 apply while playing. Colors apply to native artwork too when custom icons are off.

The Harpoon Longboat appears only if another mod supplies `piece_harpoonlongboat`.

## Installation

Requires BepInEx and Jotunn. Import `DudeWheresMyBoat-1.2.2.zip` as a local mod in r2modman and restart Valheim. Keep only one enabled copy of DudeWheresMyBoat; disable DFG's original package and the obsolete BoatPins companion when installing this maintained build. No server installation is required.

The local installer `scripts/install-r2modman.ps1 -ProfilePath 'path/to/profile'` backs up and disables those older copies, preserves existing tracking settings and installs the checked package. It never stops a running game. The original plugin GUID and configuration file remain in use.

## Development

The tracking implementation retains `TrackRoutine`, `UpdateVehicleList`, `CollectPrefabZDOs`, `Update`, `RegisterCustomPins`, `GetPinType` and `GetZDOName`. New settings, artwork and map UI live in separate helpers. [The upstream proposal](publishing/upstream-pr.md) records the limited integration points and the remaining need for the author's real source repository; this is not a fabricated upstream merge base.

Build with .NET 8 SDK and PowerShell: `scripts/build.ps1 -ManagedDirectory 'path/to/Valheim/valheim_Data/Managed'`, with optional `-Dotnet` for a private SDK. It runs color/package/install checks. No game or dependency DLLs are distributed. A private Unity probe covers settings migration, map-checkbox behavior and vehicle tracking; run it only when no normal Valheim instance is running. It mutes the private listener, uses private saves/plugins, and preserves normal graphics/audio settings.

The previous 1.1.0 icons, colors and cartography behavior passed the user's live gameplay test. The 1.2.0 map control loaded in the user's game; 1.2.1 corrects its font size and row spacing. The user confirmed the 1.2.1 layout looks good. Version 1.2.2 switches to the grey native control and complete row background; visual confirmation of that styling follows restart. The user's current game is never interrupted to run a probe.

Source: https://github.com/jps60/dudewheresmyboat
