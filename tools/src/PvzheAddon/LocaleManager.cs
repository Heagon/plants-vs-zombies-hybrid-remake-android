using System;
using System.Collections.Generic;
using System.Text.Json;
using Godot;

namespace PvzheAddon
{
    /// <summary>
    /// Full bilingual (English + Vietnamese, plus optional original Chinese) runtime engine.
    /// - Registers Translate.en.translation & Translate.vi.translation with Godot's TranslationServer.
    /// - Translates hardcoded Chinese strings in .tscn/.tres/.json/.cs live across the SceneTree.
    /// - Dynamically swaps localized EN/VI WebP UI textures without restarting the game.
    /// - Saves user language preference to user://heagon_lang.txt (auto-detects phone locale on first boot).
    /// </summary>
    public static class LocaleManager
    {
        private const string PrefPath = "user://heagon_lang.txt";
        private const string MetaOrigText = "_hz_orig_txt";
        private const string MetaOrigTip = "_hz_orig_tip";
        private const string MetaOrigPh = "_hz_orig_ph";
        private const string MetaOrigTexPrefix = "_hz_orig_tex_";

        public static string CurrentLang { get; private set; } = "en";
        public static FontFile UiFont { get; private set; }

        private static bool _initialized;
        private static Dictionary<string, string> _extraEn = new Dictionary<string, string>();
        private static Dictionary<string, string> _extraVi = new Dictionary<string, string>();
        private static Dictionary<string, string> _texManifest = new Dictionary<string, string>();
        private static readonly Dictionary<string, ImageTexture> _texCache = new Dictionary<string, ImageTexture>();

        private static int _scanTimer;
        private static int _version = 1;
        private static readonly HashSet<ulong> _hookedLangDialogs = new HashSet<ulong>();

        public static event Action<string> OnLanguageChanged;

        public static void Initialize(Node globalNode)
        {
            if (_initialized) return;
            _initialized = true;

            try
            {
                LoadUiFont();
                RegisterTranslations();
                LoadExtraDictionaries();
                LoadTextureManifest();

                CurrentLang = LoadSavedOrDetectLanguage();
                TranslationServer.SetLocale(CurrentLang);
                GD.Print($"[PvzheAddon] LocaleManager initialized: lang={CurrentLang}, extraEn={_extraEn.Count}, extraVi={_extraVi.Count}, textures={_texManifest.Count}");

                var tree = globalNode.GetTree();
                if (tree != null)
                {
                    tree.NodeAdded += OnNodeAdded;
                }
            }
            catch (Exception ex)
            {
                GD.PrintErr($"[PvzheAddon] LocaleManager.Initialize error: {ex}");
            }
        }

        private static void LoadUiFont()
        {
            const string fontPath = "res://Asset/Translate/PvZ2_VH_Bold.ttf";
            if (FileAccess.FileExists(fontPath))
            {
                byte[] bytes = FileAccess.GetFileAsBytes(fontPath);
                if (bytes != null && bytes.Length > 0)
                {
                    var ff = new FontFile();
                    ff.Data = bytes;
                    UiFont = ff;
                }
            }
        }

        private static void RegisterTranslations()
        {
            foreach (string p in new[] {
                "res://Asset/Translate/Translate.en.translation",
                "res://Asset/Translate/Translate.vi.translation"
            })
            {
                try
                {
                    if (ResourceLoader.Exists(p))
                    {
                        var tr = GD.Load<Translation>(p);
                        if (tr != null)
                        {
                            TranslationServer.AddTranslation(tr);
                            GD.Print($"[PvzheAddon] Loaded translation: {p} (locale={tr.Locale})");
                        }
                    }
                }
                catch (Exception ex)
                {
                    GD.PrintErr($"[PvzheAddon] Failed loading {p}: {ex.Message}");
                }
            }
        }

        private static void LoadExtraDictionaries()
        {
            _extraEn = LoadJsonMap("res://Asset/Translate/heagon_extra_en.json");
            _extraVi = LoadJsonMap("res://Asset/Translate/heagon_extra_vi.json");
        }

        private static void LoadTextureManifest()
        {
            _texManifest = LoadJsonMap("res://Asset/Translate/heagon_textures.json");
        }

