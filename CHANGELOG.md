# Changelog

## 1.2.2

- Use the native Cartography Table toggle's grey indicator instead of the public-player icon.
- Clone the complete native row to retain its translucent grey background, including wrapped layouts.
- Keep tracking enabled/disabled independently of native public-position and shared-map controls.

## 1.2.1

- Match the map checkbox's font size to the native label instead of auto-shrinking it.
- Use measured native checkbox row spacing, including when Portal Lines is installed.

## 1.2.0

- Add one large-map checkbox for all tracked vehicles, with configurable text, visibility and position.
- Share its checked state with Enabled, including re-enabling after starting with tracking off.
- Place siege-engine tracking immediately below carts in General.
- Group global icon/color settings and per-vehicle color overrides; migrate existing settings.
- Remove configurable icon paths and use the included artwork directly.
- Restore the original coroutine and tracking method layout; keep new settings/art/UI in helper files for upstream review.

## 1.1.0

- Replace the companion architecture with a standalone DudeWheresMyBoat fork.
- Retain DFG's original plugin GUID and general configuration keys.
- Own vehicle discovery, moving-pin updates, category toggles and pin cleanup directly.
- Include optional eight-type custom icons, presets, hex colors, PNG paths and per-type overrides.
- Keep pins local and reassert cartography exclusion immediately before export.
- Back up and disable the original/companion during local migration; preserve original settings.
- Credit DFG as the original mod author; maintained package author is Swiftfingers.

## 1.0.0

Historical companion release, superseded by the standalone fork in 1.1.0.

- Eight simplified vehicle icons, including the Harpoon Longboat.
- Custom-icon toggle, seven color choices including custom hex, and per-vehicle overrides.
- Separate PNG files with embedded fallback artwork.
- Add drakkar, battering ram and catapult tracking to the original tracker.
- Enforce unsaved tracker pins, including immediately before cartography export.
