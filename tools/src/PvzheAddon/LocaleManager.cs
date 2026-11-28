using System;
using System.Collections.Generic;
using System.Text.Json;
using Godot;

namespace PvzheAddon
{
    /// <summary>
    /// Full bilingual (English + Vietnamese, plus optional original Chinese) runtime engine.
    ///
    /// Performance & coverage architecture:
    ///  - Shares the single deduplicated in-game FontFile (fzcq.ttf) instead of loading a separate TTF.
    ///  - Tracks ONLY live GUI text/texture nodes via SceneTree.NodeAdded (ignores gameplay Node2D/sprites).
    ///  - Handles dynamic _Ready() text AND texture swaps (e.g. Help.cs HelpPC -> HelpMobile) with 0-frame lag.
    ///  - Translates Label, RichTextLabel, Button, OptionButton, LineEdit, TextEdit, TabContainer, TabBar,
    ///    ItemList, Tree (column titles + TreeItems), PopupMenu, and Window/AcceptDialog cleanly.
    /// </summary>
    public static class LocaleManager
    {
        private const string PrefPath = "user://heagon_lang.txt";
        private static readonly StringName MetaOrigText = new StringName("_hz_orig_txt");
        private static readonly StringName MetaOrigTip = new StringName("_hz_orig_tip");
        private static readonly StringName MetaOrigPh = new StringName("_hz_orig_ph");
        private static readonly StringName MetaOrigTitle = new StringName("_hz_orig_ttl");
        private static readonly StringName MetaOwn = new StringName("_hz_own");
        private static readonly StringName MetaTexOrigT = new StringName("_hz_ot_t");
        private static readonly StringName MetaTexLangT = new StringName("_hz_lt_t");
        private static readonly StringName MetaTexOrigS = new StringName("_hz_ot_s");
        private static readonly StringName MetaTexLangS = new StringName("_hz_lt_s");
        private static readonly StringName MetaTexOrigN = new StringName("_hz_ot_n");
        private static readonly StringName MetaTexLangN = new StringName("_hz_lt_n");
        private static readonly StringName MetaTexOrigP = new StringName("_hz_ot_p");
        private static readonly StringName MetaTexLangP = new StringName("_hz_lt_p");
        private static readonly StringName MetaTexOrigH = new StringName("_hz_ot_h");
        private static readonly StringName MetaTexLangH = new StringName("_hz_lt_h");
        private static readonly StringName MetaTexOrigD = new StringName("_hz_ot_d");
        private static readonly StringName MetaTexLangD = new StringName("_hz_lt_d");
        private static readonly StringName MetaTexOrigF = new StringName("_hz_ot_f");
        private static readonly StringName MetaTexLangF = new StringName("_hz_lt_f");

        public static string CurrentLang { get; private set; } = "en";
        public static FontFile UiFont { get; private set; }

        private static bool _initialized;
        private static Dictionary<string, string> _extraEn = new Dictionary<string, string>(StringComparer.Ordinal);
        private static Dictionary<string, string> _extraVi = new Dictionary<string, string>(StringComparer.Ordinal);
        private static Dictionary<string, string> _texManifest = new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, ImageTexture> _texCache = new Dictionary<string, ImageTexture>(StringComparer.Ordinal);

        // Flat registries of only live UI text & localized-texture nodes
        private static readonly List<Node> _watchedTextNodes = new List<Node>(256);
        private static readonly List<Node> _watchedTexNodes = new List<Node>(64);
        private static readonly List<Node> _pendingNewTextNodes = new List<Node>(32);
        private static readonly List<Node> _pendingNewTexNodes = new List<Node>(16);
        private static readonly HashSet<ulong> _watchedTextIds = new HashSet<ulong>();
        private static readonly HashSet<ulong> _watchedTexIds = new HashSet<ulong>();
        private static readonly HashSet<ulong> _hookedLangDialogs = new HashSet<ulong>();

        private static int _scanTimer;

        public static event Action<string> OnLanguageChanged;