        private static Dictionary<string, string> LoadJsonMap(string resPath)
        {
            var dict = new Dictionary<string, string>(StringComparer.Ordinal);
            try
            {
                if (!FileAccess.FileExists(resPath)) return dict;
                string txt = FileAccess.GetFileAsString(resPath);
                if (string.IsNullOrEmpty(txt)) return dict;
                using var doc = JsonDocument.Parse(txt);
                foreach (var prop in doc.RootElement.EnumerateObject())
                {
                    if (prop.Value.ValueKind == JsonValueKind.String)
                        dict[prop.Name] = prop.Value.GetString() ?? "";
                }
            }
            catch (Exception ex)
            {
                GD.PrintErr($"[PvzheAddon] LoadJsonMap({resPath}) error: {ex.Message}");
            }
            return dict;
        }

        private static string LoadSavedOrDetectLanguage()
        {
            try
            {
                if (FileAccess.FileExists(PrefPath))
                {
                    string saved = FileAccess.GetFileAsString(PrefPath).Trim().ToLowerInvariant();
                    if (saved == "en" || saved == "vi" || saved == "zh") return saved;
                }
            }
            catch { }

            try
            {
                string sys = (OS.GetLocaleLanguage() ?? "").ToLowerInvariant();
                if (sys.StartsWith("vi")) return "vi";
            }
            catch { }
            return "en";
        }

        public static void SetLanguage(string lang, SceneTree tree = null)
        {
            lang = (lang ?? "en").Trim().ToLowerInvariant();
            if (lang != "en" && lang != "vi" && lang != "zh") lang = "en";
            if (CurrentLang == lang) return;

            CurrentLang = lang;
            _version++;
            try
            {
                using var fa = FileAccess.Open(PrefPath, FileAccess.ModeFlags.Write);
                fa?.StoreString(lang);
            }
            catch { }

            TranslationServer.SetLocale(lang);
            GD.Print($"[PvzheAddon] Switched language -> {lang}");

            var st = tree ?? (Engine.GetMainLoop() as SceneTree);
            if (st?.Root != null)
            {
                int budget = 6000;
                ApplyRecursive(st.Root, forceRetranslate: true, ref budget);
            }
            OnLanguageChanged?.Invoke(lang);
        }

        public static void CycleLanguage(SceneTree tree = null)
        {
            string next = CurrentLang == "en" ? "vi" : (CurrentLang == "vi" ? "en" : "en");
            SetLanguage(next, tree);
        }

        public static string T(string en, string vi)
        {
            return CurrentLang == "vi" ? vi : en;
        }

        public static string TranslateString(string input)
        {
            if (string.IsNullOrEmpty(input) || CurrentLang == "zh" || !DynamicTextTranslator.ContainsCjk(input))
                return input;

            var dict = CurrentLang == "vi" ? _extraVi : _extraEn;
            if (dict.TryGetValue(input, out string exact) && !string.IsNullOrEmpty(exact))
                return exact;

            string trimmed = input.Trim();
            if (trimmed.Length != input.Length && dict.TryGetValue(trimmed, out string exactTrim) && !string.IsNullOrEmpty(exactTrim))
                return input.Replace(trimmed, exactTrim);

            // Try Godot TranslationServer (for keys that happen to be Chinese text)
            string trRes = TranslationServer.Translate(trimmed);
            if (!string.IsNullOrEmpty(trRes) && trRes != trimmed && !DynamicTextTranslator.ContainsCjk(trRes))
                return trimmed.Length == input.Length ? trRes : input.Replace(trimmed, trRes);

            // Try dynamic/interpolated regex rules
            string dyn = DynamicTextTranslator.TryTranslateDynamic(trimmed, CurrentLang);
            if (dyn != null)
                return trimmed.Length == input.Length ? dyn : input.Replace(trimmed, dyn);

            // Try multiline line-by-line
            if (input.IndexOf('\n') >= 0)
            {
                string[] lines = input.Split('\n');
                bool changed = false;
                for (int i = 0; i < lines.Length; i++)
                {
                    if (!DynamicTextTranslator.ContainsCjk(lines[i])) continue;
                    string tl = TranslateLine(lines[i], dict);
                    if (tl != lines[i])
                    {
                        lines[i] = tl;
                        changed = true;
                    }
                }
                if (changed) return string.Join("\n", lines);
            }

            return input;
        }

