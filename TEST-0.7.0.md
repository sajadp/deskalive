# DeskAlive 0.7.0 verification

## Tested on Windows 11 x64

- Built using the .NET Framework x64 compiler with `./build.ps1 -Test`. Catalog, scene tests, smoke tests, OptionsTest, DisplayTest, WorldTests and RevisionTests completed. The latter three printed 51, 131 and 21 successful checks respectively.
- Ran `Acceptance.exe --live` on a single 3440 × 1440 display with a temporary profile. Verified all ten cards, the custom glass image and adjustments, English navigation, energy controls, Explorer attachment, full-size layered desktop child, switching through all ten scenes, pause, resume and clean deactivation. The harness uses an isolated profile and does not exercise live reporting, actual sign-in or audio input.
- Ran EdgeProbe with an off-screen native test window. Moving the window reduced accumulated depth and produced 82 grains and a visible spill region in the model. Checked plowing, stacking, wind and density in WorldTests.
- Inspected rendered previews covering the four garden seasons, the rug, aurora, lighthouse, snow and Snow Puff. Verified day and night follower counts and pursuit. Seasons follow northern meteorological months. Solar times are approximations without location lookup.
- Verified availability of both Windows peak meter interfaces on the test computer. Synthetic audio tests covered pulse attack, decay and increased aurora brightness. A meter can return silence on an inactive device. Continuous real music or microphone synchronization was not measured.
- Simulated horizontal and vertical dual displays, negative origins and independent saved profiles. Checked the lighthouse transition and transient empty and partial desktop snapshots. These tests do not replace physical multi-monitor, hot-plug, photo confirmation or manual Explorer refresh testing.

## Gallery

- Tested real UI selection from the offline cache with separate profiles. Mocked moderation, refusal, structured generation and catalog requests. Verified the absence of the API key and description from the issue draft. Tested UTF-8, malformed fields, oversized data and out-of-range settings.
- No paid OpenAI request or public test submission was made. Actual requests require an enabled key, quota and network access.
- Tested the review tool on all three starter designs. Reviewed a valid candidate, an incorrect fingerprint and a duplicate in an isolated copy. At 1920 × 1080 the garden, aurora and lagoon measured about 0.87, 27.34 and 0.43 ms of process CPU per simulated frame respectively. Peak working set was 58–64 MiB in this run. These measurements cover the standalone review harness, not live playback, and vary with the machine and workload.

Windows 10 and physical dual-display operation remain unverified for this build. The portable package is unsigned. CPU and RAM preferences are adaptive targets, not hard process limits.
