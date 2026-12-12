# 📋 Release History & Build Versioning (`CHANGELOG.md`)

<p align="center">
  <a href="README.md"><b>← [EN] English Home</b></a> &nbsp;•&nbsp;
  <a href="README.vi.md"><b>← [VI] Trang Chủ Tiếng Việt</b></a> &nbsp;•&nbsp;
  <a href="https://github.com/Heagon/plants-vs-zombies-hybrid-remake-android/releases"><b>📦 All GitHub Releases</b></a>
</p>

---

## 🏷️ Build Naming & Traceability Policy · Quy Tắc Đánh Số Bản Build

Every Android APK published from this repository follows a strict, immutable build versioning scheme so users can immediately tell newer builds from older ones, inspect exact fixes, and roll back if needed:

- **APK Filename Format:** `<GameName>-<GameVersion>-<Lang>-B.<major>.<minor>.apk`
  - Example: `PvZ-Hybrid-Remake-0.33-EN-VI-B.0.6.apk`
- **GitHub Release Tag:** `v<GameVersion>-B.<major>.<minor>` (e.g., `v0.33-B.0.6`)
- **Immutable Releases (No Overwriting):** Every new build increments `B.<major>.<minor>` and receives its own dedicated GitHub Release with full changelog, git commit reference, and SHA-256 checksum. Older releases are **never overwritten** (`--clobber` prohibited).

> [!NOTE]
> Every build from **`B.0.1`** through **`B.0.8`** (and all subsequent builds) has its own dedicated GitHub Release, downloadable APK (`PvZ-Hybrid-Remake-0.33-EN-VI-B.<major>.<minor>.apk`), exact SHA-256 checksum, and full changelog for complete traceability and rollback.

---

## [v0.34-B.0.1](https://github.com/Heagon/plants-vs-zombies-hybrid-remake-android/releases/tag/v0.34-B.0.1) · 2026-12-12

- Updated 203 English and Vietnamese translations, including the new Almanac pages and Slot Machine.
- Added a check that reads both language tables directly from an installed APK over ADB.
- [Release details, checksums and device tests](RELEASE_NOTES-0.34-B.0.1.md)

## 📦 Complete `v0.33` Build Timeline (Newest First)

