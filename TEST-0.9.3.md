# Windows 0.9.3 checks

0.9.2 was a local test build. Its [earlier measurements](TEST-0.9.2.md) describe that build only. This update changes the audio capture path, scheduling, image presentation and window kitten.

## What ran

- `.\build.ps1 -Test` passed locally on Windows 10 x64. All ten suites ran. The tests use isolated settings, synthetic windows and simulated displays.
- MotionTests feeds 70, 800 and 7800 Hz into the production filter, checks band dominance and decay, then checks light, silence, Eco wake-up and switching away from Northern Lights. The capture checks exercise a hidden wallpaper window.
- CursorTests checks 960 unoutlined frames of the new window kitten, including both sides of the window, play, affection and sleep. Separate cursor tests cover 2,400 raw poses, 2,400 outlined sprites and 2,960 fall frames.
- The [15-second preview](media/previews/sky-kitten.mp4) uses the Windows renderer. Its window, timing and frequency values are scripted. It has no recorded audio.

## Windows device check

During development, a short local check opened the default render loopback and microphone with permission. Both provided samples. Only playback drove the sky for this check, with a stationary pointer. Three short test tones gave these results in a sampled region of the sky. Values are mean green channel readings on a 0–255 scale.

| Signal | Peak | Pause |
|---|---:|---:|
| 115 Hz | 141.36 | 35.12 |
| 690 Hz | 135.56 | 35.39 |
| 3700 Hz | 116.40 | 33.20 |

This check preceded the final presentation optimization. The microphone check confirmed a signal only. It did not measure microphone-to-screen timing. No samples were saved or sent.

## Additional signal checks

The [Windows packaging job](https://github.com/sajadp/deskalive/actions/runs/52382771224) ran the same ten test suites. A separate local check on the release source kept the cursor still for 140 simulated ticks at 50 ms each. It fed 48 kHz stereo float playback and 44.1 kHz mono 16-bit input through the band filters, source mix, pulse model and 1080p renderer. Each trial used 300 ms of a test tone and 1,200 ms of silence. All 18 combinations passed (70, 800 and 7800 Hz × playback, microphone and both × normal and Eco). The expected band led in every case. The first sampled frame reached 106–135 on the green channel, then dropped to 31–33 after silence. These are synthetic inputs. They do not measure device latency.

## Rendering

One Windows 10 host, six logical processors, ten warm-up frames and 120 paced frames at 33 ms per frame per size. The window stayed hidden. Synthetic input drove the final sky rendering path. CPU is process time divided by wall time and logical processor count.

| Hidden window | Direct2D calls completed | Mean compute | Mean present call | Process CPU |
|---|---:|---:|---:|---:|
| 1920 × 1080 | 120/120 | 3.87 ms | 0.50 ms | 1.31% |
| 3840 × 2160 | 120/120 | 4.72 ms | 0.57 ms | 2.17% |

These short observations exclude desktop composition, device capture and competing applications. The presentation call can return while the GPU is still working. Visible frame rate, end-to-end delay, battery life, a physical 4K or multi-monitor setup, Task View and Windows 11 hardware remain unverified. The production MSI was not installed on the user's system.
