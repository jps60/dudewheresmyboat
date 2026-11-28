# DudeWheresMyBoat — Swiftfingers fork

**Version 1.1.0 · Author: Swiftfingers**

A standalone maintained variant of [DFG's DudeWheresMyBoat](https://thunderstore.io/c/valheim/p/DFG/DudeWheresMyBoat/). This is the replacement mod itself, with vehicle tracking, optional custom artwork and hex colors built into one DLL. It does not depend on DFG's DLL or the earlier BoatPins companion. Original mod design by DFG; see UPSTREAM.txt for provenance.

Tracks raft, karve, longship, drakkar, Harpoon Longboat, cart, battering ram and catapult. Pin positions follow moving vehicles; disabled categories and destroyed vehicles lose their pins. All generated pins are local-only and excluded from cartography-table recordings.

## Install or upgrade

Keep BepInEx and Jotunn enabled. **Disable DFG-DudeWheresMyBoat and Swiftfingers-BoatPins before importing `DudeWheresMyBoat-1.1.0.zip` as a local mod in r2modman.** Restart Valheim. This is a client-side mod; no server installation is required.

The fork retains the original plugin GUID and `BepInEx/config/com.dfg.dudewheresmyboat.cfg`. Existing **Enabled**, **TrackShips**, **TrackCarts**, and **UpdateInterval** values remain in use. Do not run the fork and original simultaneously.

For an existing local profile, `scripts/install-r2modman.ps1 -ProfilePath 'path/to/profile'` installs the checked build, backs up/disables the original and companion, and migrates missing icon/color settings from the companion's configuration. Existing original settings take priority. It preserves the fork's enabled/disabled state on subsequent updates and never stops a running game.

## Settings

Press **F1** with BepInEx Configuration Manager installed and select **DudeWheresMyBoat**. Changes take effect while playing. Without Configuration Manager, edit the original configuration file while the game is closed.

- **Enabled**, **TrackShips**, **TrackCarts**, **UpdateInterval**: original tracking controls. The interval controls vehicle discovery; existing pin positions update every frame.
- **UseCustomIcons**: enable the eight simplified icons, or disable them to use native ship/cart artwork. Defaults to on.
- **ColorPreset**: White, Gold, Blue, Green, Red, Purple, or Custom.
- **CustomColor**: choose Custom above and enter `#RRGGBB`, such as `#35A7FF`, or `#RRGGBBAA` with opacity. Invalid values fall back to white.
- Each vehicle's **ColorOverride** accepts the same hex formats; blank or invalid values inherit the global color.
- Each vehicle's **IconFile** points to a separate PNG relative to DudeWheresMyBoat.dll, or an absolute path. Missing/invalid files use embedded artwork. PNGs must be at most 2048×2048 and 4 MiB. Toggle custom icons off/on after editing a PNG to reload it.
- **TrackSiegeEngines** controls battering rams and catapults. **TrackShips** includes drakkars and Harpoon Longboats. The Harpoon Longboat appears only when a mod supplies `piece_harpoonlongboat`.

Colors apply to both icon styles; White preserves the artwork. The cartography guard targets this mod's own live pin references. It does not delete existing recorded pins or filter user-created map markers by name or position.

The package includes individual 128px PNGs and embedded fallbacks. Artwork is original Valheim-inspired image_gen output; generation prompts are in prompts.json.

## Build and validation

Requires .NET 8 SDK, PowerShell and Valheim. Run `scripts/build.ps1 -ManagedDirectory 'path/to/Valheim/valheim_Data/Managed'`, with optional `-Dotnet` for a private SDK. The script restores locked dependencies, builds, runs color checks and validates ZIP contents/checksums. No game or dependency DLLs are distributed.

Validated standalone startup against Valheim 1.0.21 and Jotunn 2.30.3 without DFG's DLL or the companion: original identity/configuration, map hooks, all eight sprites, seven vanilla prefab names, icon switching/UI sprite restoration, hex colors, overrides, fallback artwork, and tracker-only cartography exclusion. Full gameplay and multiplayer validation remain outstanding. A private tracking simulation is included in tests/RuntimeProbe; it must run only with no normal Valheim instance running, using muted audio, private saves and plugins, and preserved graphics/audio preferences.

Source and releases: https://github.com/jps60/dudewheresmyboat