        private static string TranslateLine(string line, Dictionary<string, string> dict)
        {
            string lt = line.Trim();
            if (dict.TryGetValue(lt, out string v) && !string.IsNullOrEmpty(v))
                return lt.Length == line.Length ? v : line.Replace(lt, v);
            string dyn = DynamicTextTranslator.TryTranslateDynamic(lt, CurrentLang);
            if (dyn != null)
                return lt.Length == line.Length ? dyn : line.Replace(lt, dyn);
            return line;
        }

        private static ImageTexture GetLocalizedTexture(string origResPath, string lang)
        {
            if (string.IsNullOrEmpty(origResPath) || lang == "zh") return null;
            if (!_texManifest.TryGetValue(origResPath, out string webpRel)) return null;

            string cacheKey = lang + ":" + webpRel;
            if (_texCache.TryGetValue(cacheKey, out var cached)) return cached;

            string fullRes = $"res://Asset/Translate/textures/{lang}/{webpRel}";
            if (!FileAccess.FileExists(fullRes)) return null;
            try
            {
                byte[] bytes = FileAccess.GetFileAsBytes(fullRes);
                if (bytes == null || bytes.Length == 0) return null;
                var img = new Image();
                if (img.LoadWebpFromBuffer(bytes) != Error.Ok) return null;
                var tex = ImageTexture.CreateFromImage(img);
                _texCache[cacheKey] = tex;
                return tex;
            }
            catch (Exception ex)
            {
                GD.PrintErr($"[PvzheAddon] Failed loading texture {fullRes}: {ex.Message}");
                return null;
            }
        }

        private static void OnNodeAdded(Node node)
        {
            if (node == null || !GodotObject.IsInstanceValid(node)) return;
            // Skip our own Touch Assist overlay nodes
            if (node.Name.ToString().StartsWith("Heagon")) return;
            ApplyToSingleNode(node, forceRetranslate: false);
        }

        public static void OnFrame(Node sceneManager)
        {
            if (!_initialized) return;
            bool isLoading = SceneManager.Instance != null && SceneManager.Instance.isLoading;

            // Every 10 physics frames (~0.16s), sweep active UI for dynamically updated C# labels/dialogs
            if (++_scanTimer < (isLoading ? 6 : 10)) return;
            _scanTimer = 0;

            var tree = sceneManager?.GetTree();
            if (tree?.Root == null) return;
            int budget = isLoading ? 400 : 8000;
            ApplyRecursive(tree.Root, forceRetranslate: false, ref budget);
        }

        private static void ApplyRecursive(Node node, bool forceRetranslate, ref int budget)
        {
            if (budget <= 0 || node == null || !GodotObject.IsInstanceValid(node)) return;
            string nm = node.Name.ToString();
            if (nm.StartsWith("Heagon")) return;
            // Skip massive battlefield animation character containers when doing periodic sweeps (only touch GUI!)
            if (!forceRetranslate && (nm == "CharacterNode" || nm == "MapNode" || nm == "BulletNode"))
                return;

            budget--;
            ApplyToSingleNode(node, forceRetranslate);

            int count = node.GetChildCount();
            for (int i = 0; i < count && budget > 0; i++)
            {
                ApplyRecursive(node.GetChild(i), forceRetranslate, ref budget);
            }
        }

