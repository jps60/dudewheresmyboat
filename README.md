# Boat Pins

**Version 1.0.0 · Author: Swiftfingers**

A client-side companion for DFG's DudeWheresMyBoat 1.0.0. Adds distinct, simplified map icons for raft, karve, longship, drakkar, Harpoon Longboat, cart, battering ram and catapult. Vehicle pins stay local and are excluded from cartography-table recordings.

Install BepInEx, Jotunn and [DudeWheresMyBoat](https://thunderstore.io/c/valheim/p/DFG/DudeWheresMyBoat/) first. Import `BoatPins-1.0.0.zip` as a local mod in r2modman. Restart Valheim. This companion runs on your client; it does not require installation on the server.

## Settings

Open F1 with BepInEx Configuration Manager installed, then find **Boat Pins**. Without Configuration Manager, close the game and edit `BepInEx/config/com.swiftfingers.boatpins.cfg`.

- **UseCustomIcons**: switch between the included custom artwork and the original tracker's icons. Defaults to on.
- **ColorPreset**: White, Gold, Blue, Green, Red, Purple, or Custom.
- **CustomColor**: choose Custom above and enter `#RRGGBB`, such as `#35A7FF`. Optional `#RRGGBBAA` includes opacity (`FF` opaque, `00` invisible). Invalid input falls back to white.
- Each vehicle's **ColorOverride** accepts the same hex formats; leave blank to inherit the global color. Invalid overrides inherit the global color.
- Each vehicle's **IconFile** points to a separate PNG. Relative paths start beside BoatPins.dll. Missing/invalid files fall back to embedded artwork. PNGs must be at most 2048×2048 and 4 MiB. Restart the game after editing a PNG on disk, or toggle UseCustomIcons off and on to reload.
- **TrackSiegeEngines**: track battering rams and catapults. Drakkars follow the original mod's TrackShips setting. Boats and carts retain the original mod's tracking controls and interval.

Changes in F1 take effect immediately; new tracking settings take effect on the next tracker refresh. Colors apply to both icon styles. White preserves the artwork. Very dark colors or low opacity may be hard to see.

Cartography protection targets only the original tracker's own live pin references. It does not delete existing recorded pins or affect user-created map markers. The original tracker already requests unsaved pins; this companion reasserts that flag during updates and immediately before table export.

The Harpoon Longboat icon is included, but its vehicle appears only if a mod providing `piece_harpoonlongboat` is installed. All artwork is original Valheim-inspired art generated using image_gen; exact prompts are in `prompts.json`. Individual 128px PNGs are included next to the DLL and embedded as fallbacks.

## Build

Requires .NET 8 SDK, PowerShell and an installed copy of Valheim. Run `scripts/build.ps1 -ManagedDirectory 'path/to/Valheim/valheim_Data/Managed'`. This restores locked dependencies, builds the plugin, runs color checks and validates the ZIP. Use `-Dotnet` to select a private SDK. No game or dependency DLLs are distributed.

Source and releases: https://github.com/jps60/boat-pins

## Validation

Validated against installed Valheim 1.0.21 with DudeWheresMyBoat 1.0.0 and Jotunn 2.30.3. Checks cover strict hex/alpha parsing, package contents, all game/Unity member references, Harmony hook installation, all eight decoded icons, seven native prefab names, custom-icon switching, original UI sprite restoration, per-type color inheritance, missing-file fallback, and tracker-only cartography exclusion. Runtime checks use a muted private startup probe; full multiplayer and live sailing/siege gameplay have not been tested.