        public static void MarkOwnNode(Node n)
        {
            if (n != null) n.SetMeta(MetaOwn, true);
        }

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
                    if (tree.Root != null)
                    {
                        IndexSubtree(tree.Root, forceRetranslate: false);
                    }
                }
            }
            catch (Exception ex)
            {
                GD.PrintErr($"[PvzheAddon] LocaleManager.Initialize error: {ex}");
            }
        }

        private static void LoadUiFont()
        {
            try
            {
                if (ResourceLoader.Exists("res://Asset/Font/fzcq.ttf"))
                {
                    UiFont = GD.Load<FontFile>("res://Asset/Font/fzcq.ttf");
                    if (UiFont != null) return;
                }
            }
            catch { }

            const string fallbackPath = "res://Asset/Translate/PvZ2_VH_Bold.ttf";
            if (FileAccess.FileExists(fallbackPath))
            {
                byte[] bytes = FileAccess.GetFileAsBytes(fallbackPath);
                if (bytes != null && bytes.Length > 0)
                {
                    UiFont = new FontFile { Data = bytes };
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
            try
            {
                using var fa = FileAccess.Open(PrefPath, FileAccess.ModeFlags.Write);
                fa?.StoreString(lang);
            }
            catch { }

            TranslationServer.SetLocale(lang);
            GD.Print($"[PvzheAddon] Switched language -> {lang}");

            SweepWatchedTextNodes(forceRetranslate: true);
            SweepWatchedTexNodes(forceRetranslate: true);

            var st = tree ?? (Engine.GetMainLoop() as SceneTree);
            if (st?.Root != null)
            {
                IndexSubtree(st.Root, forceRetranslate: true);
            }
            OnLanguageChanged?.Invoke(lang);
        }

        public static void CycleLanguage(SceneTree tree = null)
        {
            string next = CurrentLang == "en" ? "vi" : "en";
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

            string trRes = TranslationServer.Translate(trimmed);
            if (!string.IsNullOrEmpty(trRes) && trRes != trimmed && !DynamicTextTranslator.ContainsCjk(trRes))
                return trimmed.Length == input.Length ? trRes : input.Replace(trimmed, trRes);

            string dyn = DynamicTextTranslator.TryTranslateDynamic(trimmed, CurrentLang);
            if (dyn != null)
            {
                string res = trimmed.Length == input.Length ? dyn : input.Replace(trimmed, dyn);
                if (DynamicTextTranslator.ContainsCjk(res) && res != input)
                {
                    // Second pass for nested CJK fragments inside dynamic messages (e.g. "Error: 缺少安装包")
                    string nested = TranslateResidualCjk(res, dict);
                    if (nested != res) res = nested;
                }
                return res;
            }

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

        private static string TranslateResidualCjk(string s, Dictionary<string, string> dict)
        {
            int sep = s.IndexOf(": ", StringComparison.Ordinal);
            if (sep > 0 && sep + 2 < s.Length)
            {
                string tail = s.Substring(sep + 2);
                if (DynamicTextTranslator.ContainsCjk(tail))
                {
                    string tt = TranslateLine(tail, dict);
                    if (tt != tail) return s.Substring(0, sep + 2) + tt;
                }
            }
            if (s.IndexOf('\n') >= 0)
            {
                string[] lines = s.Split('\n');
                bool changed = false;
                for (int i = 0; i < lines.Length; i++)
                {
                    if (!DynamicTextTranslator.ContainsCjk(lines[i])) continue;
                    string tl = TranslateLine(lines[i], dict);
                    if (tl != lines[i]) { lines[i] = tl; changed = true; }
                }
                if (changed) return string.Join("\n", lines);
            }
            return s;
        }

        private static string TranslateLine(string line, Dictionary<string, string> dict)
        {
            string lt = line.Trim();
            if (dict.TryGetValue(lt, out string v) && !string.IsNullOrEmpty(v))
                return lt.Length == line.Length ? v : line.Replace(lt, v);
            string trRes = TranslationServer.Translate(lt);
            if (!string.IsNullOrEmpty(trRes) && trRes != lt && !DynamicTextTranslator.ContainsCjk(trRes))
                return lt.Length == line.Length ? trRes : line.Replace(lt, trRes);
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

        private static bool IsTextNode(Node node)
        {
            return node is Label
                || node is RichTextLabel
                || node is Button
                || node is LineEdit
                || node is TextEdit
                || node is TabContainer
                || node is TabBar
                || node is ItemList
                || node is Tree
                || node is PopupMenu
                || node is Window;
        }

        private static bool IsOwnNode(Node node)
        {
            if (node.HasMeta(MetaOwn)) return true;
            var p = node.GetParent();
            if (p != null && p.HasMeta(MetaOwn))
            {
                node.SetMeta(MetaOwn, true);
                return true;
            }
            return false;
        }

        private static void OnNodeAdded(Node node)
        {
            if (node == null) return;

            bool isText = IsTextNode(node);
            bool isTex = !isText && (node is TextureRect || node is TextureButton || node is Sprite2D);
            bool isOptDlg = !isText && !isTex && node is DialogMainMenuOption;

            if (!isText && !isTex && !isOptDlg)
            {
                if (node is Control c && !string.IsNullOrEmpty(c.TooltipText) && !IsOwnNode(c))
                {
                    TrackTextNode(c);
                    ApplyTextToNode(c, forceRetranslate: false);
                }
                return;
            }

            if (IsOwnNode(node)) return;

            if (isOptDlg)
            {
                InjectOptionDialogLanguageRow((DialogMainMenuOption)node);
                return;
            }

            if (isText)
            {
                TrackTextNode(node);
                ApplyTextToNode(node, forceRetranslate: false);
                _pendingNewTextNodes.Add(node);
                return;
            }

            if (isTex)
            {
                if (ApplyTexturesToNode(node, forceRetranslate: false))
                {
                    TrackTexNode(node);
                }
                // Queue texture nodes for 1-frame recheck to catch _Ready() dynamic swaps (e.g. Help.cs HelpPC -> HelpMobile!)
                if (node is TextureRect || node is TextureButton)
                {
                    _pendingNewTexNodes.Add(node);
                }
            }
        }

        private static void TrackTextNode(Node node)
        {
            ulong id = node.GetInstanceId();
            if (_watchedTextIds.Add(id))
                _watchedTextNodes.Add(node);
        }

        private static void TrackTexNode(Node node)
        {
            ulong id = node.GetInstanceId();
            if (_watchedTexIds.Add(id))
                _watchedTexNodes.Add(node);
        }

        private static void IndexSubtree(Node node, bool forceRetranslate)
        {
            if (node == null || !GodotObject.IsInstanceValid(node) || IsOwnNode(node)) return;

            if (node is DialogMainMenuOption optDlg)
            {
                InjectOptionDialogLanguageRow(optDlg);
            }
            else if (IsTextNode(node))
            {
                TrackTextNode(node);
                ApplyTextToNode(node, forceRetranslate);
            }
            else if (node is TextureRect || node is TextureButton || node is Sprite2D)
            {
                if (ApplyTexturesToNode(node, forceRetranslate))
                    TrackTexNode(node);
            }
            else if (node is Control c && !string.IsNullOrEmpty(c.TooltipText))
            {
                TrackTextNode(c);
                ApplyTextToNode(c, forceRetranslate);
            }

            int count = node.GetChildCount();
            for (int i = 0; i < count; i++)
            {
                IndexSubtree(node.GetChild(i), forceRetranslate);
            }
        }

        public static void OnFrame(Node sceneManager)
        {
            if (!_initialized || CurrentLang == "zh") return;

            // Process newly-added UI text nodes immediately after _Ready()
            if (_pendingNewTextNodes.Count > 0)
            {
                for (int i = 0; i < _pendingNewTextNodes.Count; i++)
                {
                    var n = _pendingNewTextNodes[i];
                    if (n != null && GodotObject.IsInstanceValid(n))
                        ApplyTextToNode(n, forceRetranslate: false);
                }
                _pendingNewTextNodes.Clear();
            }

            // Process newly-added UI texture nodes immediately after _Ready() (catches Help.cs HelpMobile swap!)
            if (_pendingNewTexNodes.Count > 0)
            {
                for (int i = 0; i < _pendingNewTexNodes.Count; i++)
                {
                    var n = _pendingNewTexNodes[i];
                    if (n != null && GodotObject.IsInstanceValid(n))
                    {
                        if (ApplyTexturesToNode(n, forceRetranslate: false))
                            TrackTexNode(n);
                    }
                }
                _pendingNewTexNodes.Clear();
            }

            var sl = SceneManager.Instance?.scaneLoading;
            bool hasLoadingOverlay = sl != null && GodotObject.IsInstanceValid(sl);
            if (hasLoadingOverlay)
            {
                TranslateLoadingOverlaySubtree(sl);
            }

            bool isLoading = (SceneManager.Instance != null && SceneManager.Instance.isLoading) || hasLoadingOverlay;
            int interval = isLoading ? 2 : (SceneManager.CurrentScene == "TowerDefense" ? 15 : 8);
            if (++_scanTimer < interval) return;
            _scanTimer = 0;

            SweepWatchedTextNodes(forceRetranslate: false);
        }

        private static void TranslateLoadingOverlaySubtree(Node node)
        {
            if (node == null || !GodotObject.IsInstanceValid(node)) return;
            if (node is Label || node is RichTextLabel)
                ApplyTextToNode(node, forceRetranslate: false);
            int count = node.GetChildCount();
            for (int i = 0; i < count; i++)
                TranslateLoadingOverlaySubtree(node.GetChild(i));
        }

        private static void SweepWatchedTextNodes(bool forceRetranslate)
        {
            int i = 0;
            while (i < _watchedTextNodes.Count)
            {
                var node = _watchedTextNodes[i];
                if (node == null || !GodotObject.IsInstanceValid(node))
                {
                    int last = _watchedTextNodes.Count - 1;
                    _watchedTextNodes[i] = _watchedTextNodes[last];
                    _watchedTextNodes.RemoveAt(last);
                    continue;
                }

                if (forceRetranslate || (node is CanvasItem ci && ci.IsVisibleInTree()) || (node is Window w && w.Visible) || !(node is CanvasItem))
                {
                    ApplyTextToNode(node, forceRetranslate);
                }
                i++;
            }

            if (_watchedTextIds.Count > _watchedTextNodes.Count * 2 + 256)
            {
                _watchedTextIds.Clear();
                for (int k = 0; k < _watchedTextNodes.Count; k++)
                {
                    if (GodotObject.IsInstanceValid(_watchedTextNodes[k]))
                        _watchedTextIds.Add(_watchedTextNodes[k].GetInstanceId());
                }
            }
        }

        private static void SweepWatchedTexNodes(bool forceRetranslate)
        {
            int i = 0;
            while (i < _watchedTexNodes.Count)
            {
                var node = _watchedTexNodes[i];
                if (node == null || !GodotObject.IsInstanceValid(node))
                {
                    int last = _watchedTexNodes.Count - 1;
                    _watchedTexNodes[i] = _watchedTexNodes[last];
                    _watchedTexNodes.RemoveAt(last);
                    continue;
                }
                ApplyTexturesToNode(node, forceRetranslate);
                i++;
            }
        }

        private static void ApplyTextToNode(Node node, bool forceRetranslate)
        {
            if (CurrentLang != "zh")
            {
                if (node is CheckBox cb)
                {
                    string t = cb.Text;
                    if (t == "GPU Optimization") cb.Text = "GPU Boost";
                    else if (t == "Giao Diện Mới") cb.Text = "UI Mới";
                    else if (t == "Giao Diện Ngang") cb.Text = "UI Ngang";
                }
                else if (node is Button tabBtn)
                {
                    string t = tabBtn.Text;
                    if (t == "Description" || t == "Giới Thiệu")
                        tabBtn.Text = CurrentLang == "vi" ? "T.Tin" : "Info";
                    else if (t == "Costumes" || t == "Trang Phục")
                        tabBtn.Text = "Skin";
                }
                else if (node is Label tabLbl)
                {
                    string t = tabLbl.Text;
                    if (t == "GPU Optimization")
                        tabLbl.Text = "GPU Boost";
                    else if (t == "Giao Diện Mới")
                        tabLbl.Text = "UI Mới";
                    else if (t == "Giao Diện Ngang")
                        tabLbl.Text = "UI Ngang";
                    else if (t == "LOAD_STARTUP")
                        tabLbl.Text = CurrentLang == "vi" ? "Đang khởi động..." : "Starting up...";
                    else if (t == "Description" || t == "Giới Thiệu")
                        tabLbl.Text = CurrentLang == "vi" ? "T.Tin" : "Info";
                    else if (t == "Costumes" || t == "Trang Phục")
                        tabLbl.Text = "Skin";
                }
            }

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
                int cnt = ob.ItemCount;
                for (int i = 0; i < cnt; i++)
                {
                    string it = ob.GetItemText(i);
                    if (forceRetranslate || DynamicTextTranslator.ContainsCjk(it))
                    {
                        if (TryResolveText(ob, "_hz_ob_" + i, it, forceRetranslate, out string next))
                            ob.SetItemText(i, next);
                    }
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
                int cnt = tc.GetTabCount();
                for (int i = 0; i < cnt; i++)
                {
                    string tt = tc.GetTabTitle(i);
                    if (forceRetranslate || DynamicTextTranslator.ContainsCjk(tt))
                    {
                        if (TryResolveText(tc, "_hz_tab_" + i, tt, forceRetranslate, out string next))
                            tc.SetTabTitle(i, next);
                    }
                }
            }
            else if (node is TabBar tb)
            {
                int cnt = tb.TabCount;
                for (int i = 0; i < cnt; i++)
                {
                    string tt = tb.GetTabTitle(i);
                    if (forceRetranslate || DynamicTextTranslator.ContainsCjk(tt))
                    {
                        if (TryResolveText(tb, "_hz_tbar_" + i, tt, forceRetranslate, out string next))
                            tb.SetTabTitle(i, next);
                    }
                }
            }
            else if (node is ItemList il)
            {
                int cnt = il.ItemCount;
                for (int i = 0; i < cnt; i++)
                {
                    string it = il.GetItemText(i);
                    if (forceRetranslate || DynamicTextTranslator.ContainsCjk(it))
                    {
                        if (TryResolveText(il, "_hz_il_" + i, it, forceRetranslate, out string next))
                            il.SetItemText(i, next);
                    }
                }
            }
            else if (node is Tree tree)
            {
                TranslateTreeNode(tree, forceRetranslate);
            }
            else if (node is PopupMenu pm)
            {
                int cnt = pm.ItemCount;
                for (int i = 0; i < cnt; i++)
                {
                    string it = pm.GetItemText(i);
                    if (forceRetranslate || DynamicTextTranslator.ContainsCjk(it))
                    {
                        if (TryResolveText(pm, "_hz_pm_" + i, it, forceRetranslate, out string next))
                            pm.SetItemText(i, next);
                    }
                }
            }
            else if (node is Window win)
            {
                string title = win.Title;
                if (TryResolveText(win, MetaOrigTitle, title, forceRetranslate, out string nextTitle))
                    win.Title = nextTitle;
                if (win is AcceptDialog ad)
                {
                    string dt = ad.DialogText;
                    if (TryResolveText(ad, MetaOrigText, dt, forceRetranslate, out string nextDt))
                        ad.DialogText = nextDt;
                }
            }

            if (node is Control ctrl)
            {
                string tip = ctrl.TooltipText;
                if (!string.IsNullOrEmpty(tip) && (forceRetranslate || DynamicTextTranslator.ContainsCjk(tip)))
                {
                    if (TryResolveText(ctrl, MetaOrigTip, tip, forceRetranslate, out string nextTip))
                        ctrl.TooltipText = nextTip;
                }
            }
        }

        private static void TranslateTreeNode(Tree tree, bool forceRetranslate)
        {
            int cols = tree.Columns;
            for (int c = 0; c < cols; c++)
            {
                string ct = tree.GetColumnTitle(c);
                if (forceRetranslate || DynamicTextTranslator.ContainsCjk(ct))
                {
                    if (TryResolveText(tree, "_hz_tcol_" + c, ct, forceRetranslate, out string next))
                        tree.SetColumnTitle(c, next);
                }
            }

            var root = tree.GetRoot();
            if (root == null) return;
            int budget = 400;
            TranslateTreeItemRecursive(root, cols, ref budget);
        }

        private static void TranslateTreeItemRecursive(TreeItem item, int cols, ref int budget)
        {
            while (item != null && budget > 0)
            {
                budget--;
                for (int c = 0; c < cols; c++)
                {
                    string txt = item.GetText(c);
                    if (!string.IsNullOrEmpty(txt) && DynamicTextTranslator.ContainsCjk(txt))
                    {
                        string tr = TranslateString(txt);
                        if (tr != txt) item.SetText(c, tr);
                    }
                    string tip = item.GetTooltipText(c);
                    if (!string.IsNullOrEmpty(tip) && DynamicTextTranslator.ContainsCjk(tip))
                    {
                        string trTip = TranslateString(tip);
                        if (trTip != tip) item.SetTooltipText(c, trTip);
                    }
                }
                var firstChild = item.GetFirstChild();
                if (firstChild != null)
                    TranslateTreeItemRecursive(firstChild, cols, ref budget);
                item = item.GetNext();
            }
        }

        private static bool TryResolveText(Node node, StringName metaKey, string cur, bool forceRetranslate, out string result)
        {
            result = null;
            if (string.IsNullOrEmpty(cur)) return false;

            if (DynamicTextTranslator.ContainsCjk(cur))
            {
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

        // Zero-closure texture slot swaps! Also handles runtime texture replacements (e.g. Help.cs HelpPC -> HelpMobile).
        private static bool ApplyTexturesToNode(Node node, bool forceRetranslate)
        {
            if (node is TextureRect tr)
            {
                if (TryComputeSwappedTexture(tr, tr.Texture, MetaTexOrigT, MetaTexLangT, forceRetranslate, out Texture2D next, out bool hasLoc))
                    tr.Texture = next;
                return hasLoc;
            }
            if (node is Sprite2D sp)
            {
                if (TryComputeSwappedTexture(sp, sp.Texture, MetaTexOrigS, MetaTexLangS, forceRetranslate, out Texture2D next, out bool hasLoc))
                    sp.Texture = next;
                return hasLoc;
            }
            if (node is TextureButton tb)
            {
                bool any = false;
                if (TryComputeSwappedTexture(tb, tb.TextureNormal, MetaTexOrigN, MetaTexLangN, forceRetranslate, out var tN, out var hN)) tb.TextureNormal = tN; any |= hN;
                if (TryComputeSwappedTexture(tb, tb.TexturePressed, MetaTexOrigP, MetaTexLangP, forceRetranslate, out var tP, out var hP)) tb.TexturePressed = tP; any |= hP;
                if (TryComputeSwappedTexture(tb, tb.TextureHover, MetaTexOrigH, MetaTexLangH, forceRetranslate, out var tH, out var hH)) tb.TextureHover = tH; any |= hH;
                if (TryComputeSwappedTexture(tb, tb.TextureDisabled, MetaTexOrigD, MetaTexLangD, forceRetranslate, out var tD, out var hD)) tb.TextureDisabled = tD; any |= hD;
                if (TryComputeSwappedTexture(tb, tb.TextureFocused, MetaTexOrigF, MetaTexLangF, forceRetranslate, out var tF, out var hF)) tb.TextureFocused = tF; any |= hF;
                return any;
            }
            return false;
        }

        private static bool TryComputeSwappedTexture(
            Node node,
            Texture2D cur,
            StringName metaOrig,
            StringName metaLang,
            bool forceRetranslate,
            out Texture2D replacement,
            out bool hasLocalizedSlot)
        {
            replacement = null;
            hasLocalizedSlot = false;
            if (cur == null) return false;

            string curPath = cur.ResourcePath ?? "";
            bool curIsManifestTex = !string.IsNullOrEmpty(curPath) && _texManifest.ContainsKey(curPath);

            if (!node.HasMeta(metaOrig))
            {
                if (!curIsManifestTex) return false;
                node.SetMeta(metaOrig, cur);
            }
            else if (curIsManifestTex)
            {
                // Detect when game script replaced Texture dynamically in _Ready() (e.g. HelpPC.png -> HelpMobile.png)!
                var prevOrig = node.GetMeta(metaOrig).AsGodotObject() as Texture2D;
                if (prevOrig == null || prevOrig.ResourcePath != curPath)
                {
                    node.SetMeta(metaOrig, cur);
                    if (node.HasMeta(metaLang)) node.RemoveMeta(metaLang);
                }
                else if (CurrentLang != "zh")
                {
                    // Game re-assigned the original raw texture again -> force reswap!
                    if (node.HasMeta(metaLang)) node.RemoveMeta(metaLang);
                }
            }

            hasLocalizedSlot = true;

            if (!forceRetranslate && node.HasMeta(metaLang) && node.GetMeta(metaLang).AsString() == CurrentLang)
                return false;

            var origTex = node.GetMeta(metaOrig).AsGodotObject() as Texture2D;
            if (origTex == null) return false;

            if (CurrentLang == "zh")
            {
                node.SetMeta(metaLang, "zh");
                replacement = origTex;
                return true;
            }

            var locTex = GetLocalizedTexture(origTex.ResourcePath, CurrentLang);
            if (locTex != null)
            {
                node.SetMeta(metaLang, CurrentLang);
                replacement = locTex;
                return true;
            }
            return false;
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
                MarkOwnNode(row);
                row.AddThemeConstantOverride("separation", 5);

                var lbl = new Label { Name = "HeagonLangLabel", Text = T("Lang:", "Ngôn ngữ:") };
                MarkOwnNode(lbl);
                if (UiFont != null) lbl.AddThemeFontOverride("font", UiFont);
                lbl.AddThemeFontSizeOverride("font_size", 15);
                row.AddChild(lbl);

                Button mkBtn(string code, string caption)
                {
                    var b = new Button { Name = "HeagonLang_" + code, Text = caption, CustomMinimumSize = new Vector2(64, 30) };
                    MarkOwnNode(b);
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
