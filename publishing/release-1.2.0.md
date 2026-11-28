DudeWheresMyBoat 1.2.0

- One large-map checkbox for all tracked items, default label "Dude, where's my boat?". Customize its text, visibility and position in F1. The checkbox and the master Enabled setting stay synchronized.
- Siege-engine tracking is directly below carts in General. Global icon/color options and per-vehicle color overrides have their own organized groups.
- Removed configurable icon files. The included artwork is embedded; existing colors and siege settings migrate automatically.
- Restored the original tracking coroutine/method flow and separated new features into small helpers. Upstream review notes are on feature/map-toggle-upstream-prep; an actual PR awaits DFG's source repository.

Checked build, color tests, package checks and profile migration tests pass. All 106 referenced game, Unity, UI and configuration members resolve against the installed game. New map UI runtime coverage is included but has not been executed while the user's normal Valheim instance is running.

Install only one enabled DudeWheresMyBoat copy. Original mod by DFG; maintained package by Swiftfingers.
