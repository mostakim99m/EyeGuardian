# EyeGuardian

A Windows app that reminds you to rest your eyes. It follows the 20-20-20 rule: a short break with an eye exercise every 20 minutes and a longer rest every hour.

**Download:** https://github.com/mostakim99m/EyeGuardian/releases

## Features

- **Short and long breaks:** a short break (20 s every 20 min by default) with a guided eye exercise, and a long break (5 min every hour) to stand up and rest. All times are adjustable.
- **Gentle warning first:** a small pop-up counts down before each break, with **Start Now** and **Postpone**.
- **Full-screen break:** the break covers every monitor so you actually look away.
- **Strict mode:** limits how often you can postpone and removes *Skip*. Win, Alt+Tab, Alt+F4 and Ctrl+Esc can be blocked during breaks so they can't be bypassed.
- **Sound sets:** Soft Chime, Temple Bell, Marimba, Glass, Digital or Classic Beep for the warning, the start and the end of a break, with a ▶ preview.
- **Smart pausing:** pauses while you are away from the PC (idle detection) and waits while a full-screen app such as a game, video or presentation is running.
- **Tray icon** with a live countdown to the next break and Pause.
- Start with Windows, start minimised to the tray.

## How to use

1. Download **EyeGuardian-Setup-x.y.z.exe** from Releases and run it (no admin rights needed).
   It runs on the .NET Framework 4.8 that is built into Windows 10/11, so there is nothing else to install.
   Windows SmartScreen may warn because the app is not code-signed: **More info › Run anyway**.
2. EyeGuardian starts counting right away. Change the times, strict mode and sounds under **Settings** and press **Save Settings**.
3. Tick **Run at Windows startup** so it is always running. Close the window and it keeps working from the tray.

**Portable:** unzip **EyeGuardian-Portable-x.y.z.zip** anywhere, e.g. `E:\`, and run `E:\EyeGuardian\EyeGuardian.exe`. Settings stay in `%APPDATA%\EyeGuardian`, so the installed and portable versions share them.

## Building

- **On GitHub:** Actions › **Build Windows** › **Run workflow**. The Setup .exe and portable zip appear under the run's Artifacts and, with *Publish a Release* ticked, as a Release. Pushing a tag like `v1.2.1` does the same.
  The version comes from `<Version>` in `EyeGuardian/EyeGuardian.csproj`.
- **On your PC:** install the .NET SDK (`winget install Microsoft.DotNet.SDK.8`) and double-click `build.bat`. It runs the core tests and builds `dist\EyeGuardian\EyeGuardian.exe`.

Built with C# / .NET Framework 4.8 (WinForms). The sounds are generated in code, no sound files needed.

## Privacy

- Everything stays on your PC (`%APPDATA%\EyeGuardian\eyeguardian_config.json`). No internet, no account.

## বাংলায় সংক্ষেপে

চোখ বিশ্রামের রিমাইন্ডার: প্রতি ২০ মিনিটে ছোট বিরতি (চোখের ব্যায়াম) আর প্রতি ঘণ্টায় লম্বা বিরতি দেয়। বিরতির আগে সতর্কবার্তা আসে, তারপর পুরো স্ক্রিন জুড়ে বিরতি। Strict mode-এ বিরতি এড়ানো যায় না। কয়েক সেট শব্দ থেকে বেছে নেওয়া যায়। Releases থেকে Setup .exe নামিয়ে ইনস্টল করুন, অথবা পোর্টেবল zip extract করে চালান।

---

Made by **Mostakim Alam**
