<p align="center">
  <img src="assets/hero-en.svg" width="880" alt="Plants vs. Zombies: Hybrid Remake — Android Bilingual Edition">
</p>

<p align="center">
  <a href="https://github.com/Heagon/pvz-hybrid-remake-android/releases/tag/v0.33"><img src="https://img.shields.io/badge/Release-v0.33-238636?style=flat-square&logo=android&logoColor=white" alt="Release v0.33"></a>
  <a href="docs/INSTALL.md"><img src="https://img.shields.io/badge/Android-8.0%2B_(arm64)-1f6feb?style=flat-square" alt="Android 8.0+ arm64"></a>
  <a href="docs/TOUCH_CONTROLS.md"><img src="https://img.shields.io/badge/Touch_Assist-D--Pad_%26_R--Click-8957e5?style=flat-square" alt="Touch Assist Built-in"></a>
  <a href="CREDITS.md"><img src="https://img.shields.io/badge/Package_ID-com.pvzh.rmk-2ea043?style=flat-square" alt="Package com.pvzh.rmk"></a>
</p>

<p align="center">
  <a href="README.vi.md"><img src="assets/lang-vi.svg" height="38" alt="[VI] Bản Việt Hóa"></a>&nbsp;&nbsp;
  <a href="README.md"><img src="assets/lang-en-active.svg" height="38" alt="[EN] English (Active)"></a>
</p>

<p align="center">
  <sub>🌐 <b>Đổi ngôn ngữ trang:</b> Bấm <b><a href="README.vi.md">[VI] Bản Việt Hóa</a></b> để xem hướng dẫn Tiếng Việt</sub>
</p>

<p align="center">
  <a href="#downloads"><b>📥 Download APK</b></a> &nbsp;•&nbsp;
  <a href="#touch-assist"><b>🎮 Mobile Touch Assist</b></a> &nbsp;•&nbsp;
  <a href="#highlights"><b>✨ Highlights</b></a> &nbsp;•&nbsp;
  <a href="#screenshots"><b>📸 Screenshots</b></a> &nbsp;•&nbsp;
  <a href="#guides"><b>📚 Guides</b></a> &nbsp;•&nbsp;
  <a href="#credits"><b>👥 Credits</b></a>
</p>

---

<a id="downloads"></a>
## 📥 Single Unified Bilingual APK — `v0.33`

> [!TIP]
> **One APK — Instant Live Language Switching (`EN` ↔ `VI` ↔ `中文`):** No need to download separate APKs per language. On first launch, the game auto-detects your phone's language (`Tiếng Việt` on Vietnamese phones, `English` otherwise) and lets you switch live anytime from the **Main Menu pill**, **Options dialog**, or **in-battle `PAD` bar** with **zero restart and 100% save preservation**.

