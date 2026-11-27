# Build & Patch Pipeline (`tools/`)

This directory contains the complete open-source toolchain used to translate and package **Plants vs. Zombies: Hybrid Remake v0.33** for Android (`com.pvzh.rmk`).

## Architecture

1. **`scripts/extract_all_strings.py`** — Extracts all 3,959 entries from Godot 4.7 `Translate.zh.translation` (`OptimizedTranslation` binary) + 1,220 hardcoded UI strings across `.tscn`/`.tres`/`.json`/`.cs` + 83 dynamic C# interpolation patterns.
2. **`scripts/validate_shard.py`** — Strict validator enforcing 0 missing/extra IDs, 0 empty EN/VI entries, 0 leftover CJK characters, exact BBCode tag parity, and exact placeholder parity.
3. **`scripts/build_translations.py`** — Rebuilds native Godot 4.7 `Translate.en.translation` and `Translate.vi.translation` preserving the exact `hash_table` / `bucket_table` hash structure from `Translate.zh.translation`, plus runtime dictionaries `heagon_extra_en.json` and `heagon_extra_vi.json`.
4. **`scripts/patch_fonts.py`** — Patches all 7 Godot `RSCC` ZSTD `.fontdata` files with a full Vietnamese + English + CJK + enclosed numerals/symbols (`①`–`⑩`, arrows, `★`, `✓`, `═`) TrueType font, roundtrip-verified.
5. **`scripts/generate_textures.py`** — Renders 92 localized UI textures × 2 languages (`184` WebP files) + `heagon_textures.json` manifest for live language texture swapping.
6. **`src/PvzheAddon/`** — Standalone `.NET 9` / Godot 4.7 C# addon assembly (`PvzheAddon.dll`) providing:
   - `LocaleManager.cs` — Auto-detects phone locale, registers `Translate.{en,vi}.translation`, translates live SceneTree text & WebP textures, injects language switcher into Options dialog.
   - `DynamicTextTranslator.cs` — Translates 83+ dynamic C# formatted strings at runtime.
   - `TouchAssistController.cs` — Auto-appearing Virtual D-Pad for `CanMowerMove` (37 Shooting/Challenge/Hybrid Park levels) & `DragMoveComponent` plants, context `× CANCEL` (Right-Click) button, Sandbox Right-Click unit picker, Whack-a-Zombie instant touch-snap fix, widened `0.42s` double-tap window, and draggable Battle Hotkeys quick bar.
7. **`src/PvzhePatcher/`** — `Mono.Cecil` IL patcher injecting 5 lightweight hook calls into `PlantsVsZombies.dll` (`Global._Ready`, `SceneManager._PhysicsProcess`, `TowerDefenseHammerMode._Input`, `MousePressComponent.ApplyDefinitionOnce`, `SandboxScreen.OnBoardInput`).
8. **`scripts/pack_apk.py`** — Fast APK repacker that updates `PlantsVsZombies.deps.json`, `.dotnet-publish-manifest` (SHA-512), and Godot 4.7 GDPC v4 `assets.sparsepck`, zip-aligns STORED assets (4096B for `.so`), and signs with `uber-apk-signer`.

## Environment Variables for `pack_apk.py`

Supply your own signing keystore via environment variables (no private keys or passwords are stored in this repo):

```bash
export PVZ_JAVA=java
export PVZ_UBER_SIGNER=/path/to/uber-apk-signer.jar
export PVZ_KEYSTORE=/path/to/your-release.keystore
export PVZ_KS_ALIAS=your-alias
export PVZ_KS_PASS=your-password
python tools/scripts/pack_apk.py work/overlay output/PvZ-Hybrid-Remake-0.33-EN-VI.apk
```