        private static void ApplyToSingleNode(Node node, bool forceRetranslate)
        {
            // Inject Language selector cleanly into MainMenu Option dialog
            if (node is DialogMainMenuOption optDlg)
            {
                InjectOptionDialogLanguageRow(optDlg);
            }

            // Compact fit for narrow UI controls (GPU Optimization label & narrow vertical Almanac bookmark tabs)
            if (CurrentLang != "zh")
            {
                if (node is CheckBox cb && cb.Text == "GPU Optimization")
                    cb.Text = "GPU Boost";
                else if (node is Button tabBtn)
                {
                    if (tabBtn.Text == "Description" || tabBtn.Text == "Giới Thiệu")
                        tabBtn.Text = CurrentLang == "vi" ? "T.Tin" : "Info";
                    else if (tabBtn.Text == "Costumes" || tabBtn.Text == "Trang Phục")
                        tabBtn.Text = "Skin";
                }
                else if (node is Label tabLbl)
                {
                    if (tabLbl.Text == "GPU Optimization")
                        tabLbl.Text = "GPU Boost";
                    else if (tabLbl.Text == "Description" || tabLbl.Text == "Giới Thiệu")
                        tabLbl.Text = CurrentLang == "vi" ? "T.Tin" : "Info";
                    else if (tabLbl.Text == "Costumes" || tabLbl.Text == "Trang Phục")
                        tabLbl.Text = "Skin";
                }
            }

            // Text nodes
            if (node is Label lbl)
            {
                string cur = lbl.Text;
                if (TryResolveText(lbl, MetaOrigText, cur, forceRetranslate, out string next))
                    lbl.Text = next;
            }
            else if (node is RichTextLabel rtl)
            {
                string cur = rtl.Text;
                if (TryResolveText(rtl, MetaOrigText, cur, forceRetranslate, out string next))
                    rtl.Text = next;
            }
            else if (node is OptionButton ob)
            {
                for (int i = 0; i < ob.ItemCount; i++)
                {
                    string it = ob.GetItemText(i);
                    string mk = "_hz_ob_" + i;
                    if (TryResolveText(ob, mk, it, forceRetranslate, out string next))
                        ob.SetItemText(i, next);
                }
            }
            else if (node is Button btn)
            {
                string cur = btn.Text;
                if (TryResolveText(btn, MetaOrigText, cur, forceRetranslate, out string next))
                    btn.Text = next;
            }
            else if (node is LineEdit le)
            {
                string ph = le.PlaceholderText;
                if (TryResolveText(le, MetaOrigPh, ph, forceRetranslate, out string next))
                    le.PlaceholderText = next;
            }
            else if (node is TextEdit te)
            {
                string ph = te.PlaceholderText;
                if (TryResolveText(te, MetaOrigPh, ph, forceRetranslate, out string next))
                    te.PlaceholderText = next;
            }
            else if (node is TabContainer tc)
            {
                for (int i = 0; i < tc.GetTabCount(); i++)
                {
                    string tt = tc.GetTabTitle(i);
                    string mk = "_hz_tab_" + i;
                    if (TryResolveText(tc, mk, tt, forceRetranslate, out string next))
                        tc.SetTabTitle(i, next);
                }
            }
            else if (node is ItemList il)
            {
                for (int i = 0; i < il.ItemCount; i++)
                {
                    string it = il.GetItemText(i);
                    string mk = "_hz_il_" + i;
                    if (TryResolveText(il, mk, it, forceRetranslate, out string next))
                        il.SetItemText(i, next);
                }
            }

            if (node is Control ctrl)
            {
                string tip = ctrl.TooltipText;
                if (!string.IsNullOrEmpty(tip) && TryResolveText(ctrl, MetaOrigTip, tip, forceRetranslate, out string nextTip))
                    ctrl.TooltipText = nextTip;
            }

            // Texture localization (live-swappable!)
            if (node is TextureRect tr)
            {
                SwapTextureSlot(tr, "t", () => tr.Texture, v => tr.Texture = v, forceRetranslate);
            }
            else if (node is Sprite2D sp)
            {
                SwapTextureSlot(sp, "s", () => sp.Texture, v => sp.Texture = v, forceRetranslate);
            }
            else if (node is TextureButton tb)
            {
                SwapTextureSlot(tb, "n", () => tb.TextureNormal, v => tb.TextureNormal = v, forceRetranslate);
                SwapTextureSlot(tb, "p", () => tb.TexturePressed, v => tb.TexturePressed = v, forceRetranslate);
                SwapTextureSlot(tb, "h", () => tb.TextureHover, v => tb.TextureHover = v, forceRetranslate);
                SwapTextureSlot(tb, "d", () => tb.TextureDisabled, v => tb.TextureDisabled = v, forceRetranslate);
                SwapTextureSlot(tb, "f", () => tb.TextureFocused, v => tb.TextureFocused = v, forceRetranslate);
            }
        }

