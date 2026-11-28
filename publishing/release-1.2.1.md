DudeWheresMyBoat 1.2.1

Fixes the map checkbox typography and spacing reported in the 1.2.0 screenshot:

- Match the native label's font size, including native layout changes after opening the map. Do not shrink the custom text.
- Measure the native rows' vertical spacing and add the new checkbox on that same spacing. Account for Portal Lines regardless of which checkbox is created first.
- Preserve configurable label text and position offsets.

Build, color/layout regression checks, API compatibility, package checks and installer checks passed. The Unity regression probe includes native-font and equal-row-spacing assertions; it is not launched alongside a running normal game. The installed update takes effect on the next Valheim restart.
