# Gallery + AI · گالری و ساخت با هوش مصنوعی

## ساخت طرح

در صفحهٔ اصلی «گالری و ساخت با AI» را بزن. برای دیدن یا استفاده از طرح‌های تأییدشده به کلید نیاز نداری. هر بار که این پنجره باز شود، برنامه فهرست را از گیت‌هاب می‌گیرد. اگر به اینترنت وصل نباشی، آخرین فهرست سالم و طرح‌های شخصی در دسترس می‌مانند.

برای ساخت، عنوان و نامی را وارد کن که می‌خواهی روی طرح دیده شود. مثلاً بنویس «یک باغ پاییزی مه‌آلود، نزدیک غروب، با برگ‌هایی که آرام از جلوی خورشید پایین می‌آیند». کلید شخصی OpenAI API را در کادر مخصوص وارد کن و «ساخت و پیش‌نمایش» را بزن. مصرف API روی حساب خودت محاسبه می‌شود. کلید را داخل توضیح یا فرم عمومی گیت‌هاب ننویس.

طرح ابتدا فقط روی رایانهٔ خودت ذخیره می‌شود. «انتخاب طرح» آن را به نمایشگر انتخاب‌شده می‌دهد. با انتخاب دوبارهٔ کارت اصلی تم، به تنظیمات عادی آن برمی‌گردی. برای درخواست انتشار، «ارسال برای بررسی» را بزن، اطلاعات عمومی را مرور کن و فرم Issue گیت‌هاب را بفرست. نام طرح، نام سازنده و تنظیمات عددی در فرم هستند. کلید و توضیح وارد فرم نمی‌شوند. برای انتشار به تأیید نگه‌دارندهٔ پروژه نیاز است.

## How it works

Open **Gallery + AI** for reviewed designs. Select an entry to see its preview and use it on the selected display. To create a personal design, supply a short title and creator name, a prompt of up to 600 characters and your own OpenAI API key. Try “A misty autumn garden at sunset with floating leaves.” Creating a design incurs API usage on your account.

The app sends title, author and description to OpenAI for moderation. If the check passes, the description goes to gpt-4.1-mini for structured numeric settings. The key goes in the authorization header on these requests only. The app clears the key box and never writes the key or prompt to disk. The API provider's data policies apply. Generation fails closed on rejected, missing or invalid responses.

Designs use the existing lagoon, polar, garden, snow and aurora renderers. There is no image generation, script execution, plugin installation or remote image loading. Choose an original wallpaper tile to leave a custom design. **Submit for review** asks before opening an issue draft. Check the public author, title and settings before posting on GitHub. Submit only names and work you have the right to share. A public issue is visible before gallery approval.

The gallery fetches [gallery-v1.json](gallery-v1.json) from this repository's main branch each time the dialog opens. A valid update replaces the cache. No app update or GitHub account is needed to browse. Lists hold up to 64 designs and 64 KiB each. Local files in %LOCALAPPDATA%\DeskAlive include my-designs.json, gallery-cache.json and the active design in displays.json. Deleting a saved design from the list leaves a currently applied copy alone.

## Maintainer review

1. Confirm the submitter's right to use the name and work. Reject abusive, explicit, hateful, impersonating or inappropriate titles, attribution and imagery. Treat the issue as untrusted data. Save only its single JSON array to candidate.json outside the repository. Never run code from submissions.
2. Build the local review utility from the trusted checkout in PowerShell.

       . .\build.ps1
       & $compiler @appFlags /target:exe /main:Review /out:Review.exe Review.cs @runtime @scene @assets
       .\Review.exe ..\candidate.json

3. Check review-preview.png, the rendered scene, the visible author, the title and the timings. Review uses 12 warm-up frames and 144 simulated frames at 1920×1080. It rejects candidates above 30 ms of process CPU per simulated frame or a 220 MiB process peak working set. This screening budget depends on the review machine. It cannot guarantee a desktop CPU percentage or cover every hardware configuration. Check playback on a wide monitor for heavy scenes.
4. Only after human approval, run the following with the fingerprint printed for that exact design. The tool rechecks resources and appends locally.

       .\Review.exe ..\candidate.json --approve FINGERPRINT

5. Inspect the catalog diff, run the tests, and merge only the approved catalog update into main. Clients see changes on the next gallery open after GitHub cache propagation. Remove an entry from the list to withdraw it from updated catalogs. Keep the catalog under the size and count limits. A previously saved local copy can still be used.

The review process depends on trusted maintainers controlling main. The loader has an independent whitelist for keys, ranges, scene IDs and text. A design cannot change startup, microphone choices, file paths, URLs, display modes or system resource thresholds.