        private static bool TryResolveText(Node node, string metaKey, string cur, bool forceRetranslate, out string result)
        {
            result = null;
            if (string.IsNullOrEmpty(cur)) return false;

            if (DynamicTextTranslator.ContainsCjk(cur))
            {
                // Always capture fresh Chinese text as original (handles dynamic labels changing text!)
                node.SetMeta(metaKey, cur);
                if (CurrentLang == "zh") return false;
                string tr = TranslateString(cur);
                if (tr != cur)
                {
                    result = tr;
                    return true;
                }
                return false;
            }

            if (forceRetranslate && node.HasMeta(metaKey))
            {
                string orig = node.GetMeta(metaKey).AsString();
                if (string.IsNullOrEmpty(orig)) return false;
                string target = CurrentLang == "zh" ? orig : TranslateString(orig);
                if (target != cur)
                {
                    result = target;
                    return true;
                }
            }
            return false;
        }

        private static void SwapTextureSlot(Node node, string slotKey, Func<Texture2D> getter, Action<Texture2D> setter, bool forceRetranslate)
        {
            string metaOrig = MetaOrigTexPrefix + slotKey;
            string metaLang = "_hz_tl_" + slotKey;

            Texture2D cur = getter();
            if (cur == null) return;

            if (!node.HasMeta(metaOrig))
            {
                string path = cur.ResourcePath ?? "";
                if (string.IsNullOrEmpty(path) || !_texManifest.ContainsKey(path)) return;
                node.SetMeta(metaOrig, cur);
            }

            if (!forceRetranslate && node.HasMeta(metaLang) && node.GetMeta(metaLang).AsString() == CurrentLang)
                return;

            var origTex = node.GetMeta(metaOrig).AsGodotObject() as Texture2D;
            if (origTex == null) return;

            if (CurrentLang == "zh")
            {
                setter(origTex);
                node.SetMeta(metaLang, "zh");
                return;
            }

            var locTex = GetLocalizedTexture(origTex.ResourcePath, CurrentLang);
            if (locTex != null)
            {
                setter(locTex);
                node.SetMeta(metaLang, CurrentLang);
            }
        }

        private static void InjectOptionDialogLanguageRow(DialogMainMenuOption dlg)
        {
            ulong id = dlg.GetInstanceId();
            if (!_hookedLangDialogs.Add(id)) return;
            try
            {
                var shovelCb = dlg.GetNodeOrNull<CheckBox>("%ShovelBottomRightCheckBox");
                var parent = shovelCb?.GetParent();
                if (parent == null) return;

                var row = new HBoxContainer
                {
                    Name = "HeagonLangRow",
                    Position = new Vector2(Math.Max(56f, shovelCb.Position.X - 48f), shovelCb.Position.Y + 56f),
                };
                row.AddThemeConstantOverride("separation", 5);

                var lbl = new Label { Name = "HeagonLangLabel", Text = T("Lang:", "Ngôn ngữ:") };
                if (UiFont != null) lbl.AddThemeFontOverride("font", UiFont);
                lbl.AddThemeFontSizeOverride("font_size", 15);
                row.AddChild(lbl);

                Button mkBtn(string code, string caption)
                {
                    var b = new Button { Name = "HeagonLang_" + code, Text = caption, CustomMinimumSize = new Vector2(64, 30) };
                    if (UiFont != null) b.AddThemeFontOverride("font", UiFont);
                    b.AddThemeFontSizeOverride("font_size", 14);
                    b.Pressed += () =>
                    {
                        SetLanguage(code, dlg.GetTree());
                        lbl.Text = T("Lang:", "Ngôn ngữ:");
                    };
                    return b;
                }

                row.AddChild(mkBtn("en", "EN"));
                row.AddChild(mkBtn("vi", "Tiếng Việt"));
                row.AddChild(mkBtn("zh", "中文"));
                parent.AddChild(row);
            }
            catch (Exception ex)
            {
                GD.PrintErr($"[PvzheAddon] InjectOptionDialogLanguageRow error: {ex.Message}");
            }
        }
    }
}
