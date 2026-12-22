# DeskAlive 0.5.0 · Snowfall performance and four-paw animation

## آزمون واقعی روی دسکتاپ

روی ویندوز ۱۰، یک نمایشگر ۱۹۲۰×۱۰۸۰ با مقیاس ۱۰۰٪ و شدت برف ۸۵٪، پنجرهٔ معمولی آزمایشی با کد جابه‌جا شد. در تصویر واقعی برف از لبه جدا شد و جلوی پنجره پایین آمد. ماشین زرد از راست به چپ درست بالای تسک‌بار در مرز ردیف ۱۰۴۰ حرکت کرد و رد تیغه روی برف دیده شد. در این آزمون برف‌روب با فراخوانی کنترل خود برنامه به حرکت درآمد.

اجرای نسخهٔ قبلی و جدید در دو نوبت مشابه حدود ۲۸ ثانیه‌ای انجام شد. والپیپر قبلی زیر لایهٔ آزمایشی باقی ماند. داده‌ها به فرایند لایهٔ آزمون مربوط‌اند و هزینهٔ پردازش کل سیستم را نشان نمی‌دهند. نرخ زیر دفعات به‌روزرسانی صحنه در موتور برنامه است. نرخ واقعی نمایش فریم‌ها در کارت گرافیک جداگانه اندازه‌گیری نشده. پنجرهٔ اصلی کاربر، آیکن‌ها و تنظیمات اجرای خودکار تغییری نکردند.

## Live Windows desktop comparison

| Workload | Build | Scene updates/s | Median gap | 95th percentile gap | CPU | Mean working set |
|---|---|---:|---:|---:|---:|---:|
| Stationary pointer and test window | Previous | 4.5 | 203 ms | 438 ms | 2.87% | 97.74 MiB |
| Stationary pointer and test window | Revised | 19.4 | 47 ms | 93 ms | 1.46% | 97.87 MiB |
| Moving test window | Previous | 2.8 | 328 ms | 797 ms | 1.80% | 97.89 MiB |
| Moving test window | Revised | 20.0 | 47 ms | 78 ms | 1.46% | 98.57 MiB |
| Entire run | Previous | 4.0 | 235 ms | 391 ms | 2.54% | 98.20 MiB |
| Entire run | Revised | 17.8 | 47 ms | 79 ms | 1.98% | 98.98 MiB |

The revised plow crossed the screen in about 11.6 seconds. Its active interval averaged 21.1 scene updates/s, 2.89% CPU and 99.51 MiB. In the center strip, cropped screen samples tracked the yellow cab from x=1361 to x=554. Paired snow samples averaged 229 bright pixels ahead and 21 behind the blade. The previous build had not finished a full sweep at the end of its run. The data do not establish a CPU improvement during the sweep alone.

The first check observed the existing desktop process without replacing its wallpaper. For a matched comparison, a separate host loaded each x64 application assembly and attached its real wallpaper layer to Explorer with a temporary profile. The original process stayed underneath during both runs. The new assembly used the revised rendering code before regeneration of the gallery thumbnails. The packaged build then passed the full build and preview checks. No production usage requests were sent by the test host. A second process moved an actual foreground window by changing its position programmatically and read cropped screen pixels. The recording of the plow follows those sample times. The kitten clip is a rendered preview with scripted pointer input.

CPU is the change in process CPU time divided by elapsed time and six logical processors. RAM is the arithmetic mean of sampled working set. Rates use the scene render counter, excluding repeated samples of the same frame for gap calculations. The timing logs use a common elapsed millisecond axis with the first external process sample at zero. Negative times precede measurement. The external logs label the interval after the manual trigger as plow. Use the internal plowing flag for actual vehicle motion. A single short run per build cannot guarantee performance on other hardware or measure total battery draw.

- [Previous process samples](measurements/live-control-samples.csv) and [previous frame timing](measurements/live-control-timing.csv)
- [Revised process samples](measurements/live-faster-samples.csv) and [revised frame timing](measurements/live-faster-timing.csv)

## Automated checks

- Windows 10 Pro build 19045, x64. One attached 1920 × 1080 screen probed at 96 DPI. Ran build.ps1 -Test and the preview-only Acceptance harness. These regression checks run in isolation from the live desktop test. The build completed with no C# warnings.
- The smoke suite exercised the first frame and bounded updates in 99 cases across eight gallery scenes including both human characters. Sizes were 800 × 600, 1366 × 768, 1200 × 1200, 1080 × 1920, 2160 × 3840, 5120 × 1440, 2560 × 1440, 3840 × 1080, 1920 × 2160, 3440 × 1440 and 3840 × 2160.
- 51 display checks covered negative origins, DPI differences, role changes, hot-plug simulation, independent visibility, saved profiles and rejection of oversized Span. Seven sizes up to 7680 × 4320 and 4320 × 7680 were mapped at 100, 125, 150, 175, 200, 250 and 300 percent. The 5K and 8K checks exercised planning and coordinate mapping. Large independent scenes may use half dimensions. The three main bitmaps are capped at 96 MiB per scene. Other allocations are additional.
- 90 world checks included wind reversal, density isolation, slow movement, brushing, stacking, fall on minimize, plow tracks, replenishment, lighting fades, petting, sleep, toss and restart. New assertions cover merged damage regions, the four paw lifts, the sleeping pose and yarn clearance. Legacy helper tests include preset parsing and audio math. The current UI has no world editor, audio capture or weather lookup.
- A separate transparent, non-activating Win32 test window outside the visible desktop moved 97 pixels right and 21 down. The measured snow depth at the same relative position fell from 8.44 to 0.84 pixels. The model released 82 grains and detected spill across the native window boundary.
- The preview harness performed 24 checks including all eight tiles, individual character choice, a generated photo, five glass sliders, language, power controls, startup default and no wallpaper attachment. Existing tests also covered update response parsing and statistics scheduling without live requests.

## Before a public release

Repeat on Windows 11, mixed-DPI physical displays, different taskbar layouts, and integrated and discrete GPUs. Check dragging by hand, overlapping windows, full-screen transitions, desktop input and resume after sleep. Measure CPU, GPU, power and foreground application responsiveness over longer sessions. This local build is unsigned.
