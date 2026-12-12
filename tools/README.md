# Build & Optimization Pipeline (`tools/`)

## Version 0.34

The [0.34 translation changes](translations/delta-0.34.json) contain 185 revised or new catalog strings followed by 18 additional interface entries. Match on the source text when carrying translations forward. Numeric IDs depend on the version of the original table.

To verify a connected Android device after installation, select it with `ANDROID_SERIAL` and run the following command with Python 3.11+ and Android platform tools.

```sh
python tools/scripts/verify_device.py
```

The check reads translation files from the installed APK, validates the two catalogs, checks all 203 translations and their formatting tokens, and prints the installed SHA-256. It does not interact with saved games. Use the in-game Almanac and Slot Machine for a separate visual check.

Rebuilding requires a local copy of the original APK, a compatible manifest shell, the complete translation memory, font and signing inputs. These private build inputs are not included. Use the 0.34 source and a shell with version code 3400. Compile both .NET projects against the new game assemblies. Run the additional interface merge after building the level cards and before generating the shared font.

## Historical 0.33 notes

### Architecture

1. **`scripts/extract_all_strings.py`** — Extracts all 3,955 entries from Godot 4.7 `Translate.zh.translation` (`OptimizedTranslation` binary) + 1,220 hardcoded UI strings across `.tscn`/`.tres`/`.json`/`.cs` + 83+ dynamic C# interpolation patterns.
2. **`scripts/validate_shard.py`** — Strict validator enforcing 0 missing/extra IDs, 0 empty EN/VI entries, 0 leftover CJK characters, exact BBCode tag parity, and exact placeholder parity.
3. **`scripts/build_translations.py`** — Rebuilds native Godot 4.7 `Translate.en.translation` and `Translate.vi.translation` preserving the exact `hash_table` / `bucket_table` hash structure from `Translate.zh.translation`, plus runtime dictionaries `heagon_extra_en.json` and `heagon_extra_vi.json`.
4. **`scripts/patch_fonts.py`** — Subsets `PvZ2_VH_Bold.ttf` (`7,411 → 2,855` glyphs keeping 100% EN + VI + symbols + all in-game CJK characters, 0 missing glyphs), merges `+28` enclosed numeral/arrow/symbol glyphs (`①`–`⑩`, `★`, `✓`, `═`), compresses ONCE at ZSTD level 19 into a single `878 KB` `.fontdata`, deduplicates all 7 `.ttf.import` files (`20.60 MiB → 0.84 MiB`, `-95.9%`), and fixes `Scene/Sandbox/SandboxScreen.tscn` Android case-sensitive font reference (`SIMHEI.ttf → SIMHEI.TTF`).
5. **`scripts/generate_textures.py`** — Renders 164 localized UI, Chapter cover & Story Parchment Note textures × 2 languages (`328` WebP files, incl. all 11 `ExperimentalLogNote*.png` letters & all 35 unlocked/locked Chapter covers) + `heagon_textures.json` manifest for live language texture swapping.
6. **`scripts/build_level_cards.py`** — Builds `heagon_level_cards.json` mapping all 661 levels (`SaveKey -> EN\x1fVI`) from `LevelResource.json` + `.tres` definitions + compiled translations for runtime level-card plaques, and populates bare Chinese level prefixes into `heagon_extra_{en,vi}.json` for 100% localized in-battle HUD level titles.
7. **`scripts/optimize_ctex.py`** — Multi-core optimizer re-encoding 1,643 oversized lossless `VP8L` `GST2` `.ctex` textures into high-quality WebP (`q=88–92`, `alpha_quality=100` mathematically lossless alpha, roundtrip-verified), shrinking `146.82 MiB → 36.88 MiB` (`-74.9%`) with identical dimensions & crispness.
8. **`scripts/patch_project_binary.py`** — Patches Godot 4.7 `project.binary` (`ECFG`) to disable synchronous `flush_stdout_on_print` and disk `enable_file_logging` on Android (keeping `logcat` active while eliminating flash I/O stalls).
9. **`src/PvzheAddon/`** — Standalone `.NET 9` / Godot 4.7 C# addon assembly (`PvzheAddon.dll`) providing:
   - `FastResourceLoader.cs` — Contention-tuned ARM64 big.LITTLE multi-core preload (`threads=4`) + early `Loading._Ready()` dual Texture2DArray prefetch + throttled progress updates (`fullWallMs` `36.67s → 27.24s`, `characterSceneMs` `29.15s → 20.17s`, `cacheHits=651/misses=0`).
   - `LocaleManager.cs` — Zero-sweep `SceneTree.NodeAdded` UI registry (zero recursive SceneTree scans, zero closure allocations, shared deduplicated `FontFile`), live EN/VI/中文 switching, runtime 100%-opaque `HeagonLevelPlaque` for all 661 level cards, source-level `DialogBoxTips`/`DialogBoxChoose` + BBCode-preserving translation, `RichTextLabel.GetParsedText()` fallback for `AppendText` dialogs, and instant `SceneLoading` overlay translation.
   - `DynamicTextTranslator.cs` — Translates 200+ dynamic C# formatted strings at runtime (incl. Multiplayer errors, `PlayerStatusPanel` signal bars, Daily Challenge metadata, Online Preview, Almanac Mechanics, Sandbox states, Zen Garden sell prompts, Loading & Save/Recovery dialogs).
   - `MultiplayerOptimizer.cs` — Wire-compatible multiplayer latency & CPU optimizer (100% cross-play with official v0.33 `NetProtocol v7`): adaptive `ZombieStateReplicator` pacing (`6.9–11.8 Hz`) + batch size `40 → 18` to eliminate UDP MTU fragmentation storms, adaptive `CharacterStateReplicator` Reliable pacing (`5.0–8.3 Hz`), `CursorReplicator` pacing (`10 Hz`, `8px` deadzone, `2.5s` keepalive), and Host no-echo unreliable forwarding (`0` echoed packets in 2-player rooms).
   - `SunAutoCollector.cs` — Tracks grounded `SunDropItem` nodes by `(instanceId, _leaseVersion)` on an unpaused battle clock and automatically collects safe suns after `>= 2.0s` on the ground (skipping negative, explosive/trigger, Brain, and remote multiplayer suns; persisted in `user://heagon_autosun.txt`).
   - `TouchAssistController.cs` — Dirty-flagged layout, per-Hero grid-snapped multi-Hero drag handles (auto-hidden when holding cards/shovel/glove), context `× CANCEL` (Right-Click) button, Sandbox Right-Click unit picker, Whack-a-Zombie instant touch-snap fix, widened `0.42s` double-tap window, and draggable `PAD`/`ĐK` Battle Hotkeys quick bar with `AutoSun:ON` / `Nhặt MT:BẬT` toggle (hidden on Main Menu where the compact `VI`/`EN` pill is shown).