| Build | GitHub Release | Commit | Date (`ICT`) | APK File | Exact Size | SHA-256 | Status |
| :---: | :--- | :---: | :--- | :--- | :---: | :--- | :---: |
| **`B.0.8`** | [`v0.33-B.0.8`](https://github.com/Heagon/plants-vs-zombies-hybrid-remake-android/releases/tag/v0.33-B.0.8) | `main` | `2026-12-05` | [`PvZ-Hybrid-Remake-0.33-CN-EN-VI-B.0.8.apk`](https://github.com/Heagon/plants-vs-zombies-hybrid-remake-android/releases/download/v0.33-B.0.8/PvZ-Hybrid-Remake-0.33-CN-EN-VI-B.0.8.apk) | `386,464,287` B (`368.56 MiB`) | `859515838673f6eabd4b9bc10608ff79e126dab309d0bc345f98be2232c2e256` | Previous stable release |
| **`B.0.6`** | [`v0.33-B.0.6`](https://github.com/Heagon/plants-vs-zombies-hybrid-remake-android/releases/tag/v0.33-B.0.6) | `a030203` | `2026-11-28` | [`PvZ-Hybrid-Remake-0.33-EN-VI-B.0.6.apk`](https://github.com/Heagon/plants-vs-zombies-hybrid-remake-android/releases/download/v0.33-B.0.6/PvZ-Hybrid-Remake-0.33-EN-VI-B.0.6.apk) | `271,190,484` B (`258.63 MiB`) | `e6fdbef1b7cad8a41de22e039101a5715745f6f87be69457976427be1d783dc5` | 🟡 **Superseded** |
| **`B.0.5`** | [`v0.33-B.0.5`](https://github.com/Heagon/plants-vs-zombies-hybrid-remake-android/releases/tag/v0.33-B.0.5) | `de37451` | `2026-11-28` | [`PvZ-Hybrid-Remake-0.33-EN-VI-B.0.5.apk`](https://github.com/Heagon/plants-vs-zombies-hybrid-remake-android/releases/download/v0.33-B.0.5/PvZ-Hybrid-Remake-0.33-EN-VI-B.0.5.apk) | `271,186,389` B (`258.62 MiB`) | `e8cb6e4fda5587524a6a24c14a682ac13c5d5103f03b5452b2151685b45f7dbe` | 🔴 **Superseded** |
| **`B.0.4`** | [`v0.33-B.0.4`](https://github.com/Heagon/plants-vs-zombies-hybrid-remake-android/releases/tag/v0.33-B.0.4) | `c08102e` | `2026-11-28` | [`PvZ-Hybrid-Remake-0.33-EN-VI-B.0.4.apk`](https://github.com/Heagon/plants-vs-zombies-hybrid-remake-android/releases/download/v0.33-B.0.4/PvZ-Hybrid-Remake-0.33-EN-VI-B.0.4.apk) | `271,186,395` B (`258.62 MiB`) | `26752836d14304d2585042b394a4c1c29eeead297912100cf633e519f4834534` | 🔴 **Superseded** |
| **`B.0.3`** | [`v0.33-B.0.3`](https://github.com/Heagon/plants-vs-zombies-hybrid-remake-android/releases/tag/v0.33-B.0.3) | `81c713a` | `2026-11-28` | [`PvZ-Hybrid-Remake-0.33-EN-VI-B.0.3.apk`](https://github.com/Heagon/plants-vs-zombies-hybrid-remake-android/releases/download/v0.33-B.0.3/PvZ-Hybrid-Remake-0.33-EN-VI-B.0.3.apk) | `271,178,196` B (`258.62 MiB`) | `38e6bf73873b514deb5fd0ff1f8a0bceb59a5d17412c2196c91982d8c85025e6` | 🔴 **Superseded** |
| **`B.0.2`** | [`v0.33-B.0.2`](https://github.com/Heagon/plants-vs-zombies-hybrid-remake-android/releases/tag/v0.33-B.0.2) | `966654c` | `2026-11-28` | [`PvZ-Hybrid-Remake-0.33-EN-VI-B.0.2.apk`](https://github.com/Heagon/plants-vs-zombies-hybrid-remake-android/releases/download/v0.33-B.0.2/PvZ-Hybrid-Remake-0.33-EN-VI-B.0.2.apk) | `271,170,011` B (`258.61 MiB`) | `fbd3649e686e59bc0e92f4b7087323e4c00c1e2fea6e193eafaa68223580a3ee` | 🔴 **Superseded** |
| **`B.0.1`** | [`v0.33-B.0.1`](https://github.com/Heagon/plants-vs-zombies-hybrid-remake-android/releases/tag/v0.33-B.0.1) | `332b56d` | `2026-11-27` | [`PvZ-Hybrid-Remake-0.33-EN-VI-B.0.1.apk`](https://github.com/Heagon/plants-vs-zombies-hybrid-remake-android/releases/download/v0.33-B.0.1/PvZ-Hybrid-Remake-0.33-EN-VI-B.0.1.apk) | `423,382,734` B (`403.77 MiB`) | `65348bcf928c91da9cf208d89ecb1ef3ddbb0b9f698939184cecc62799124703` | 🔴 **Superseded** |

The B.0.6 release also includes the [Chinese APK](https://github.com/Heagon/plants-vs-zombies-hybrid-remake-android/releases/download/v0.33-B.0.6/PvZ-Hybrid-Remake-0.33-Chinese-B.0.6.apk) with the Android Sandbox font fix (`414,928,977` B, SHA-256 `3f6dcd4f60544b3fd75d3e05a8c9e2fc5327f5f0129b5983c7f2b1254ec57653`).

---

## 🔍 Per-Build Fix Summary · Chi Tiết Từng Bản Build

### `v0.33-B.0.8` (`2026-12-05`) — Unified All-in-One `CN · EN · VI` + Options 2-Step Language Picker
- Merged **简体中文**, **English**, and **Tiếng Việt** into a single unified APK (`PvZ-Hybrid-Remake-0.33-CN-EN-VI-B.0.8.apk`).
- Replaced separate floating menu/drawer language buttons with an **in-game Options 2-step Language Picker + Confirm/Cancel modal** (`HeagonLangPickerBtn` + `HeagonLangModalLayer`), displaying active language on the button and `✓` on the active option while keeping `PAD`/`操控` touch controls intact.
- Verified on TECNO LG8n (`install -r` save-safe): live `CN -> VI -> EN` switching + Cancel behavior + zero floating language pills ([Release Notes](RELEASE_NOTES-0.33-B.0.8.md)).

### `v0.33-B.0.6` (`2026-11-28` · `a030203`) — Hardware QA Pass (14 Fixes + All 11 Story Notes)
- Fixed Android case-sensitive font error in official `SandboxScreen.tscn` (`SIMHEI.ttf → SIMHEI.TTF`, **`0` `godot:E` errors**).
- Localized all **11 Story Parchment Letters** (`ExperimentalLogNote01`–`10` + `06_2`, total `164 × 2 = 328` WebP textures) with `AwardSettlement` Frame-0 `ImageSprite` swap.
- Added 4 zero-flash IL hooks (**22 total**): `SceneLoadingDefaultView.Timeout`, `SceneLoadingDefaultView._Ready`, `SceneLoading.PublishState`, `SandboxScreen.RefreshState`.
- Translated Daily Challenge metadata/errors, Online Level Preview (`Tags:`, `Uploaded:`), Zen Garden multi-line Sprout sell dialog, Almanac Mechanics sub-page, `Ultimate` (`极限`) HUD suffix, and Progress Recovery dialogs.
- Fixed UI clipping across Almanac side-tabs (`T.Tin`/`Info` & `Skin`), Profile Switcher cloud buttons, Online Level (`Lưu`, `Đến Trang`), Arena (`Thua`/`Loss`), LevelChoose Settings (`Tùy Chỉnh`, `Thường`, `Dạng Lưới [✓]`), Options language row, and hid redundant `ĐK`/`PAD` pill on Main Menu.

### `v0.33-B.0.5` (`2026-11-28` · `de37451`) — Multiplayer Lag/Ping Optimizer + Zero-Flicker Signal Bar
- Added wire-compatible `MultiplayerOptimizer.cs` (`-70%` to `-89.5%` heavy-wave Co-op ping, **100% official v0.33 cross-play**): adaptive `ZombieStateReplicator` (`6.9–11.8 Hz`, batch `40 → 18`), adaptive `CharacterStateReplicator` (`5.0–8.3 Hz`), `CursorReplicator` (`10 Hz`, `8px`, `2.5s`), Host no-echo unreliable forwarding.
- Added zero-flicker `PlayerStatusPanel._UpdateRowData` IL hook + `+136` bare Chinese battle HUD level prefixes (`5,908` extra UI entries).

### `v0.33-B.0.4` (`2026-11-28` · `c08102e`) — 2s Auto-Collect Sun + 35 Chapter Covers + 661 Level Cards
- Added `SunAutoCollector.cs` (auto-collects safe ground sun after `>= 2.0s`, toggleable via `AutoSun:ON` / `Nhặt MT:BẬT`, skips negative/explosive/Brain/remote suns).
- Localized all **35 Chapter Covers** (`153 × 2 = 306` WebP) + all **661/661 Level Cards** (`HeagonLevelPlaque`).
- Completed Multiplayer Lobby/Errors & Star Exchange localization (`DialogBoxTips`/`DialogBoxChoose` source-level + BBCode preservation).

### `v0.33-B.0.3` (`2026-11-28` · `81c713a`) — Per-Hero Grid-Snapped Drag Handles + Compact Main Menu Pill
- Replaced blocking overlay with per-Hero grid-snapped drag handles (multi-Hero, auto-flips below Row 1, **auto-hides when holding seed/shovel/glove** so Seed Bank & Hero upgrades never lock).
- Added compact `VI` / `EN` Main Menu pill + complete Custom Levels, Mod Manager, Help & Daily Challenge UI translations.

### `v0.33-B.0.2` (`2026-11-28` · `966654c`) — APK Size, Preload & CPU Optimization
- Reduced APK size by **`-35.8%`** (`394.97 → 253.48 MiB`) via 1,643 lossless-alpha WebP `.ctex` re-encoding, single shared `878 KB` ZSTD-19 font (`-95.9%`), and DEFLATE L9.
- Added `FastResourceLoader.cs` (`-26.3%` preload wall time) and `SceneTree.NodeAdded` zero-sweep UI registry (`-29.4%` idle menu CPU).

### `v0.33-B.0.1` (`2026-11-27` · `332b56d`) — Initial Bilingual Android Release
- First unified **EN + VI + 中文** Android APK (`com.pvzh.rmk`, Godot 4.7 + .NET 9 ARM64) with `3,955` native `OptimizedTranslation` entries, `PvZ2-VH Bold` Vietnamese Unicode font, and initial Mobile Touch Assist (`D-Pad`, `× CANCEL`, Hammer snap, Sandbox R-Click, `0.42s` double-tap).

---

## 👥 Credits & Official Sources · Bản Quyền & Tác Giả Gốc
- **Original Game (*植物大战僵尸：杂交版重制版* / *PvZ Hybrid Remake*):** https://www.pvzhe.com/ · **潜艇伟伟迷** (https://space.bilibili.com/97213827) · **虚无今天摸鱼 (`xvwugame`)** (https://space.bilibili.com/188860676) · **一只吴铭仕哒** (https://space.bilibili.com/102697920)
- **Full Credits & Trademark Disclaimer:** **[`CREDITS.md`](https://github.com/Heagon/plants-vs-zombies-hybrid-remake-android/blob/main/CREDITS.md)** (*Plants vs. Zombies* © **Electronic Arts Inc. / PopCap Games**, 100% free & non-commercial).
