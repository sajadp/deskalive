<div align="center">

# DeskAlive

**Interactive wallpapers for Windows** · **والپیپر تعاملی ویندوز**

[**Download for Windows x64**](https://github.com/sajadp/deskalive/releases/download/v0.6.0/DeskAlive-0.6.0-win-x64.zip) · [**دانلود نسخهٔ ویندوز**](https://github.com/sajadp/deskalive/releases/download/v0.6.0/DeskAlive-0.6.0-win-x64.zip) · [Release notes](https://github.com/sajadp/deskalive/releases/tag/v0.6.0) · [راهنمای فارسی](#فارسی)

**Hide the mess under a Persian rug. Pull a corner to get your icons back.**

[![A Persian rug folds back to reveal sample desktop folders](media/Rug.webp)](https://github.com/sajadp/deskalive/releases/download/v0.6.0/DeskAlive-Rug.mp4)

[**Watch the rug demo · 13s**](https://github.com/sajadp/deskalive/releases/download/v0.6.0/DeskAlive-Rug.mp4) · [**See all ten wallpapers**](media/DeskAlive-06.png)

[**Watch the 32-second film**](https://github.com/sajadp/deskalive/raw/refs/heads/main/media/DeskAlive-Share-720p.mp4) · [**تماشای ویدیوی معرفی**](https://github.com/sajadp/deskalive/raw/refs/heads/main/media/DeskAlive-Share-720p.mp4) · [Full HD](https://github.com/sajadp/deskalive/releases/download/v0.3.0/DeskAlive-Launch-1080p.mp4)

</div>

DeskAlive brings **ten interactive wallpapers** to Windows. Drag the middle of a rug to move it, then pull the lower-right fold. Click the remaining corner to put it back. Choose Toranj, Lotus or Chaharbagh and set the size from 25% to 95%. The rug covers icons visually. Your files and icon positions stay put.

<div dir="rtl">

دسکتاپت شلوغ شده؟ یک فرش ایرانی روی آیکن‌ها پهن کن. وسطش را بکش تا جابه‌جا شود و گوشهٔ پایین راست را تا بزن تا به پوشه‌ها برسی. از بین ترنج، نیلوفر و چهارباغ انتخاب کن. اندازه و جای فرش برای هر نقش نمایشگر جدا ذخیره می‌شود. هر ده والپیپر را می‌توانی پیش از فعال‌سازی امتحان کنی.

</div>

> **v0.6.0 · Windows x64** · Unsigned portable ZIP, .NET Framework 4.8. Rendering works offline. Live rug checks ran on one Windows 10 screen. Dual displays remain experimental. [Test results and limits](TEST-0.6.0.md)
>
> نسخهٔ پرتابل امضای دیجیتال ندارد. اجرای والپیپر آفلاین است. فرش روی یک نمایشگر ویندوز ۱۰ آزمایش شد. پشتیبانی دو نمایشگر فقط شبیه‌سازی شده است.

**[Weekly statistics · آمار هفتگی](STATS.md)** · Automatic weekly reporting starts after manual activation. [Details](#privacy-and-control)

پس از فعال‌سازی دستی، گزارش هفتگی خودکار شروع می‌شود. [جزئیات گزارش](#فارسی)

## Dual displays · پشتیبانی دو نمایشگر

Select **Primary** or **Second** to set a wallpaper on each display in Extend mode. Choose **Span** for a continuous scene. The app hides these controls when only one display is available. [CPU and RAM measurements, test limits and battery status](PERFORMANCE.md).

Thanks to [@bootramp](https://github.com/bootramp) for identifying the missing dual-display support and implementing the first solution in [PR #1](https://github.com/sajadp/deskalive/pull/1). We reworked it on the v0.3.1 codebase with per-display DPI, independent visibility checks and a memory limit for Span.

<div dir="rtl">

در حالت Extend می‌توانید برای نمایشگر اصلی و دوم والپیپر جدا انتخاب کنید یا یک تصویر سرتاسری داشته باشید. [نتایج سنجش پردازنده و حافظه و محدودیت‌های آزمون](PERFORMANCE.md) را بخوانید. مصرف واقعی باتری هنوز اندازه‌گیری نشده است.

از [@bootramp](https://github.com/bootramp) ممنونیم که جای خالی پشتیبانی دو نمایشگر را شناسایی کرد و در [درخواست تغییر شمارهٔ ۱](https://github.com/sajadp/deskalive/pull/1) اولین راه‌حل را پیاده کرد. ما این قابلیت را روی کد نسخهٔ ۰٫۳٫۱ بازطراحی کردیم تا هر نمایشگر مقیاس خودش را داشته باشد، رسم روی نمایشگر پوشیده متوقف شود و حالت سرتاسری از سقف حافظهٔ مشخصی پیروی کند.

</div>

## Get started

1. [Download the portable ZIP](https://github.com/sajadp/deskalive/releases/download/v0.6.0/DeskAlive-0.6.0-win-x64.zip), extract it to a permanent folder and open `DeskAlive.exe`. Select **English** in the upper left if needed.
2. Select a wallpaper. Move your pointer across the preview, or drag the sample folders in **Glow Lagoon**, **Polar Light** or **Liquid Glass**.
3. Choose **Activate wallpaper**. Double-click the purple tray icon to reopen settings. Right-click for **Pause**, **Deactivate** or **Quit**.

[Gallery and controls](media/DeskAlive-06.png) · [English guide](Readme-en.txt) · [Build from source](BUILD.md) · [Test report](TESTS.md) · [SHA-256](https://github.com/sajadp/deskalive/releases/download/v0.6.0/SHA256SUMS.txt)

## Ten scenes to try

| Wallpaper | Interaction |
|---|---|
| **Persian Rug** | Move, resize or lift a woven rug. Use the round arrow to unfold and recenter it. |
| **Northern Lights** | Sweep the sky to bend a curtain of light. Skim the lake to send a ripple through its reflection. |
| **Snowfall** | Set wind and snowfall. Shake snow off a window, build a snowman or send the yellow plow across the desktop. |
| **Kitten & Yarn** | Stroke a forehead, toss some yarn, then watch the kitten settle down for a nap. |
| **Glow Lagoon** | Move folders closer to connect their islands. Lead a lantern fish around the coast. |
| **Polar Light** | Aim the lighthouse beam while a dolphin swims its own route and penguins stroll on the ice. |
| **Liquid Glass** | [Use your own photo](media/glass.png) and adjust blur, tint, spacing, refraction and corners. |
| **Milo & Miro** | Pick one character. The eyes move first, then the head follows. Pause for a smile. |
| **Snow Puff** | A little giant holding a heart follows your pointer and blinks. |
| **Firefly Garden** | Brush through the stems. Pause to open a flower, gather fireflies and release a spray of pollen. |

![A selection of characters and landscape animations](media/gallery.webp)

*The demo uses scripted pointer movements, sample folders and a staged Windows desktop. DeskAlive renders the wallpaper reactions. The characters appear individually in the app.*

## Privacy and control

- Wallpaper rendering runs locally. No account or admin privileges needed. The app reads icon positions through Explorer and leaves your files and icon arrangement alone.
- **Launch at sign-in** is off by default. Enabling it requires confirmation and saves the chosen settings and photo path locally. Turn it off before moving the folder.
- After the first manual activation, an active, visible wallpaper automatically sends a fresh random weekly receipt and a first-report flag to the statistics service. Preview alone sends nothing. The local record in %LOCALAPPDATA%\DeskAlive\usage-v1.txt prevents duplicate submissions across restarts. The server sees network addresses during transport. The workflow retains receipts for about three weeks and publishes aggregate counts only. No device ID, file names, cursor positions or performance readings are sent. Rendering still works offline.
- **Check updates** contacts GitHub on demand. Older builds open the latest release page on a second click. Starting with v0.4.0, a second click opens the matching ZIP when available. Quit the old copy before extracting the new one. There is no automatic installer.
- **Auto** selects Eco on battery and Balanced on AC. The CPU and RAM readings in settings are local process samples. CPU is normalized to all logical processors and RAM is the working set.
- **Eco** reduces activity. If the desktop shell is unsupported, the preview remains available. See [testing notes](TESTS.md) for limitations.

## فارسی

<div dir="rtl">

### راه‌اندازی سریع

۱. [فایل ZIP ویندوز ۶۴ بیتی](https://github.com/sajadp/deskalive/releases/download/v0.6.0/DeskAlive-0.6.0-win-x64.zip) را در یک پوشهٔ ثابت از حالت فشرده خارج کن و فایل <bdi dir="ltr">DeskAlive.exe</bdi> را باز کن. برای اجرای والپیپر به اینترنت، حساب کاربری یا دسترسی مدیر نیاز نداری.

۲. از بین ده تم یکی را انتخاب کن. در تالاب و قطب، پوشه‌های نمونه را جابه‌جا کن تا جزیره‌ها به هم وصل شوند. در حالت شیشه‌ای، عکس خودت را انتخاب کن و میزان ماتی، تیرگی، فاصله، شکست نور و گردی گوشه‌ها را تغییر بده.

۳. «فعال‌کردن والپیپر» را بزن. برای باز کردن تنظیمات روی آیکن بنفش کنار ساعت دوبار کلیک کن. با راست‌کلیک می‌توانی انیمیشن را متوقف کنی، والپیپر را غیرفعال کنی یا از برنامه خارج شوی.

### حریم خصوصی و سازگاری

برنامه برای رسم جزیره‌ها مختصات آیکن‌ها را می‌خواند و چیدمان دسکتاپ را تغییر نمی‌دهد. اجرای خودکار پیش‌فرض خاموش است و فقط با تأیید تو فعال می‌شود. در این حالت تنظیمات و مسیر عکس روی رایانهٔ خودت ذخیره می‌شوند. پیش از جابه‌جایی پوشهٔ برنامه، این گزینه را خاموش کن.

پس از اولین فعال‌سازی دستی، وقتی والپیپر فعال و قابل‌دیدن باشد، هر هفته یک کد تصادفی تازه و وضعیت اولین گزارش به‌طور خودکار به سرور آمار ارسال می‌شود. در پیش‌نمایش گزارشی ارسال نمی‌شود. برنامه برای جلوگیری از شمارش تکراری، وضعیت را در %LOCALAPPDATA%\DeskAlive\usage-v1.txt نگه می‌دارد. سرور هنگام اتصال نشانی آی‌پی را می‌بیند. کدها پس از حدود سه هفته پاک می‌شوند و فقط آمار کلی در گیت‌هاب منتشر می‌شود. شناسهٔ دستگاه، نام فایل‌ها، مختصات ماوس و مصرف سیستم ارسال نمی‌شوند. والپیپر آفلاین هم کار می‌کند.

با «بررسی نسخه» ریلیز جدید را پیدا کن. در نسخه‌های قدیمی، کلیک دوم صفحهٔ ریلیز را باز می‌کند. از نسخهٔ ۰٫۴٫۰، اگر فایل نسخهٔ جدید پیدا شود با کلیک دوم می‌توانی ZIP را مستقیم بگیری. حالت خودکار روی باتری به کم‌مصرف برمی‌گردد. اعداد پردازنده و حافظه در نوار بالا مربوط به خود برنامه‌اند.

برنامه به دات‌نت فریم‌ورک ۴٫۸ نیاز دارد. در حالت مستقل، وضوح رندر برای نمایشگرهای بزرگ ممکن است نصف شود. برای دو نمایشگر 4K از حالت مستقل استفاده کن. اگر اتصال به دسکتاپ ممکن نباشد، همچنان می‌توانی از پیش‌نمایش استفاده کنی.

[راهنمای کامل فارسی](Readme-fa.txt) · [تصویر تنظیمات](media/DeskAlive-06.png) · [گزارش مشکل](https://github.com/sajadp/deskalive/issues/new/choose)

</div>

## Feedback

[Report an issue](https://github.com/sajadp/deskalive/issues/new/choose) with your Windows build, display scale, theme and whether you used preview or desktop mode. Hide filenames and private icons in screenshots.

If DeskAlive earned a spot on your desktop, a star helps others find it.

<div dir="rtl">

اگر DeskAlive روی دسکتاپت ماندگار شد، با یک ستاره کمک کن بقیه هم پیدایش کنند.

</div>

Built in C# with WinForms, Win32 and GDI+. The rug patterns and aurora are drawn procedurally.

Created and directed by [Sajad Parvaneh](https://sajadparvaneh.ir/) · Developed with GPT-6.3 Astra

<div dir="rtl">

سازنده، ایده و هدایت پروژه با [سجاد پروانه](https://sajadparvaneh.ir/) است. توسعه با GPT-6.3 Astra انجام شده است.

</div>

[© 2026 Sajad Parvaneh · All rights reserved · تمامی حقوق محفوظ است](COPYRIGHT.md)
