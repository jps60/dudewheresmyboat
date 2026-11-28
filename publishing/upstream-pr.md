# Proposal: optional vehicle artwork, colors and a single map toggle

The requested behavior is implemented on `feature/map-toggle-upstream-prep`. An actual upstream PR has not been opened: the original package does not link a source repository, and the user is contacting DFG for one. The supplied reference is a decompilation of DudeWheresMyBoat 1.0.0, not the author's original project or a verified Git merge base.

## Proposed behavior

- Keep the existing ships/carts tracking behavior and configuration keys.
- Add drakkars, battering rams and catapults, with siege tracking directly below carts in Configuration Manager.
- Offer optional built-in artwork and preset/custom hex colors, with one color override per type.
- Add one native-style large-map checkbox, defaulting to **Dude, where's my boat?**. Share its state with Enabled. Allow custom text, visibility and position, and avoid the native/Portal Lines checkbox rows.
- Keep generated pins local and exclude them from cartography recording without filtering user-created pins by names or positions.

## Keep the upstream integration small

`Plugin.cs` preserves the original class identity, `_activePins`, `_trackedZDOs`, `_trackerCoroutine`, `TrackRoutine`, `UpdateVehicleList`, `CollectPrefabZDOs`, `Update`, `RegisterCustomPins`, `GetPinType` and `GetZDOName` flow. It does not replace the original tracking loop with a new scheduler.

The additions are separated into `FeatureConfig.cs` (bindings/order/migration), `IconStyles.cs` plus `Palette.cs` (built-in artwork/colors/cartography guard), and `MapToggle.cs` (native checkbox). The main class becomes partial. The only tracking additions are the extra prefab names, immediate refresh after configuration changes, cleanup on disabling, and style attachment to created pins.

The original dynamic PinType allocation is replaced with a built-in type plus per-pin sprites: current Valheim rejects values outside its visibility-filter array. This avoids icon-registry collisions as well.

The map helper follows the native label's actual font size without shrinking, and measures native row spacing rather than using checkbox height. `MapToggleLayout.cs` contains the spacing calculation and is covered by regression checks.

The presentation is cloned from the native Cartography Table control, including its grey indicator and row background. The cloned event is replaced with a fresh tracking-only handler; it must never invoke the original `OnToggleSharedMapData` handler. Native graphics are reused without changing shared sprite or material assets.

The author's project will need the eight PNGs as embedded resources, a Harmony reference for the two map hooks, and its existing game/UI/TextMeshPro references available to the new map helper. Do not replace the upstream project with this fork's csproj; adapt those small additions to its existing dependency setup.

## Handoff once DFG provides the source

1. Confirm the real repository, source revision, project layout and license with DFG.
2. Start a branch from that upstream revision. Transfer the helper files, artwork and the limited integration points above. Do not import the earlier companion/reimplementation history.
3. Preserve upstream package metadata, versioning and build tools. The fork's release/install scripts and Swiftfingers mod-manager metadata are not requirements for the upstream PR.
4. Diff against the actual author source; avoid reformatting or renaming unrelated code. The supplied decompilation cannot establish that final diff.
5. Run upstream checks and runtime coverage; then submit the PR to the actual repository.

## Validation

The 1.1.0 version's icons, colors and cartography behavior passed the user's live test. The new map UI has a private Unity test covering one-control creation, Portal Lines spacing, configurable label/offset, Enabled synchronization, independent native checkbox events and hiding. Configuration tests cover migration and removal of retired fields; the private tracker test covers discovery, movement, toggles and cleanup. A running normal game prevents an additional headless instance, so runtime results must be recorded explicitly rather than assumed from compilation.
