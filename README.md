<p align="center">
  <a href="https://github.com/user-attachments/assets/c31b1b97-e639-4337-a603-8c287c937775"><img src="media/DeskAlive-Launch.webp" width="100%" alt="DeskAlive · 32-second original launch film with Persian and English captions"></a>
</p>

<div align="center">

[▶ Original film with sound · ویدیو با صدا](https://github.com/user-attachments/assets/c31b1b97-e639-4337-a603-8c287c937775) &nbsp; · &nbsp; [Full HD MP4](https://github.com/sajadp/deskalive/releases/download/v0.3.0/DeskAlive-Launch-1080p.mp4)

**[↓ Download for Windows x64 · دانلود برای ویندوز](https://github.com/sajadp/deskalive/releases/download/v0.7.0/DeskAlive-0.7.0-win-x64.zip)**

**v0.7.0** &nbsp; · &nbsp; Windows 10 / 11 &nbsp; · &nbsp; Portable ZIP &nbsp; · &nbsp; English + فارسی

[راهنمای فارسی](#فارسی) &nbsp; · &nbsp; [Get started](#get-started) &nbsp; · &nbsp; [Benchmarks](#benchmarks) &nbsp; · &nbsp; [Release notes](https://github.com/sajadp/deskalive/releases/tag/v0.7.0) &nbsp; · &nbsp; [SHA-256](https://github.com/sajadp/deskalive/releases/download/v0.7.0/SHA256SUMS.txt)

</div>

Move two folders closer and their islands join. Pull back a Persian rug to reach the icons underneath. Play a song and watch the northern lights brighten with the beat.

DeskAlive brings **ten interactive wallpapers** to the Windows desktop. Try every scene in the live preview before you activate it.

## In motion

<table>
<tr>
<td width="50%"><img src="media/polar-070.webp" width="100%" alt="The lighthouse glides between ice islands"><br><b>Polar Light · فانوس قطبی</b><br>Right-click the preview to move the lighthouse. In Span, choose which display it lands on.</td>
<td width="50%"><img src="media/garden-070.webp" width="100%" alt="An autumn garden at sunset with glowing fireflies"><br><b>Firefly Garden · باغ شب‌تاب</b><br>Follow the seasons by the Windows clock. Butterflies trail the cursor by day and fireflies take over at night.</td>
</tr>
<tr>
<td width="50%"><img src="media/puff-070.webp" width="100%" alt="Snow Puff follows the pointer with its eyes"><br><b>Snow Puff · غول برفی</b><br>Move the pointer from side to side, then pause for a smile.</td>
<td width="50%"><img src="media/snow-070.webp" width="100%" alt="Snow falls over the village at night"><br><b>Snowfall · شب برفی</b><br>Change the angle and density. Shake a window to send snow tumbling from the ledge.</td>
</tr>
</table>

The four clips above use the current renderer with scripted input. The original film at the top shows the first six scenes.

<details>
<summary><b>Play the original film with sound and full-screen controls · ویدیوی اصلی</b></summary>

https://github.com/user-attachments/assets/c31b1b97-e639-4337-a603-8c287c937775

</details>

<details>
<summary><b>Watch Persian Rug, Snowfall, Kitten & Yarn and Northern Lights · چهار تم دیگر</b></summary>

https://github.com/user-attachments/assets/b16be1e9-f684-43fa-a5e5-e84cf8022ad6

[Download the 1080p walkthrough](https://github.com/sajadp/deskalive/releases/download/v0.6.1/DeskAlive-Four-1080p.mp4)

</details>

<details>
<summary><b>Explore the other six wallpapers</b></summary>

![Northern Lights in motion](media/aurora-070.webp)

| Scene | Try this |
| --- | --- |
| Northern Lights | Change the audio source or sensitivity, then skim the lake to make ripples. |
| [Persian Rug](media/Rug.webp) | Choose a weave, put it over your Windows background and fold the lower-right corner. |
| [Glow Lagoon](media/DeskAlive-Islands.webp) | Bring two folders together to connect their islands. |
| Kitten & Yarn | Stroke the kitten's forehead or flick the ball across the room. |
| [Liquid Glass](media/glass.png) | Pick a photo and adjust the blur and refraction behind your icons. |
| Milo & Miro | Pick either character and move the pointer to guide their gaze. |

</details>

## Get started

1. **Quit the previous copy** from the tray. If launch at sign-in is on, disable it before moving the app.
2. **[Download the ZIP](https://github.com/sajadp/deskalive/releases/download/v0.7.0/DeskAlive-0.7.0-win-x64.zip)**, extract it into a folder you plan to keep and open `DeskAlive.exe` as a regular user. Select **English** at the top to switch languages.
3. **Pick a scene** and click **Activate wallpaper**. Double-click the tray icon to reopen settings. Right-click it to pause, deactivate or quit.

Requires Windows 10 or 11 x64, .NET Framework 4.8 and visible desktop icons. This portable build is unsigned. [English guide](Readme-en.txt) · [All releases](https://github.com/sajadp/deskalive/releases)

<details>
<summary><b>See the English controls</b></summary>

![Northern Lights preview and sound controls](media/DeskAlive-070-en.png)

</details>

## Benchmarks

![Measured CPU use and memory for seven animated scenes in Balanced and Eco](media/performance-070.svg)

One Windows 11 PC, 24 logical processors, 1920 × 1080. Each renderer runs in its own process with scripted motion. The chart excludes Explorer and the settings window. CPU is a share of total processor capacity. [Data, timing and test limits](TEST-0.7.0.md#scene-benchmark)

## Displays, sound and privacy

- **Two displays.** In Windows Extend, choose Primary or Second for separate scenes. Confirm the target when selecting a photo. Span uses the full desktop and must fit a 96 MiB budget for the three main image buffers. Choose separate scenes for two 4K displays. Dual layouts were simulated in testing.
- **Sound.** Northern Lights reads local Windows playback and microphone peak levels by default. Choose playback only or off under the preview. No audio is recorded or transmitted. An inactive input can report silence.
- **Power.** Covered scenes stop rendering. Auto uses Eco on battery. CPU and RAM controls set thresholds for reducing animation detail. Launch at sign-in is off by default.
- **Local data.** All ten scenes render offline. Icon coordinates, window bounds and preferences stay on the computer. Settings live in `%LOCALAPPDATA%\DeskAlive`. Checking for app updates is manual.
- **Weekly statistics.** After manual activation, a visible wallpaper automatically sends a fresh random weekly code and a first-report flag. The service sees the connection IP. Codes expire after about three weeks. Preview alone sends no usage reports. [What the counts mean](STATS.md) · [Reporting code](Usage.cs)

## فارسی

<div dir="rtl" align="right">

**[دانلود مستقیم نسخهٔ ۰٫۷٫۰ ویندوز ۶۴ بیتی](https://github.com/sajadp/deskalive/releases/download/v0.7.0/DeskAlive-0.7.0-win-x64.zip)** · [راهنمای کامل](Readme-fa.txt) · [کنترل صحت فایل](https://github.com/sajadp/deskalive/releases/download/v0.7.0/SHA256SUMS.txt)

دو پوشه را به هم نزدیک کن تا جزیره‌هایشان یکی شود. گوشهٔ فرش را کنار بزن تا به آیکن‌ها برسی. آهنگ پخش کن و تغییر نور شفق را روی آب ببین.

۱. اگر نسخهٔ قبلی باز است، از منوی کنار ساعت «خروج» را بزن. قبل از جابه‌جایی برنامه، اجرای خودکار نسخهٔ قبلی را خاموش کن.

۲. فایل ZIP را در یک پوشهٔ ثابت استخراج کن. برنامه را با حساب معمولی باز کن و از بین ده تم، یکی را در پیش‌نمایش امتحان کن.

۳. «فعال‌کردن والپیپر» را بزن. با دوبار کلیک روی آیکن کنار ساعت به تنظیمات برمی‌گردی. کلید اجرا با ورود به ویندوز بالای صفحه است.

**در این نسخه** روی مقصد فانوس راست‌کلیک کن تا به آنجا برود. در حالت سرتاسری می‌توانی نمایشگر را هم انتخاب کنی. باغ با فصل و ساعت ویندوز عوض می‌شود. برای فرش می‌توانی پس‌زمینهٔ ویندوز را انتخاب کنی و در شب برفی، شدت و زاویهٔ بارش را جداگانه تنظیم کنی.

**صدا و حریم خصوصی** شفق به‌طور پیش‌فرض از سطح صدای ویندوز و میکروفون استفاده می‌کند. صدا ضبط یا ارسال نمی‌شود. برای تغییر یا خاموش‌کردن واکنش صوتی از دکمهٔ زیر پیش‌نمایش استفاده کن. پس از فعال‌سازی دستی، وقتی والپیپر دیده می‌شود، یک کد تصادفی هفتگی و وضعیت اولین گزارش خودکار ارسال می‌شوند. [جزئیات آمار](STATS.md)

[نمودار مصرف پردازنده و حافظه](#benchmarks) از اجرای آزمایشی هفت تم در وضوح ۱۹۲۰×۱۰۸۰ به دست آمده است. نتایج به سخت‌افزار و نحوهٔ استفاده بستگی دارد.

این نسخه پرتابل و بدون امضای دیجیتال است. به ویندوز ۱۰ یا ۱۱ نسخهٔ ۶۴ بیتی و ‎.NET Framework 4.8 نیاز دارد. نمایش آیکن‌های دسکتاپ باید روشن باشد.

</div>

<details>
<summary><b>نمای رابط فارسی</b></summary>

![نمای فارسی برنامه با فانوس قطبی](media/DeskAlive-070-fa.png)

</details>

## Development

[Build on Windows](BUILD.md) · [Test coverage](TEST-0.7.0.md) · [Performance](PERFORMANCE.md) · [Roadmap](ROADMAP.md) · [Report a problem](https://github.com/sajadp/deskalive/issues/new?template=bug_report.md)

Built with C#, .NET Framework 4.8, Windows Forms, Win32 and GDI+. When reporting a bug, include the Windows build, display scale, number of monitors and whether the issue occurs in preview or on the desktop. Hide private files in screenshots.

Thanks to [@bootramp](https://github.com/bootramp) for identifying the gap in dual-display support and implementing the first solution in [PR #1](https://github.com/sajadp/deskalive/pull/1). We refined it with per-display DPI, separate visibility checks and a memory limit for Span.

Created and directed by [Sajad Parvaneh](https://sajadparvaneh.ir/) · Developed with GPT-6.3 Astra

[© 2026 Sajad Parvaneh · All rights reserved · تمامی حقوق محفوظ است](COPYRIGHT.md)