10. **`src/PvzhePatcher/`** — `Mono.Cecil` IL patcher injecting 22 surgical hooks & patches into `PlantsVsZombies.dll` (`Global._Ready`, `SceneManager._PhysicsProcess`, `TowerDefenseHammerMode._Input`, `MousePressComponent.ApplyDefinitionOnce`, `SandboxScreen.OnBoardInput`, `SandboxScreen.RefreshState`, `TowerDefenseMowerManager.ProcessMowerInput`, `TowerDefenseControlNew._Input`, `Loading._Ready`, `ResourceManager.BeginGameplayAtlasPreload`, `ResourceManager.LoadUniqueResourceRoots`, `ResourceManager.LoadResourceDictionary`, `ZombieStateReplicator.Process` & `GetBatchKeys`, `CharacterStateReplicator.Process`, `CursorReplicator.Process` & `SyncLocalCursor`, `MultiPlayerManager._TryHandleUnreliableEnvelope`, `PlayerStatusPanel._UpdateRowData`, `SceneLoadingDefaultView.Timeout` & `_Ready`, `SceneLoading.PublishState`) with automatic `.NET 9` trimmed-assembly method verification.
11. **`scripts/pack_apk.py`** — Optimized APK packer supporting multi-overlay merging, pruned duplicate entry removal from APK & `assets.sparsepck` (GDPC v4), DEFLATE level 9 (including 109 raw ETC2 `.ctex` textures), `PlantsVsZombies.deps.json` & `.dotnet-publish-manifest` (SHA-512) updates, 4096B `.so` zipalign, and `uber-apk-signer`.

## Environment Variables for `pack_apk.py` & `patch_fonts.py`

Supply your own signing keystore and font via environment variables (no private keys or passwords are stored in this repo):

```bash
export PVZ_FONT=/path/to/PvZ2_VH_Bold.ttf
export PVZ_JAVA=java
export PVZ_UBER_SIGNER=/path/to/uber-apk-signer.jar
export PVZ_KEYSTORE=/path/to/your-release.keystore
export PVZ_KS_ALIAS=your-alias
export PVZ_KS_PASS=your-password

python tools/scripts/patch_fonts.py work/overlay work/removed_entries.json
python tools/scripts/optimize_ctex.py
python tools/scripts/patch_project_binary.py
python tools/scripts/pack_apk.py work/overlay output/PvZ-Hybrid-Remake-0.34-CN-EN-VI-B.0.1.apk --build B.0.1 \
  --remove-list work/removed_entries.json \
  --level 9
```

To rebuild the Chinese edition with the corrected Sandbox font path, pass `--chinese` with an output filename and build ID.

```bash
python tools/scripts/pack_apk.py --chinese output/PvZ-Hybrid-Remake-0.34-Chinese-B.0.1.apk --build B.0.1
```

This build uses the original app ID `xvwugame.PlantsVsZombies` and the signing key configured above. Android requires a matching signing certificate for an in-place update.

## Mandatory Release Versioning Rule
- Every published APK **must** include an incremental build suffix: `<GameName>-<GameVersion>-<Lang>-B.<major>.<minor>.apk` (e.g., `PvZ-Hybrid-Remake-0.33-EN-VI-B.0.6.apk`).
- Every new build **must** be published under its own dedicated GitHub Release tag (`v<GameVersion>-B.<major>.<minor>`) with per-build changelog, commit hash, and SHA-256 — **never overwrite (`--clobber`) an existing release** so users can distinguish newer builds and roll back if a regression appears.
