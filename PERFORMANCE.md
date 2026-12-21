# Two-display preview • CPU, RAM and test limits

**Local development measurements.** The baseline was v0.3.1. The revised measurements predate the final 0.4.0 build and its Firefly Garden changes. These two-display figures come from a scripted, offscreen run of Glow Lagoon on Windows 10 x64. Physical dual-display support and battery life are still unverified.

<div dir="rtl">

## نتیجه به زبان ساده

این آزمایش روی یک رایانه با ویندوز ۱۰ و یک نمایشگر انجام شده است. دو نمایشگر را در برنامه شبیه‌سازی کردیم. اعداد از پردازش در حال اجرا به دست آمده‌اند. مصرف واقعی دو مانیتور، پردازندهٔ گرافیکی و باتری هنوز اندازه‌گیری نشده است.

با حرکت ماوس روی نمایشگر اصلی، تم تالاب در حالت مستقل به‌طور میانگین ۰٫۵۴٪ از ظرفیت پردازنده و حدود ۱۰۲ MiB از حافظهٔ مقیم را مصرف کرد. در همان آزمون با کد اولیهٔ درخواست تغییر، مصرف ۱٫۱۳٪ و حدود ۱۰۲ MiB بود. در حالت سرتاسری مصرف پردازنده هنگام حرکت از ۰٫۷۶٪ به ۰٫۹۵٪ رسید. در حالت پوشیده، تعداد به‌روزرسانی‌های تصویر صفر بود ولی حافظه برای نمایش مجدد حفظ شد. این مقایسه کوتاه است و دربارهٔ عمر باتری یا همهٔ تم‌ها نتیجهٔ قطعی نمی‌دهد.

سقف ۹۶ MiB برای سه تصویر اصلی هر صحنه است. دو تصویر 4K در حالت سرتاسری پیش از تخصیص رد می‌شوند. حالت مستقل دو صحنهٔ جدا دارد و ممکن است مجموع مصرف آن همچنان بالا باشد.

ویندوز روی این رایانه وجود باتری را گزارش نکرد. آزمون شبیه‌سازی‌شده بررسی می‌کند که در حالت خودکار با قطع برق، حالت کم‌مصرف انتخاب شود و با روشن شدن ذخیرهٔ باتری، انیمیشن‌ها متوقف شوند. برای سنجش تغییر شارژ به آزمایش روی لپ‌تاپ نیاز داریم.

</div>

## Measured results

Each cell is **CPU as a percentage of total logical processor capacity / mean process working set in MiB**. Updates count nonempty renderer updates summed across scenes, averaged across the two runs. A covered window can keep its memory resident without producing frames.

| Build and layout | Idle | Moving | Covered | Updates in each phase |
|---|---:|---:|---:|---:|
| v0.3.1 single | 0.238% / 74.52 | 0.996% / 76.11 | 0.238% / 76.22 | 0 / 129 / 0 |
| Candidate single | 0.260% / 75.01 | 0.650% / 76.57 | 0.282% / 76.73 | 0 / 129 / 0 |
| PR #1 independent | 0.521% / 100.66 | 1.127% / 102.38 | 0.195% / 102.45 | 127.5 / 257 / 0 |
| Candidate independent | 0.238% / 100.39 | 0.542% / 102.16 | 0.282% / 102.36 | 0 / 129 / 0 |
| PR #1 span | 0.195% / 100.17 | 0.758% / 102.14 | 0.173% / 102.47 | 0 / 128.5 / 0 |
| Candidate span | 0.152% / 100.15 | 0.954% / 102.13 | 0.174% / 102.47 | 0 / 129 / 0 |

[Raw phase results](measurements/dual-display.csv) include per-run times, sample counts, mean private bytes expressed in MiB, peak sampled working set and updates. The peak is a sampled maximum. Working set includes shared pages. Private memory measures private committed bytes.

- In the PR, a pointer on the primary could keep the other lagoon moving toward an out-of-bounds target. The candidate holds the last local pointer on the inactive screen. In this workload the second scene settled. The PR averaged 257 moving updates across both scenes and the candidate averaged 129.
- The candidate used more moving CPU in Span in this sample. Its covered CPU also rose in the independent case. Two short runs cannot establish a general speedup or regression. The small single-display differences may reflect sampling and scheduling noise.
- There is no v0.3.1 dual row because its activation code rejects two displays. The PR and candidate comparison uses equal 100% scaling to isolate redraw behavior. The separate coordinate tests exercise mixed DPI.

## What was measured

Windows 10 build 19045 x64, 6 logical processors, one physical 1920 × 1080 display at 96 DPI. The reference versions are [v0.3.1 source](https://github.com/sajadp/deskalive/commit/825f7336ad2c7ad7b0988fd28dafc6b3e29ba13d) and [the original PR head](https://github.com/sajadp/deskalive/pull/1/commits/3c457176a93e5da832bb0fca231c920f7f39fbb1). The candidate was measured during development. Later changes concern setup, cleanup, error handling and tests.

- One fresh process per layout per repeat. Two repeats, the second in reverse order. Balanced mode, 20 synthetic icons per 1920 × 1080 screen. Dual screens were side by side with the secondary on the left. Span used one 3840 × 1080 scene.
- Each process warmed up for 3.5 seconds, then ran 6 seconds of idle, 6 seconds of scripted movement on the primary and 6 seconds of simulated full cover. CPU = process CPU time delta divided by elapsed time and six logical processors. Memory sampling occurred at roughly 240–300 ms intervals.
- The harness compiles test copies of each build. It redirects user paths to a fresh directory and supplies the pointer to the same timer tick code. Visibility is injected. It uses the renderer and frame scheduling but excludes actual Explorer icon reads, coverage detection, DPI probing during measurement, native layer presentation, DWM, GPU and battery discharge. The process includes a hidden form, the catalog and the sampler. No live wallpaper was changed.
- The real-time monitor layout, mixed-scale Explorer icon offsets, native composition, power use and sustained stability must be tested separately. [Physical release checklist](TESTS.md).

## Battery status

Windows reported AC power and NoSystemBattery on this machine. Automated tests inject AC, battery and Battery Saver states into the app's power policy. They check automatic Eco selection, preserving manual mode, the pause flag and returning to automatic Balanced. There are no watt-hour or runtime estimates.

## Memory guard

The estimate for the three 32-bit bitmaps is width × height × 12 bytes. Span includes empty pixels between offset displays. The allowed maximum is 8,388,608 pixels (96 MiB). Two adjacent 3840 × 2160 displays would require 199,065,600 bytes or about 189.84 MiB for these three images alone. The planner rejects this request before allocating wallpaper surfaces. The gallery and independent selection remain available.

Each independent display has its own budget. Two independent 4K scenes can still require about 189.84 MiB for their six images in total, plus runtime, native surfaces, masks, thumbnail and photo buffers. These numbers are calculated sizes. There was no physical dual-4K measurement.

## Reproduce locally

On Windows x64 with .NET Framework 4.8, provide reviewed source snapshots at the two commit IDs above in separate directories. The benchmark compiles code from those directories. Use trusted copies. Run from the candidate directory.

```powershell
.\build.ps1 -Test
.\Measure-Displays.ps1 -Baseline .\test-main -OriginalPR .\test-pr-1 -Milliseconds 6000 -Repeats 2
```

The runner prints a unique local CSV path. It never activates the desktop layer. The raw data in this branch was recorded using the parameters above. The benchmark uses only the lagoon, so other worlds and user photos may have different costs.
