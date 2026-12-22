# DeskAlive 0.6.0 · Windows x64 checks

## Real desktop, scripted input

On Windows 10 Pro build 19045 with one 1920 × 1080 screen at 100%, a test host compiled with the application sources attached a temporary wallpaper and rug to Explorer. Mouse messages were sent directly to the rug window. A 1265 × 811 rug moved from (328, 114) to (368, 134). The saved position was read back from a temporary profile.

With the rug down, WindowFromPoint returned the rug at the test point. After pulling the corner back it returned the Explorer desktop icon list. After clicking the remaining fold it returned the rug again. Switching to Northern Lights removed the old child window. The temporary layer was removed, windows were restored and reporting stayed off. No files were opened and no desktop icons were moved. This verifies native hit testing with scripted input. It does not measure hand feel or prove matching behavior on every Explorer build.

A single four-second idle sample of this test host after the fold settled measured 0.065% process CPU normalized across logical processors and a 102.4 MiB working set at the end. It includes the test harness. This is a short observation only. It cannot predict CPU during dragging, GPU work, energy consumption or long-term memory use. [Earlier Snowfall measurements](TEST-0.5.0.md) refer to a different build.

## Isolated checks

- The Windows x64 build and build.ps1 -Test passed without C# compiler warnings. The gallery contains 10 cards. Milo and Miro use distinct render paths. Smoke tests checked 121 first frames and their subsequent update bounds, covering 11 render paths at each of 11 canvas sizes including square, portrait, ultrawide and 4K. The rug backdrop and the separate interactive rug window have separate tests.
- 51 display checks include negative origins, different scales, primary-role changes, reconnection, independent visibility and a preflight rejection of two 4K displays in Span. Planning and coordinate tests include 8K. The 96 MiB limit covers the three main scene buffers per scene. Other resources cost extra.
- 113 world checks include three distinct rug textures, clipping and grip geometry, normalized positions, per-role preferences, legacy settings, invalid inputs, an Eco pause and wake for Northern Lights, a static rug background, snow, paws, kitten behavior and restart. Five of the checks read legacy preset examples. The release UI has no audio capture, online weather or world editor.
- 26 preview checks against the compiled application include all ten cards, language, glass settings, power controls, startup off by default and no desktop attachment. Statistics scheduling used a mock transport. Release parsing checks the exact expected ZIP link and rejects a foreign URL.
- The short demo uses the application renderers, sample folders and choreographed movement. It is an illustration, not a real-time performance capture.

## Limits

Windows 11, two physical displays, mixed-DPI Explorer windows, taskbar arrangements other than the tested bottom bar, graphics hardware tiers, sleep and resume, battery runtime and long sessions still need separate verification on this build. The executable is unsigned.

## نتیجهٔ آزمون

روی ویندوز ۱۰ با یک نمایشگر واقعی، جابه‌جایی، تا زدن، باز کردن و ذخیرهٔ جای فرش با ورودی برنامه‌نویسی‌شده بررسی شد. پس از تا زدن، نقطهٔ زیر فرش به فهرست آیکن‌های ویندوز رسید. هیچ فایل یا آیکنی باز یا جابه‌جا نشد. آزمایش دو نمایشگر و وضوح‌های مختلف شبیه‌سازی بود. ویندوز ۱۱، مصرف باتری و عملکرد روی سخت‌افزارهای مختلف برای این نسخه تأیید نشده‌اند.