Full release details & checksums: **[GitHub Release `v0.33`](https://github.com/Heagon/pvz-hybrid-remake-android/releases/tag/v0.33)**

| Package | Size | Summary | Direct Download |
| :--- | :---: | :--- | :---: |
| **`PvZ-Hybrid-Remake-0.33-EN-VI.apk`** | `394.97 MiB` (`414.2 MB`) | Native **Godot 4.7 + .NET 9 ARM64** build with complete **English + Vietnamese** localization (**5,175 strings**, **96 × 2 localized WebP textures**, **7 patched Unicode + symbol `.fontdata` fonts**) and built-in **Mobile Touch Assist** (Virtual D-Pad, Right-Click Cancel, Sandbox R-Click Picker, Hammer snap fix & Battle Hotkeys) | <a href="https://github.com/Heagon/pvz-hybrid-remake-android/releases/download/v0.33/PvZ-Hybrid-Remake-0.33-EN-VI.apk"><img src="assets/btn-dl-en-stable.svg" height="30" alt="Download APK"></a> |

<details>
<summary><b>🔐 APK Verification &amp; SHA-256 Checksum</b></summary>

- **Package Name:** `com.pvzh.rmk` · **Version:** `0.33.0.0` (`versionCode: 3300`)
- **Signing Certificate SHA-256:** `0240760843400889e49e0030ea741eace8e6e97d64b47c560d609438943339f2` (`[v2, v3]`)

| File | Exact Bytes | SHA-256 |
| :--- | :---: | :--- |
| `PvZ-Hybrid-Remake-0.33-EN-VI.apk` | `414,161,117` | `b1e33d4eb2afffcbbfcfa88457c22c575228955ba41309f9cca245cd4756ab58` |

</details>

---

<a id="touch-assist"></a>
## 🎮 Mobile Touch Assist — Solving Every PC-Only Mechanic

Many modes and plants in *PvZ Hybrid Remake v0.33* rely on PC keyboard (`WASD`), right-click cancel, mouse-wheel zoom, or tight desktop double-clicks. This APK embeds a native **Godot 4.7 C# Touch Assist layer (`PvzheAddon.dll`)** that only appears when needed:

| PC-Only Mechanic | Affected Modes / Plants | Built-in Android Solution |
| :--- | :--- | :--- |
| **`WASD` / Arrow Movement** | All **37 `CanMowerMove` stages** (all 15 **Shooting Mode** levels, Challenge `2-3`, `22-2`, Hybrid Park `1–4`) + movable plants (*Super Wall-nut Man*, *Robot*) | **Auto-Appearing Virtual D-Pad** (`▲ ▼ ◀ ▶` + `NEXT` target cycler) with hold-to-repeat lane stepping. Can also be toggled `Auto / On / Off` anytime from the `PAD` bar. |
| **Right-Click Cancel (`Release`)** | Aiming **23+ Cob Cannons & interactive plants**, holding any **Seed Packet / Shovel / Glove**, or using **Zen Garden tools** | **Context `× CANCEL` Button** pops up automatically on the right edge whenever you aim or hold a card/tool — tap once to cancel cleanly. |
| **Tight Double-Click (`0.25s`)** | *Fire Snow Pea*, *Pow-shroom*, *Energy Bean*, *Magnet-shroom DM*, *Snow Ball*, *Soccer Ball* | Widens mobile double-tap window automatically from **`0.25s` → `0.42s`**. |
| **Whack-a-Zombie Cursor Lag** | **Hammer Mode** (`TowerDefenseHammerMode`) | Hooks `_Input` to snap the hammer directly to exact `InputEventScreenTouch` coordinates on tap-down. |
| **Sandbox Right-Click Pick** | Selecting/cycling overlapping units in **Sandbox Mode** | Dedicated **`R-Click Pick`** toggle button converts taps into right-click unit selection. |
| **Battle Hotkeys & Zoom** | Plant HP, Zombie HP, Cards on Top, Multiplayer Players, Camera Zoom | Draggable **`PAD` / `ĐK`** floating pill expands into a compact quick bar with direct `BattleEventBus` toggles + live `EN / VI` language switch. |

Read the complete controls breakdown in **[`docs/TOUCH_CONTROLS.md`](docs/TOUCH_CONTROLS.md)**.

---

<a id="highlights"></a>
## ✨ Technical Highlights

- **Native Godot 4.7 + .NET 9 ARM64 Runtime:** Runs natively on Vulkan / OpenGL ES without emulators (`com.pvzh.rmk`, safe side-by-side install alongside official Chinese APK `xvwugame.PlantsVsZombies` and *PvZ Hybrid Classic* `com.pvzh.cls`).
- **100% Bilingual Text Coverage (5,175 Entries × 2 Languages):**
  - **3,955 `OptimizedTranslation` entries** compiled natively into Godot 4.7 `Translate.en.translation` and `Translate.vi.translation` preserving exact `hash_table`/`bucket_table` lookup hashes (`0` leftover CJK, `0` BBCode or placeholder mismatches).
  - **1,220 hardcoded UI strings** extracted from `.tscn`/`.tres`/`.json`/`.cs` + **83+ dynamic C# runtime formatting rules** (costs, cooldowns with locale decimal handling, wave/difficulty HUD, Almanac panels, Daily Challenge, Arena, Zen Garden, Sandbox, Multiplayer).
- **96 Localized UI Textures × 2 Languages (192 WebP Assets):** Live-swappable Main Menu tombstones, wooden signs, Zen Garden watering can, Custom arrow sign, More Modes tombstones & crystal orb, Battle banners (`READY / SET / PLANT / FINAL WAVE`), FlagMeter progress label, Shop & Trial tabs, Options header, Loading logo, and Touch Assist mobile help guide.
- **Full Vietnamese & Symbol Unicode Fonts (`0` Missing Glyphs):** All 7 game `RSCC` ZSTD `.fontdata` files patched with **PvZ2-VH Bold** augmented with enclosed numerals & symbols (`①`–`⑩`, arrows, `★`, `✓`, `═`) — verified `0` missing glyphs across all 5,175 EN + VI strings.

---

<a id="screenshots"></a>
## 📸 Real Android Device Screenshots (`arm64-v8a`)

Captured directly on physical Android hardware across **`[EN] English`** and **`[VI] Tiếng Việt`**:

| Title & Loading (`[EN]`) | Main Menu & Live Lang Switch (`[EN]`) |
| :---: | :---: |
| <img src="screenshots/en_01_title.png" width="420" alt="English Title Screen"> | <img src="screenshots/en_02_main_menu.png" width="420" alt="English Main Menu"> |
| **Options & Built-in Language Row (`[EN]`)** | **Plants Almanac — Full Grid & Stats (`[EN]`)** |
| <img src="screenshots/en_03_options.png" width="420" alt="English Options"> | <img src="screenshots/en_04_almanac.png" width="420" alt="English Almanac"> |
| **Shooting Mode — Auto Virtual D-Pad (`[EN]`)** | **Battle HUD — Touch Assist & `× CANCEL` (`[EN]`)** |
| <img src="screenshots/en_05_shooting_dpad.png" width="420" alt="English Shooting D-Pad"> | <img src="screenshots/en_06_battle_assist.png" width="420" alt="English Battle Assist"> |

<details>
<summary><b>🇻🇳 Preview `[VI]` Bản Việt Hóa Screenshots (6 Screens Side-by-Side)</b></summary>
<br>

| Màn Hình Khởi Động (`[VI]`) | Menu Chính (`[VI]`) |
| :---: | :---: |
| <img src="screenshots/vi_01_title.png" width="410" alt="VI Title"> | <img src="screenshots/vi_02_main_menu.png" width="410" alt="VI Main Menu"> |
| **Menu Cài Đặt & Đổi Ngôn Ngữ (`[VI]`)** | **Sổ Tay Cây Trồng Đầy Đủ Dấu (`[VI]`)** |
| <img src="screenshots/vi_03_options.png" width="410" alt="VI Options"> | <img src="screenshots/vi_04_almanac.png" width="410" alt="VI Almanac"> |
| **Chế Độ Bắn Súng — D-Pad Tự Động (`[VI]`)** | **Chiến Đấu — Thanh `ĐK` & Nút `× HỦY` (`[VI]`)** |
| <img src="screenshots/vi_05_shooting_dpad.png" width="410" alt="VI Shooting D-Pad"> | <img src="screenshots/vi_06_battle_assist.png" width="410" alt="VI Battle Assist"> |

> 👉 Switch to **[`[VI]` Bản Việt Hóa (`README.vi.md`)](README.vi.md)** for full Vietnamese documentation.

</details>

---

<a id="guides"></a>
## 📚 Guides & Open-Source Tooling

| Document | Description |
| :--- | :--- |
| 📖 **[Installation & Troubleshooting (`docs/INSTALL.md`)](docs/INSTALL.md)** | Requirements, side-by-side install, Play Protect notice, and save-safe updates. |
| 🎮 **[Mobile Touch Assist Guide (`docs/TOUCH_CONTROLS.md`)](docs/TOUCH_CONTROLS.md)** | Complete guide to Virtual D-Pad, Right-Click Cancel, Sandbox Pick, Hammer snap fix & Battle Hotkeys. |
| 🛠️ **[Open-Source Build Pipeline (`tools/README.md`)](tools/README.md)** | Full C# addon (`PvzheAddon`), `Mono.Cecil` patcher, Python translation compiler, font patcher, texture generator, and APK packer. |
| 👥 **[Credits & Acknowledgements (`CREDITS.md`)](CREDITS.md)** | Attribution for original mod creators and open-source tools. |

---

<a id="credits"></a>
## 👥 Credits & Disclaimer

- **Original Game (*植物大战僵尸：杂交版重制版* / *PvZ Hybrid Remake v0.33*):** **潜艇伟伟迷 (Qianting Weiweimi)** and the **PvZ Hybrid Remake Team (`xvwugame` / `pvzhe.com`)**.
- **Bilingual EN/VI Localization, Font Patching, Textures & Mobile Touch Assist:** **Heagon** ([GitHub](https://github.com/Heagon/pvz-hybrid-remake-android)).
- *Plants vs. Zombies* is a registered trademark of **Electronic Arts Inc. (EA) / PopCap Games**. This project is a **100% free, ad-free, non-commercial** fan localization. Never pay third parties for this APK.
