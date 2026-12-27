# Windows 0.9.1 release checks

Run the full suite with `.\build.ps1 -Test` from a writable checkout. The tests use temporary profiles and synthetic pointer input.

- **WorldTests** checks coffee on tap, no spill on drag, nine trajectories, timeout, cleanup and the next tap.
- **CursorTests** checks ground contact in both directions, carrying while moving, right-wing contact, flapping, double-click hearts and interrupted gestures at 30, 60 and 120 simulated updates per second. It checks seven bodies in 2,590 frames through the fall and recovery, plus 2,100 raw poses and 2,100 outlined sprites.
- **OptionsTest** checks the prior release, the current version, a newer version, a rejected prerelease and exact ZIP selection.
- The package workflow checks file version, builds the per-user x64 MSI, extracts the portable ZIP, compares its files with the build and generates SHA-256 values.

These checks use test windows and simulated input. They do not measure battery life or verify physical multi-monitor dragging, all mouse hardware or an in-place MSI upgrade.
