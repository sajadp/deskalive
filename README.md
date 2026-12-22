# DeskAlive

Move two folders together and their islands join. Pull back a Persian rug to find your icons. **Ten interactive wallpapers for Windows**, with a live preview in English and فارسی.

**[Download v0.6.1 for Windows x64 · دانلود ویندوز](https://github.com/sajadp/deskalive/releases/download/v0.6.1/DeskAlive-0.6.1-win-x64.zip)** · [All releases](https://github.com/sajadp/deskalive/releases) · [فارسی](#فارسی) · [Weekly statistics · آمار هفتگی](STATS.md)

## The original film · ویدیوی اصلی معرفی

https://github.com/user-attachments/assets/c31b1b97-e639-4337-a603-8c287c937775

[Download the original film in Full HD](https://github.com/sajadp/deskalive/releases/download/v0.3.0/DeskAlive-Launch-1080p.mp4) · 32 seconds with the first six wallpapers

## Four more ways to play · چهار تم دیگر در عمل

https://github.com/user-attachments/assets/b16be1e9-f684-43fa-a5e5-e84cf8022ad6

[Download the walkthrough in Full HD](https://github.com/sajadp/deskalive/releases/download/v0.6.1/DeskAlive-Four-1080p.mp4) · 32 seconds in the app preview with scripted gestures

| Start | Try it in the preview |
| --- | --- |
| 0:00 · **Persian Rug** | Switch weaves, resize the rug and pull its corner. In 0.6.1 the darker woven back can [fold beyond the original edges](media/Rug.webp). Click the fold to lay it flat. |
| 0:07 · **Snowfall** | Send out the plow, turn the wind and drag the clock window to shake snow loose. |
| 0:14 · **Kitten & Yarn** | Stroke the kitten’s forehead. Toss the yarn and watch the chase. |
| 0:20 · **Northern Lights** | Sweep the sky to bend the light. Skim the lake to disturb its reflection. |
| 0:25 · **Eco** | Open the sliders at the top and change the energy mode. |

## Get started

1. **Extract the ZIP** into a folder you plan to keep. Quit any older copy from the tray first. Open `DeskAlive.exe` as a regular user. This portable build is unsigned and needs Windows 10 or 11 x64, .NET Framework 4.8 and visible desktop icons.
2. **Try the preview.** Move the sample folders, touch the water or choose your own photo for Liquid Glass. Preview works offline and sends no usage reports.
3. **Activate wallpaper.** Double-click the tray icon to return. Right-click for pause, deactivation or quit. To update, choose **Settings → Check updates → Download ZIP**, then quit before replacing the files. Updates are manual.

[English guide](Readme-en.txt) · [راهنمای فارسی](Readme-fa.txt) · [Release notes and checksum](https://github.com/sajadp/deskalive/releases/tag/v0.6.1) · [Privacy and control](#privacy-and-control)

<details>
<summary><b>The original six wallpapers</b></summary>

| Wallpaper | Try this |
| --- | --- |
| [Glow Lagoon](media/DeskAlive-Islands.webp) | Bring two folders together and watch the shoreline redraw around them. |
| Polar Light | Aim the lighthouse beam. The dolphin and penguins follow their own paths. |
| [Liquid Glass](media/glass.png) | Pick a local photo and tune blur, tint, spacing, refraction and corners. |
| Firefly Garden | Rest the pointer over a bud to open it and gather fireflies. |
| Milo & Miro | Pick one character, move the pointer and pause for a smile. |
| Snow Puff | Lead the little giant’s gaze around the heart. |

</details>

## Displays and power

**Auto** uses Eco on battery and Balanced on AC. You can schedule Eco for working hours. CPU and RAM readings are local process samples. Their sliders set thresholds for reducing detail. Covered scenes stop rendering.

In Windows **Extend**, choose **Primary** or **Second** for separate scenes. **Span** needs a full-resolution canvas. The three main image buffers have a combined budget of 96 MiB per scene. Other memory costs are additional. For two 4K screens, use separate scenes, which can render at reduced resolution. Physical dual-monitor testing is still pending.

[0.6.1 checks and limits](TEST-0.6.1.md) · [Earlier measurements](PERFORMANCE.md) · [Test history](TESTS.md)

## Privacy and control

- After manual activation, a visible wallpaper automatically sends a weekly report containing a fresh random code to deduplicate retries and a flag for the first successful report. The service sees the connection’s IP address. The codes expire after about three weeks.
- The report excludes file names, pictures, pointer positions, device IDs and CPU or RAM readings. Icon positions and window bounds are used locally. The rug only covers icons visually. Your files remain accessible.
- [Weekly statistics](STATS.md) lists ZIP downloads, first reports and active reports. First reports are included in active reports. Downloads can repeat and offline activity can be missed. These figures cannot identify unique installations. [GitHub Actions](.github/workflows/weekly-stats.yml) refreshes the totals on Mondays and when a release is published.
- Rendering works offline. Launch at sign-in is off by default and requires confirmation. Turn it off before moving the app. Preferences are stored in `%LOCALAPPDATA%\DeskAlive`.

## فارسی

<div dir="rtl">

دو پوشه را به هم نزدیک کن تا جزیره‌هایشان به هم برسند. یا فرش ایرانی را روی آیکن‌ها بینداز و هر وقت به پوشه‌ای نیاز داشتی، گوشهٔ فرش را کنار بزن.

**[دانلود نسخهٔ ۰٫۶٫۱ ویندوز ۶۴ بیتی](https://github.com/sajadp/deskalive/releases/download/v0.6.1/DeskAlive-0.6.1-win-x64.zip)** · [راهنمای فارسی](Readme-fa.txt) · [تصویر برنامه](media/DeskAlive-061.png) · [آمار هفتگی](STATS.md)

۱. اگر نسخهٔ قبلی باز است، از منوی کنار ساعت «خروج» را بزن. فایل ZIP را در پوشه‌ای ثابت استخراج کن و DeskAlive.exe را باز کن. این نسخه پرتابل و بدون امضای دیجیتال است.

۲. در پیش‌نمایش، هر ده تم را آفلاین امتحان کن. در نسخهٔ جدید، قسمت تاخوردهٔ فرش از لبه‌های قبلی بیرون می‌زند. پشت فرش تیره‌تر است و با کلیک روی همین قسمت، فرش دوباره پهن می‌شود.

۳. «فعال‌کردن والپیپر» را بزن. برای برگشت به تنظیمات، روی آیکن کنار ساعت دوبار کلیک کن. اجرای برنامه با شروع ویندوز فقط با تأیید خودت روشن می‌شود. برای دریافت نسخهٔ بعدی از تنظیمات «بررسی نسخه» را بزن.

پیش‌نمایش گزارشی نمی‌فرستد. بعد از فعال‌سازی دستی، وقتی والپیپر دیده می‌شود، برنامه هر هفته یک کد تصادفی تازه و وضعیت اولین گزارش را خودکار می‌فرستد. نام فایل، عکس، حرکت ماوس، شناسهٔ دستگاه و میزان مصرف سیستم در گزارش نیست. سرور هنگام اتصال نشانی IP را می‌بیند. کدها پس از حدود سه هفته حذف می‌شوند و فقط مجموع آمار منتشر می‌شود.

ایده، طراحی و هدایت پروژه با [سجاد پروانه](https://sajadparvaneh.ir/) است. توسعه با GPT-6.3 Astra انجام شده است.

</div>

## Development and credits

Built with C#, .NET Framework 4.8, Windows Forms, Win32 and GDI+. [Build on Windows](BUILD.md) · [Report a problem](https://github.com/sajadp/deskalive/issues/new?template=bug_report.md). Include your Windows build, scale, display count and whether the problem occurred in preview or on the desktop. Hide private files in screenshots.

Thanks to [@bootramp](https://github.com/bootramp) for identifying the gap in dual-display support and implementing the first solution in [PR #1](https://github.com/sajadp/deskalive/pull/1). We refined it with per-display DPI, separate visibility checks and a memory limit for Span.

Created and directed by [Sajad Parvaneh](https://sajadparvaneh.ir/) · Developed with GPT-6.3 Astra

[© 2026 Sajad Parvaneh · All rights reserved · تمامی حقوق محفوظ است](COPYRIGHT.md)
