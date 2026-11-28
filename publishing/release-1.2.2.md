DudeWheresMyBoat 1.2.2

- Use the Cartography Table option's native grey indicator for the vehicle toggle.
- Copy its translucent grey background as a complete row, including UI layouts where the background wraps the Toggle.
- Retain the native text size, measured row spacing, label and position settings.
- Replace the cloned native click event with a tracking-only event; public-position and shared-map controls remain independent.

The checked build, color/layout tests, API compatibility, package checks and profile migration checks passed. The expanded Unity regression probe checks grey graphics, background alpha, clone independence and native control state. It cannot run while a normal Valheim instance is open; the launch guard prevented a second instance during this update. Restart Valheim to load 1.2.2.
