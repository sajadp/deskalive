# DeskAlive for Mac

Toss a ball of yarn to a kitten. Skim the lake under the northern lights. Or give the folders on your desktop their own islands.

**11 interactive wallpapers · Apple silicon and Intel · English and فارسی**

> **0.1.4 is source only.** The Universal app passed the Intel tests. Native Apple silicon verification is pending. The download below is still 0.1.3. It does not include the new audio and kitten features.

**[Download the published preview · 0.1.3](https://github.com/sajadp/deskalive/releases/download/macos-v0.1.3-preview.1/DeskAlive-macOS-Preview.zip)** &nbsp; · &nbsp; [Verify the ZIP](https://github.com/sajadp/deskalive/releases/download/macos-v0.1.3-preview.1/SHA256SUMS.txt) &nbsp; · &nbsp; [Release notes](https://github.com/sajadp/deskalive/releases/tag/macos-v0.1.3-preview.1) &nbsp; · &nbsp; [فارسی](#فارسی)

> **Before you download**
> This preview targets macOS 13 or later. It has a local test signature and hasn’t been signed with an Apple Developer ID or notarized by Apple. Gatekeeper may block it. Keep macOS security protections enabled. [How Apple checks downloaded apps](https://support.apple.com/en-us/102445)

![DeskAlive for Mac with Kitten & Yarn selected, the Toss yarn button and the display picker](../media/Mac-Studio.png)

*The Mac app running on GitHub’s Intel test machine. You can try a scene in Studio before it takes over your desktop.*

## Meet the new cast

Open **Desk Pals** and choose one character. The thirsty bear stays in the lower-right corner. Click the bear for a big sip. The capybara, chick and coffee cat start in the middle. Drag the body to place it, then watch it take a few small steps near that spot. Each display remembers your placement. Milo and Miro have new outfits. In Snowfall, a plow clears the bank automatically. If your previous wallpaper was Snow Puff, the bear will appear in its place.

**In development for 0.1.4** · Turn on Window kitten in Studio to watch a black kitten pad along the work area, leap, climb the front window, play with yarn and curl up. Move the pointer close for hearts. Open Northern Lights to choose Mac audio, microphone or both. Bass, mids and treble brighten different parts of the sky and its reflection.

**Other interactions** · Click the black cat to spill its coffee. A short left click makes the hen and duck bend down to peck. Drag and they hold on with their beaks. Right-click for a wing tap, or move quickly to see them flap. Trace a fast circle to send any pet tumbling onto its back. With effects on, a double-click sends hearts.

Open **Cursor pet** and choose a cat, dog, rabbit, octopus, duck, hen or sheep. Enable **Show across apps** and choose **Save and activate**. Scroll to roll, drag for a helping paw, or start typing to bring out a tiny keyboard. The companion starts off and can run independently of your wallpaper. Its typing reaction uses elapsed time since key activity. It does not read key codes or text.

[Watch the cursor pets · 24 seconds](https://raw.githubusercontent.com/sajadp/deskalive/main/media/previews/cursor-pets.mp4) · Staged with the Windows renderer. macOS uses the same motion rig with native drawing.

## Start with a little movement

1. Open `DeskAlive-macOS-Preview.zip`, move **DeskAlive** to Applications and open it. The same app runs on both Mac architectures.
2. Pick a display at the top. Choose **Kitten & Yarn**, move the pointer over the kitten’s head, then click **Toss yarn** in Studio.
3. Select **Activate wallpaper**. The wallpaper sits behind Finder icons. Desk Pals handles clicks and drags over the character’s body. Keep icons clear of that spot. Close Studio and use the menu bar icon to reopen it, pause, deactivate or quit.

| Persian Gulf | Northern Lights | Liquid Glass |
|:---:|:---:|:---:|
| ![Two islands placed using sample icon coordinates](../media/Mac-Gulf.png) | ![Green and violet light reflected in a lake](../media/Mac-Aurora.png) | ![Frosted glass panels over a snowy village](../media/Mac-Glass.png) |
| Place islands under your icons. | Move across the water to bend the reflection. | Choose **Photo…** to use your own background. |

These frames come from the Mac renderer. The islands use sample icon positions. The glass example uses a bundled image.

**Give each display its own rhythm.** Pick a scene for the day and another for the night in Settings. Choose their start times for each display. Turn on **Always use Eco** if you prefer less motion. Launch at login is off by default.

## Privacy and weekly activity

- **Offline wallpapers.** All 11 scenes are bundled. All scenes can run without an account or audio permissions. Sound response starts off. Selecting Mac audio uses ScreenCaptureKit and requires the system screen and audio recording permission. Only an audio output is registered. Selecting Microphone requests microphone access. Buffers are analyzed in memory for three level values. No sound or images are saved or sent by the audio feature. Turn it off in Northern Lights. Audio stops when the scene is paused or hidden. Microphone modes require selection again after launch.
- **Weekly activity in 0.1.4.** Studio explains this before the first activation. Preview alone sends nothing. With an active, visible wallpaper, the app automatically reports the platform (macOS), a first-report flag and a random receipt that changes each Monday UTC. Offline use still works. A retry in the same week reuses the receipt. The service sees your connection IP. Receipts expire after about three weeks. Only [aggregate counts](https://github.com/sajadp/deskalive/blob/main/STATS.md) are public. No device ID, file names or screenshots are sent. The [older 0.1.0 build](https://github.com/sajadp/deskalive/releases/tag/macos-v0.1.0-preview.1) sends no usage reports.
- **Finder alignment is optional.** In Persian Gulf, Glow Lagoon or Polar Light, click **Align with Finder** to request icon positions once. macOS may ask for Automation permission. DeskAlive keeps up to 80 positions per display in memory. It doesn’t request file names or move files. After rearranging icons, click again to refresh or choose **Original layout** to clear the alignment.
- **Your photos stay local.** DeskAlive remembers the path to the background you choose. Exported Mac presets omit photo paths and login settings.

## How the preview was tested

The [Intel build and tests](https://github.com/sajadp/deskalive/actions/runs/52378608146/job/162013310364) ran the app and verified the test signature. Apple silicon capacity has delayed the native arm64 tests. Automated tests cover simulated input, the coffee splash and per-display placement. Physical multi-monitor setups and dragging windows on a real Finder desktop still need hands-on testing.

The preview scales its animation budget on battery. The Intel tests include three synthetic frequency bands, a pause, a scripted climb and the English and Persian controls. Real Mac audio and permissions still need hands-on testing. Short synthetic samples on hosted Macs do not establish laptop battery life or physical multi-monitor behavior. Finder alignment used sample coordinates. Feedback on Finder, Spaces, external displays and macOS 13–14 is especially useful.

<details>
<summary>Check the download and inspect the source</summary>

Download [SHA256SUMS.txt](https://github.com/sajadp/deskalive/releases/download/macos-v0.1.3-preview.1/SHA256SUMS.txt) into the same folder as the original ZIP. In Terminal, open that folder and run

```sh
shasum -a 256 -c SHA256SUMS.txt
```

A matching file prints `DeskAlive-macOS-Preview.zip: OK`. The checksum checks file integrity. Apple signing and notarization are separate checks.

[Source for 0.1.4](https://github.com/sajadp/deskalive/tree/macos/0.1.4/macOS) · [Build and test instructions](https://github.com/sajadp/deskalive/blob/macos/0.1.4/macOS/Testing.md)

</details>

## Coming from Windows?

The Mac preview uses Swift, SwiftUI, AppKit and Core Animation. Some interactions differ. Position the Persian rug in Studio and hover over a corner to fold it. Snow stays inside the wallpaper. Video export and a single wallpaper spanning multiple screens are currently available on [Windows](https://github.com/sajadp/deskalive/tree/main) only.

[**Report a Mac issue**](https://github.com/sajadp/deskalive/issues/new?title=%5BMac%200.1.4%5D%20) with your Mac model, macOS version, display count and what happened in Studio or on the desktop. Please hide personal files in screenshots.

## فارسی

<div dir="rtl">

پیش‌نمایش DeskAlive برای مک ۱۱ والپیپر تعاملی دارد. همهٔ محیط‌ها آفلاین و بدون حساب کاربری کار می‌کنند. نسخهٔ هدف macOS ۱۳ به بالاست. از نسخهٔ ۰٫۱٫۴ فعلاً فقط کد منتشر شده است. آزمون اینتل موفق بوده و آزمون اپل سیلیکون در انتظار دستگاه است. فایل دانلود فعلی ۰٫۱٫۳ است و تغییرات جدید شفق و پیشی را ندارد.

در «رفقای میز» یکی از چهار شخصیت را انتخاب کن. خرس پایینِ سمت راست می‌ماند و با کلیک یک جرعهٔ بزرگ می‌نوشد. کاپیبارا، جوجه و گربهٔ قهوه‌خور از وسط صفحه شروع می‌کنند. بدن هرکدام را با ماوس بکش و جای دلخواهت رها کن. جای آن‌ها برای هر نمایشگر جدا ذخیره می‌شود. این کارت جایگزین غول برفی شده است. در «همراه ماوس» یکی از هفت حیوان را انتخاب کن، «نمایش روی برنامه‌ها» را روشن کن و «ذخیره و فعال‌سازی» را بزن. همراه مستقل از والپیپر کار می‌کند. واکنش به تایپ فقط از زمان آخرین ورودی استفاده می‌کند و متن تایپ‌شده را نمی‌خواند.

روی گربهٔ سیاه کلیک کن تا قهوه‌اش بریزد. مرغ و اردک با کلیک چپ به زمین نوک می‌زنند و موقع کشیدن با نوک می‌گیرند. با راست‌کلیک از بالشان استفاده می‌کنند. ماوس را تند حرکت بده تا پر بزنند. یک دایرهٔ سریع بکش تا همراهت به پشت بیفتد. اگر افکت‌ها روشن باشند، با دوبار کلیک برایت قلب می‌فرستد.

در کد آزمایشی ۰٫۱٫۴ «پیشی پنجره‌ها» را روشن و والپیپر را فعال کن. پیشی از لبهٔ پنجره بالا می‌رود، بازی می‌کند و می‌خوابد. برای واکنش شفق، صدای مک، میکروفون یا هر دو را انتخاب کن. نور سه بخش آسمان با بم، میانی و زیر تغییر می‌کند. صدا پیش‌فرض خاموش است. صدای مک به مجوز صفحه و صدای سیستم نیاز دارد و صدای محیط به مجوز میکروفون. فقط صدا در حافظه پردازش می‌شود. هیچ تصویر یا صدایی ذخیره یا فرستاده نمی‌شود.

در نسخهٔ ۰٫۱٫۴ قبل از اولین فعال‌سازی، برنامه دربارهٔ گزارش هفتگی توضیح می‌دهد. پیش‌نمایش به‌تنهایی گزارشی نمی‌فرستد. وقتی والپیپر فعال و قابل‌مشاهده باشد، نام سیستم‌عامل، اولین گزارش بودن و یک کد تصادفی هفتگی به‌صورت خودکار ارسال می‌شوند. کد هر دوشنبه به وقت جهانی عوض می‌شود و بعد از حدود سه هفته از سرور حذف می‌شود. سرور هنگام اتصال نشانی آی‌پی را می‌بیند. شناسهٔ دستگاه، نام فایل و تصویر صفحه ارسال نمی‌شود. فقط مجموع آمار عمومی است. نسخهٔ ۰٫۱٫۰ گزارش فعالیت ندارد.

**[دانلود مک ۰٫۱٫۳ برای هر دو نوع پردازنده](https://github.com/sajadp/deskalive/releases/download/macos-v0.1.3-preview.1/DeskAlive-macOS-Preview.zip)** · [بررسی سلامت فایل](https://github.com/sajadp/deskalive/releases/download/macos-v0.1.3-preview.1/SHA256SUMS.txt)

برنامه هنوز امضای رسمی توسعه‌دهنده و تأیید اپل را ندارد و ممکن است مک جلوی اجرا را بگیرد. تنظیمات امنیتی را روشن نگه دار.

فایل فشرده را باز کن، DeskAlive را به پوشهٔ Applications منتقل کن و برنامه را باز کن. زبان فارسی را از بالای پنجره انتخاب کن. اول در «پیشی و کاموا» دکمهٔ «پرتاب کاموا» را امتحان کن. بعد از فعال‌سازی، از آیکن نوار منوی مک می‌توانی برنامه را متوقف کنی یا والپیپر را برداری.

در تم‌های جزیره‌ای، «هماهنگی با Finder» اختیاری است. هر بار فقط جای آیکن‌ها را می‌خواند. بعد از جابه‌جایی آیکن‌ها دوباره دکمه را بزن. چیدمان چند نمایشگر واقعی و مصرف باتری هنوز نیاز به تست دارند.

</div>

Created by [Sajad Parvaneh](https://sajadparvaneh.ir/) · [Copyright](../COPYRIGHT.md) · [DeskAlive for Windows](https://github.com/sajadp/deskalive/releases/latest)
