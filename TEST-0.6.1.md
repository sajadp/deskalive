# DeskAlive 0.6.1 · Windows x64

## Persian Rug on a real desktop

On Windows 10 build 19045 with one 1920 × 1080 display at 100%, a test host compiled with the application sources added a temporary rug to Explorer. The resident wallpaper stayed running. The test used a temporary profile and sent mouse messages directly to the rug window.

- The 502 × 322 rug moved from (1371, 578) to (1409, 602). Its new position was saved.
- Pulling the lower-right corner lifted the top of the window to y = 539. At (1794, 545), 57 pixels above the original top, Windows returned the rug in a WindowFromPoint check. At the uncovered grip it returned the Explorer desktop icon list.
- Clicking the overhang laid the rug flat. The test removed its layer and restored the windows. It did not open any desktop files or move icons.

This checks Windows hit testing with scripted input. A person still needs to judge the feel of the drag. The screen work area and the app preview remain the outer limits of the effect.

## Automated checks

Run `./build.ps1 -Test` on Windows x64 as described in [BUILD.md](BUILD.md). The release checks also used a separate preview harness and the desktop test above.

- The x64 build passed. Smoke tests checked 121 first frames and their bounded updates across 11 render paths and 11 resolutions. The gallery has ten cards. The two characters have separate render paths.
- 51 display checks covered negative origins, mixed scale, primary changes, reconnects, visibility and rejection of dual 4K Span before allocating the three main buffers.
- 131 world checks included reflected outlines and hit testing across three weaves, saved placement, legacy settings, Eco rest and wake, snow and kitten gestures.
- 26 preview checks covered the ten cards, language, settings, glass controls and power modes without activating a wallpaper. Automated reporting tests used a mock transport.

## Scope

The four-scene film uses the real preview controls and renderers with scripted pointer movement and sample folders. Its readings are illustrative. No new CPU, battery or GPU benchmark was run. [Earlier measurements](TEST-0.6.0.md) apply to their own builds. Windows 11 and physical dual-monitor behavior were not rechecked for this patch. Square, portrait, ultrawide, mixed-DPI and high-resolution layouts were tested in simulation.
