# Plants vs. Zombies: Hybrid Remake `v0.33` (`B.0.8`) — All-in-One Tri-Lingual Android APK (`CN + EN + VI`)

Unified **All-in-One (`简体中文` + `English` + `Tiếng Việt`)** release (**Build `B.0.8`**) of **Plants vs. Zombies: Hybrid Remake v0.33** (*植物大战僵尸：杂交版重制版* by **潜艇伟伟迷** & the PvZ Hybrid Remake team), running natively on **Godot 4.7 + .NET 9 ARM64** under package ID **`com.pvzh.rmk`** (`versionCode 3300`).

> Release Tag: **[`v0.33-B.0.8`](https://github.com/Heagon/plants-vs-zombies-hybrid-remake-android/releases/tag/v0.33-B.0.8)** · Full build lineage (`B.0.1` → `B.0.8`) & rollback archive: **[`CHANGELOG.md`](https://github.com/Heagon/plants-vs-zombies-hybrid-remake-android/blob/main/CHANGELOG.md)**

---

## What's New in `B.0.8` · Điểm Mới Trên Bản `B.0.8`

- **Single Unified All-in-One APK (`简体中文` · `English` · `Tiếng Việt`):** Combines Chinese, English, and Vietnamese into **one single APK** (`PvZ-Hybrid-Remake-0.33-CN-EN-VI-B.0.8.apk`), replacing separate `EN-VI` + `Chinese` builds while preserving the official `SandboxScreen.tscn` `SIMHEI.TTF` font fix, all `328` story note/UI WebP textures, all `661` level cards, `22` zero-flash IL hooks, and the `-70%` to `-89.5%` wire-compatible Multiplayer ping optimizer.
- **In-Game Options 2-Step Language Picker + Confirm/Cancel (`HeagonLangPickerBtn` + `HeagonLangModalLayer`):**
  - Open **Options (`Tùy Chọn` / `选项`)** and tap the language button displaying the currently active language (`语言：简体中文` / `Language: English` / `Ngôn ngữ: Tiếng Việt`).
  - **Step 1 (Popup 1):** Pick from all 3 languages (`✓` marks the active language) or tap **Cancel**.
  - **Step 2 (Popup 2 — Confirm / Cancel):** Tap **Cancel** to stay unchanged safely, or **Confirm** to apply **live instantly** across `CN ↔ EN ↔ VI` without restarting the app.
- **Clean UI — Zero Floating Language Buttons:** Removed the floating language pill/drawer button from Main Menu & Drawer while keeping mobile touch controls (`PAD` / `操控` / `ĐK`).
- **100% Save-Safe Upgrade (`adb install -r`):** Uses the same package ID (`com.pvzh.rmk`), `versionCode=3300`, and unified Release Keystore — update directly over `B.0.6` without losing saves.
- **Hardware QA Verified (`TECNO LG8n`, Android 12):** Verified zero floating language pill, Options button label, Popup 1, Popup 2 Cancel, and live `CN -> VI -> EN` switching (`0` crashes).

## Checksum & File Info

| File | Exact Byte Size | Size | SHA-256 |
| :--- | :---: | :---: | :--- |
| `PvZ-Hybrid-Remake-0.33-CN-EN-VI-B.0.8.apk` | `386,464,287` B | `368.56 MiB` (`386.5 MB`) | `859515838673f6eabd4b9bc10608ff79e126dab309d0bc345f98be2232c2e256` |

- **Unified Signing Certificate SHA-256:** `0240760843400889e49e0030ea741eace8e6e97d64b47c560d609438943339f2` (`[v2, v3]`)

## Credits & Copyright Notice · Ghi Công & Bản Quyền

- **Full Credits & Official Sources:** [`CREDITS.md`](https://github.com/Heagon/plants-vs-zombies-hybrid-remake-android/blob/main/CREDITS.md)
- **Original Game (*植物大战僵尸：杂交版重制版* / *PvZ Hybrid Remake v0.33*):**
  - **Official Website:** <https://www.pvzhe.com/> · <https://www.pvzhe.com/downloads>
  - **潜艇伟伟迷 (Qianting Weiweimi)** (Original *PvZ Hybrid* Creator & Lead Designer): <https://space.bilibili.com/97213827>
  - **虚无今天摸鱼 (`xvwugame`)** (Lead Programmer & Godot 4.7 Remake Developer): <https://space.bilibili.com/188860676>
  - **一只吴铭仕哒** (Lead Artist & Visual Designer): <https://space.bilibili.com/102697920>
- **Android Multi-Language Localization, Optimization, Touch Assist & Packaging:** **Heagon** (<https://github.com/Heagon>)
- **Open-Source Engines & Tools:** [Godot Engine](https://godotengine.org/) · [.NET 9](https://dotnet.microsoft.com/) · [Mono.Cecil](https://github.com/jbevain/cecil) · [Pillow](https://python-pillow.org/) · [fontTools](https://github.com/fonttools/fonttools) · [Zstandard](https://github.com/facebook/zstd) · [uber-apk-signer](https://github.com/patrickfav/uber-apk-signer)
- **Trademark & Non-Commercial Notice:** *Plants vs. Zombies* is a registered trademark of **Electronic Arts Inc. (EA) / PopCap Games** (<https://www.ea.com/games/plants-vs-zombies>). This project is a **100% free, ad-free, non-commercial** fan localization — never pay third parties for this APK.
