using System;
using System.Collections.Generic;
using System.Text.Json;
using Godot;

namespace PvzheAddon
{
    /// <summary>
    /// English, Vietnamese, and Simplified Chinese runtime localization.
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
        private static readonly StringName MetaLvKey = new StringName("_hz_lv_key");
        private static readonly StringName MetaLvMode = new StringName("_hz_lv_mode");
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
        private static Dictionary<string, (string en, string vi)> _levelCardTitles = new Dictionary<string, (string, string)>(StringComparer.Ordinal);
        private static readonly Dictionary<string, ImageTexture> _texCache = new Dictionary<string, ImageTexture>(StringComparer.Ordinal);

        // Flat registries of only live UI text, localized-texture, and level-card nodes
        private static readonly List<Node> _watchedTextNodes = new List<Node>(256);
        private static readonly List<Node> _watchedTexNodes = new List<Node>(64);
        private static readonly List<DragMenuSelectItemlevel> _watchedLevelCards = new List<DragMenuSelectItemlevel>(64);
        private static readonly List<Node> _pendingNewTextNodes = new List<Node>(32);
        private static readonly List<Node> _pendingNewTexNodes = new List<Node>(32);
        private static readonly List<DragMenuSelectItemlevel> _pendingLevelCards = new List<DragMenuSelectItemlevel>(32);
        private static readonly HashSet<ulong> _watchedTextIds = new HashSet<ulong>();
        private static readonly HashSet<ulong> _watchedTexIds = new HashSet<ulong>();
        private static readonly HashSet<ulong> _watchedLevelCardIds = new HashSet<ulong>();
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
                LoadLevelCardTitles();

                CurrentLang = LoadSavedOrDetectLanguage();
                TranslationServer.SetLocale(CurrentLang);
                GD.Print($"[PvzheAddon] LocaleManager initialized: lang={CurrentLang}, extraEn={_extraEn.Count}, extraVi={_extraVi.Count}, textures={_texManifest.Count}, levelCards={_levelCardTitles.Count}");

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
                "res://Asset/Translate/Translate.vi.translation",
                "res://Asset/Translate/Translate.zh.translation"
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

        private static void LoadLevelCardTitles()
        {
            var dict = new Dictionary<string, (string, string)>(StringComparer.Ordinal);
            var raw = LoadJsonMap("res://Asset/Translate/heagon_level_cards.json");
            foreach (var kv in raw)
            {
                int sep = kv.Value.IndexOf('\u001f');
                if (sep >= 0)
                    dict[kv.Key] = (kv.Value.Substring(0, sep), kv.Value.Substring(sep + 1));
                else
                    dict[kv.Key] = (kv.Value, kv.Value);
            }
            _levelCardTitles = dict;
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
                string sys = OS.GetLocaleLanguage() ?? "";
                if (sys.StartsWith("vi", StringComparison.OrdinalIgnoreCase)) return "vi";
                if (sys.StartsWith("zh", StringComparison.OrdinalIgnoreCase)) return "zh";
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
            SweepWatchedLevelCards();

            var st = tree ?? (Engine.GetMainLoop() as SceneTree);
            if (st?.Root != null)
            {
                IndexSubtree(st.Root, forceRetranslate: true);
            }
            OnLanguageChanged?.Invoke(lang);
        }

        public static void CycleLanguage(SceneTree tree = null)
        {
            string next = CurrentLang switch
            {
                "en" => "vi",
                "vi" => "zh",
                _ => "en"
            };
            SetLanguage(next, tree);
        }

        public static string T(string en, string vi, string zh)
        {
            return CurrentLang switch
            {
                "vi" => vi,
                "zh" => zh,
                _ => en
            };
        }

        // The game saves rendered HUD text. Resolve known titles only on restore,
        // leaving custom levels, save data and unrelated labels untouched.
        public static string RestoreLevelTitle(string saved)
        {
            if (string.IsNullOrEmpty(saved)) return saved;
            string title = saved.Trim();
            foreach (var entry in _extraEn)
            {
                if (!entry.Key.Contains(" - ") || !_extraVi.TryGetValue(entry.Key, out var vi)) continue;
                if (title != entry.Key && title != entry.Value && title != vi) continue;
                string name = CurrentLang == "vi" ? vi : CurrentLang == "zh" ? entry.Key : entry.Value;
                return saved.Replace(title, name);
            }
            return TranslateString(saved);
        }

        public static string RestoreDifficulty(string saved)
        {
            if (string.IsNullOrEmpty(saved)) return saved;
            string value = saved.Trim().TrimStart('·', ' ').Trim();
            foreach (var prefix in new[] { "Difficulty:", "Độ khó:", "难度:", "难度：" })
                if (value.StartsWith(prefix, StringComparison.Ordinal)) value = value.Substring(prefix.Length).Trim();
            string original = value switch {
                "Normal" or "Thường" or "正常" => "正常",
                "Hard" or "Khó" or "困难" => "困难",
                "Ultimate" or "Cực hạn" or "极限" => "极限",
                _ => null
            };
            return original == null ? saved : TranslateString("难度:" + original);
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

            if (TryTranslateBbCodeWrapped(trimmed, dict, out string bbRes))
                return trimmed.Length == input.Length ? bbRes : input.Replace(trimmed, bbRes);

            string residual = TranslateResidualCjk(trimmed, dict);
            if (residual != trimmed)
                return trimmed.Length == input.Length ? residual : input.Replace(trimmed, residual);

            return input;
        }

        private static bool TryTranslateBbCodeWrapped(string s, Dictionary<string, string> dict, out string result)
        {
            result = null;
            if (string.IsNullOrEmpty(s) || s[0] != '[') return false;

            int start = 0;
            while (start < s.Length && s[start] == '[')
            {
                if (start + 1 < s.Length && s[start + 1] == '/') break;
                int close = s.IndexOf(']', start + 1);
                if (close < 0) break;
                start = close + 1;
            }

            int end = s.Length;
            while (end > start && s[end - 1] == ']')
            {
                int open = s.LastIndexOf("[/", end - 2, StringComparison.Ordinal);
                if (open < start) break;
                int close = s.IndexOf(']', open + 2);
                if (close != end - 1) break;
                end = open;
            }

            if (start == 0 && end == s.Length) return false;
            if (end <= start) return false;

            string inner = s.Substring(start, end - start);
            if (!DynamicTextTranslator.ContainsCjk(inner)) return false;

            string trInner = TranslateLine(inner, dict);
            if (trInner == inner && inner.IndexOf('\n') >= 0)
                trInner = TranslateString(inner);
            if (trInner != inner)
            {
                result = s.Substring(0, start) + trInner + s.Substring(end);
                return true;
            }
            return false;
        }

        private static string TranslateResidualCjk(string s, Dictionary<string, string> dict)
        {
            int dotSep = s.IndexOf(" · ", StringComparison.Ordinal);
            if (dotSep > 0)
            {
                string head = s.Substring(0, dotSep);
                string tail = s.Substring(dotSep + 3);
                string tHead = DynamicTextTranslator.ContainsCjk(head) ? TranslateLevelPrefix(head, dict) : head;
                string tTail = DynamicTextTranslator.ContainsCjk(tail) ? TranslateLine(tail, dict) : tail;
                if (tHead != head || tTail != tail)
                    return tHead + " · " + tTail;
            }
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

        private static string TranslateLevelPrefix(string head, Dictionary<string, string> dict)
        {
            string direct = TranslateLine(head, dict);
            if (direct != head && !DynamicTextTranslator.ContainsCjk(direct)) return direct;

            int dash = head.LastIndexOf('-');
            if (dash > 0 && dash + 1 < head.Length)
            {
                string namePart = head.Substring(0, dash).Trim();
                string numPart = head.Substring(dash + 1).Trim();
                if (!string.IsNullOrEmpty(namePart) && !string.IsNullOrEmpty(numPart))
                {
                    string spaced = namePart + " - " + numPart;
                    string tSpaced = TranslateLine(spaced, dict);
                    if (tSpaced != spaced && !DynamicTextTranslator.ContainsCjk(tSpaced)) return tSpaced;

                    string compact = namePart + "-" + numPart;
                    string tCompact = TranslateLine(compact, dict);
                    if (tCompact != compact && !DynamicTextTranslator.ContainsCjk(tCompact)) return tCompact;

                    string tName = TranslateLine(namePart, dict);
                    if (tName != namePart && !DynamicTextTranslator.ContainsCjk(tName))
                        return tName + " - " + numPart;
                }
            }
            return direct;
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
            if (TryTranslateBbCodeWrapped(lt, dict, out string bb))
                return lt.Length == line.Length ? bb : line.Replace(lt, bb);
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
                || node is Window
                || node is DialogBoxTips
                || node is DialogBoxChoose;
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
            bool isLvCard = !isText && !isTex && !isOptDlg && node is DragMenuSelectItemlevel;

            if (!isText && !isTex && !isOptDlg && !isLvCard)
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

            if (isLvCard)
            {
                var card = (DragMenuSelectItemlevel)node;
                TrackLevelCard(card);
                _pendingLevelCards.Add(card);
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
                // Queue texture nodes for 1-frame recheck to catch _Ready()/Init() dynamic swaps
                // (Help.cs HelpMobile, StarExchangeContainner chapterTexture, DragMenuSelectItemChapter sprite, AwardSettlement ImageSprite!)
                if (node is TextureRect || node is TextureButton || IsDragMenuSprite(node) || node.Name == "ImageSprite")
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

        private static bool IsDragMenuSprite(Node node)
        {
            if (!(node is Sprite2D)) return false;
            var p = node.GetParent();
            return p is DragMenuSelectItem || p?.GetParent() is DragMenuSelectItem;
        }

        private static void TrackLevelCard(DragMenuSelectItemlevel card)
        {
            ulong id = card.GetInstanceId();
            if (_watchedLevelCardIds.Add(id))
                _watchedLevelCards.Add(card);
        }

        private static void IndexSubtree(Node node, bool forceRetranslate)
        {
            if (node == null || !GodotObject.IsInstanceValid(node) || IsOwnNode(node)) return;

            if (node is DialogMainMenuOption optDlg)
            {
                InjectOptionDialogLanguageRow(optDlg);
            }
            else if (node is DragMenuSelectItemlevel lvlCard)
            {
                TrackLevelCard(lvlCard);
                ApplyLevelCardPlaque(lvlCard);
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

            // Process newly-added UI texture nodes immediately after _Ready()/Init()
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

            // Process newly-added Level cards after LevelChoose.InitLevel assigns index & texture
            if (_pendingLevelCards.Count > 0)
            {
                for (int i = 0; i < _pendingLevelCards.Count; i++)
                {
                    var card = _pendingLevelCards[i];
                    if (card != null && GodotObject.IsInstanceValid(card))
                        ApplyLevelCardPlaque(card);
                }
                _pendingLevelCards.Clear();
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

        private static void SweepWatchedLevelCards()
        {
            int i = 0;
            while (i < _watchedLevelCards.Count)
            {
                var card = _watchedLevelCards[i];
                if (card == null || !GodotObject.IsInstanceValid(card))
                {
                    int last = _watchedLevelCards.Count - 1;
                    _watchedLevelCards[i] = _watchedLevelCards[last];
                    _watchedLevelCards.RemoveAt(last);
                    continue;
                }
                ApplyLevelCardPlaque(card);
                i++;
            }
            if (_watchedLevelCardIds.Count > _watchedLevelCards.Count * 2 + 128)
            {
                _watchedLevelCardIds.Clear();
                for (int k = 0; k < _watchedLevelCards.Count; k++)
                {
                    if (GodotObject.IsInstanceValid(_watchedLevelCards[k]))
                        _watchedLevelCardIds.Add(_watchedLevelCards[k].GetInstanceId());
                }
            }
        }

        private static void ApplyLevelCardPlaque(DragMenuSelectItemlevel card)
        {
            try
            {
                if (card == null || !GodotObject.IsInstanceValid(card) || card.graphics == null || !GodotObject.IsInstanceValid(card.graphics))
                    return;

                string saveKey = card.HasMeta(MetaLvKey) ? card.GetMeta(MetaLvKey).AsString() : "";
                string mode = card.HasMeta(MetaLvMode) ? card.GetMeta(MetaLvMode).AsString() : "";

                if (string.IsNullOrEmpty(saveKey))
                {
                    LevelChoose lc = FindAncestorLevelChoose(card);
                    if (lc != null && lc.currentChapter != null && lc.currentChapter.ContainsKey("Level"))
                    {
                        var arr = lc.currentChapter["Level"].AsGodotArray();
                        if (card.index >= 0 && card.index < arr.Count)
                        {
                            var lvDict = arr[card.index].AsGodotDictionary();
                            saveKey = lvDict.GetValueOrDefault("SaveKey", "").AsString();
                            mode = Global.Instance?.currentLevelChoose ?? "";
                            if (!string.IsNullOrEmpty(saveKey))
                            {
                                card.SetMeta(MetaLvKey, saveKey);
                                card.SetMeta(MetaLvMode, mode);
                            }
                        }
                    }
                }

                if (string.IsNullOrEmpty(saveKey) || !_levelCardTitles.TryGetValue(saveKey, out var pair))
                    return;

                var plaque = card.graphics.GetNodeOrNull<PanelContainer>("HeagonLevelPlaque");
                if (CurrentLang == "zh")
                {
                    if (plaque != null) plaque.Visible = false;
                    return;
                }

                string title = CurrentLang == "vi" ? pair.vi : pair.en;
                if (string.IsNullOrEmpty(title)) return;

                Label lbl;
                if (plaque == null)
                {
                    bool twoTier = mode == "Challenge" || mode == "Survival" || mode == "IZM2" || title.IndexOf('\n') >= 0;
                    Color borderCol = mode switch
                    {
                        "Challenge" => new Color(1.0f, 0.84f, 0.30f, 0.96f),
                        "Survival" => new Color(0.42f, 0.88f, 1.0f, 0.96f),
                        "Puzzle" or "IZM2" => new Color(0.84f, 0.56f, 1.0f, 0.96f),
                        _ => new Color(0.64f, 0.96f, 0.36f, 0.96f),
                    };
                    var sb = new StyleBoxFlat
                    {
                        BgColor = new Color(0.06f, 0.11f, 0.08f, 1.0f),
                        BorderColor = borderCol,
                        BorderWidthLeft = 3,
                        BorderWidthRight = 3,
                        BorderWidthTop = 3,
                        BorderWidthBottom = 3,
                        CornerRadiusTopLeft = 10,
                        CornerRadiusTopRight = 10,
                        CornerRadiusBottomLeft = 10,
                        CornerRadiusBottomRight = 10,
                        ContentMarginLeft = 8,
                        ContentMarginRight = 8,
                        ContentMarginTop = 4,
                        ContentMarginBottom = 4,
                    };
                    plaque = new PanelContainer
                    {
                        Name = "HeagonLevelPlaque",
                        MouseFilter = Control.MouseFilterEnum.Ignore,
                        ZIndex = 5,
                        Position = twoTier ? new Vector2(-72f, -118f) : new Vector2(-56f, -118f),
                        Size = twoTier ? new Vector2(278f, 98f) : new Vector2(262f, 84f),
                        CustomMinimumSize = twoTier ? new Vector2(278f, 98f) : new Vector2(262f, 84f),
                    };
                    MarkOwnNode(plaque);
                    plaque.AddThemeStyleboxOverride("panel", sb);

                    lbl = new Label
                    {
                        Name = "Title",
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center,
                        AutowrapMode = TextServer.AutowrapMode.WordSmart,
                        ClipText = true,
                        SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                        SizeFlagsVertical = Control.SizeFlags.ExpandFill,
                        MouseFilter = Control.MouseFilterEnum.Ignore,
                    };
                    MarkOwnNode(lbl);
                    if (UiFont != null) lbl.AddThemeFontOverride("font", UiFont);
                    lbl.AddThemeColorOverride("font_color", new Color(1.0f, 0.98f, 0.86f, 1.0f));
                    lbl.AddThemeColorOverride("font_outline_color", new Color(0f, 0f, 0f, 0.95f));
                    lbl.AddThemeConstantOverride("outline_size", 4);
                    plaque.AddChild(lbl);
                    card.graphics.AddChild(plaque);
                }
                else
                {
                    lbl = plaque.GetNodeOrNull<Label>("Title");
                }

                if (lbl != null)
                {
                    int len = title.Length;
                    bool hasNl = title.IndexOf('\n') >= 0;
                    int fsz = (!hasNl && len <= 12) ? 30
                            : (!hasNl && len <= 18) ? 25
                            : (len <= 26) ? 21
                            : (len <= 36) ? 18 : 16;
                    lbl.AddThemeFontSizeOverride("font_size", fsz);
                    lbl.Text = title;
                }
                plaque.Visible = true;
            }
            catch (Exception ex)
            {
                GD.PrintErr($"[PvzheAddon] ApplyLevelCardPlaque error: {ex.Message}");
            }
        }

        private static LevelChoose FindAncestorLevelChoose(Node n)
        {
            Node cur = n?.GetParent();
            int depth = 0;
            while (cur != null && depth++ < 12)
            {
                if (cur is LevelChoose lc) return lc;
                cur = cur.GetParent();
            }
            return null;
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
                    string n = tabLbl.Name;
                    if (n == "InformationTabLabel" || n == "CustomTabLabel")
                    {
                        // Official tab label box is only 20px wide (12..32) for 2 stacked CJK chars; widen to 34px & center cleanly!
                        tabLbl.OffsetLeft = 3f;
                        tabLbl.OffsetRight = 37f;
                        tabLbl.HorizontalAlignment = HorizontalAlignment.Center;
                        tabLbl.VerticalAlignment = VerticalAlignment.Center;
                        tabLbl.AutowrapMode = TextServer.AutowrapMode.Off;
                        tabLbl.AddThemeFontSizeOverride("font_size", 12);
                        tabLbl.Text = n == "InformationTabLabel"
                            ? (CurrentLang == "vi" ? "T.Tin" : "Info")
                            : "Skin";
                        return;
                    }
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
                    else if ((t == "Thất Bại" || t == "Failed") && SceneManager.CurrentScene == "LevelEditorStage")
                        tabLbl.Text = CurrentLang == "vi" ? "Thua" : "Loss";
                }
            }

            if (node is Label lbl)
            {
                string cur = lbl.Text;
                if (TryResolveText(lbl, MetaOrigText, cur, forceRetranslate, out string next))
                    lbl.Text = next;
                if ((lbl.Text == "Thất Bại" || lbl.Text == "Failed") && SceneManager.CurrentScene == "LevelEditorStage")
                    lbl.Text = CurrentLang == "vi" ? "Thua" : "Loss";
            }
            else if (node is DialogBoxTips tips)
            {
                string cur = tips.text;
                if (TryResolveText(tips, MetaOrigText, cur, forceRetranslate, out string next))
                    tips.text = next;
            }
            else if (node is DialogBoxChoose choose)
            {
                string cur = choose.text;
                if (TryResolveText(choose, MetaOrigText, cur, forceRetranslate, out string next))
                    choose.text = next;
            }
            else if (node is RichTextLabel rtl)
            {
                string cur = rtl.Text;
                bool handled = false;
                if (!string.IsNullOrEmpty(cur))
                {
                    if (TryResolveText(rtl, MetaOrigText, cur, forceRetranslate, out string next))
                    {
                        rtl.Text = next;
                        handled = true;
                    }
                }
                // Godot 4 RichTextLabel.Clear() + AppendText(...) updates GetParsedText() WITHOUT clearing .Text!
                // Always inspect GetParsedText() for CJK when CurrentLang != "zh" (catches DialogBoxMultiplayerLobby
                // SelectMode -> InputIp transitions and DialogBoxBattleFail cleanly).
                if (!handled && CurrentLang != "zh")
                {
                    string parsed = rtl.GetParsedText();
                    if (!string.IsNullOrEmpty(parsed) && DynamicTextTranslator.ContainsCjk(parsed))
                    {
                        string origBb = "[center]" + parsed + "[/center]";
                        rtl.SetMeta(MetaOrigText, origBb);
                        string tr = TranslateString(parsed);
                        if (tr != parsed)
                            rtl.Text = "[center]" + tr + "[/center]";
                    }
                }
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

        private static readonly System.Reflection.FieldInfo FiSbState = typeof(SandboxScreen).GetField("_state", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        private static readonly System.Reflection.FieldInfo FiSbStatus = typeof(SandboxScreen).GetField("_status", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        private static readonly System.Reflection.FieldInfo FiSbStacking = typeof(SandboxScreen).GetField("_stacking", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        private static readonly System.Reflection.FieldInfo FiSbInspector = typeof(SandboxScreen).GetField("_inspector", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

        public static void OnSandboxRefreshState(Node sandboxScreen)
        {
            if (!_initialized || CurrentLang == "zh" || sandboxScreen == null || !GodotObject.IsInstanceValid(sandboxScreen))
                return;
            try
            {
                if (FiSbState?.GetValue(sandboxScreen) is Label lState && GodotObject.IsInstanceValid(lState))
                    ApplyTextToNode(lState, forceRetranslate: false);
                if (FiSbStatus?.GetValue(sandboxScreen) is Label lStatus && GodotObject.IsInstanceValid(lStatus))
                    ApplyTextToNode(lStatus, forceRetranslate: false);
                if (FiSbStacking?.GetValue(sandboxScreen) is Button bStack && GodotObject.IsInstanceValid(bStack))
                    ApplyTextToNode(bStack, forceRetranslate: false);
                if (FiSbInspector?.GetValue(sandboxScreen) is Label lInsp && GodotObject.IsInstanceValid(lInsp))
                    ApplyTextToNode(lInsp, forceRetranslate: false);
            }
            catch { }
        }

        private static CanvasLayer _langModalLayer;

        private static StyleBoxFlat MakeLangModalBox(Color bg, Color border, int radius = 10, int bw = 2, int padH = 14, int padV = 10)
        {
            var sb = new StyleBoxFlat
            {
                BgColor = bg,
                BorderColor = border,
                BorderWidthLeft = bw,
                BorderWidthTop = bw,
                BorderWidthRight = bw,
                BorderWidthBottom = bw,
                CornerRadiusTopLeft = radius,
                CornerRadiusTopRight = radius,
                CornerRadiusBottomLeft = radius,
                CornerRadiusBottomRight = radius,
                ContentMarginLeft = padH,
                ContentMarginRight = padH,
                ContentMarginTop = padV,
                ContentMarginBottom = padV,
            };
            return sb;
        }

        private static void ApplyModalFont(Control c, int size)
        {
            if (UiFont != null) c.AddThemeFontOverride("font", UiFont);
            c.AddThemeFontSizeOverride("font_size", size);
        }

        private static Button MakeModalButton(string name, string text, Color bg, Color border, int fontSize, int minW = 240, int minH = 40)
        {
            var b = new Button { Name = name, Text = text, CustomMinimumSize = new Vector2(minW, minH) };
            MarkOwnNode(b);
            ApplyModalFont(b, fontSize);
            b.AddThemeStyleboxOverride("normal", MakeLangModalBox(bg, border, 8, 2, 14, 8));
            b.AddThemeStyleboxOverride("hover", MakeLangModalBox(bg.Lightened(0.10f), border, 8, 2, 14, 8));
            b.AddThemeStyleboxOverride("pressed", MakeLangModalBox(bg.Darkened(0.12f), border, 8, 2, 14, 8));
            b.AddThemeColorOverride("font_color", Colors.White);
            return b;
        }

        private static void CloseLangModal()
        {
            if (_langModalLayer != null && GodotObject.IsInstanceValid(_langModalLayer))
            {
                _langModalLayer.QueueFree();
            }
            _langModalLayer = null;
        }

        private static void OpenLanguagePickerModal(SceneTree tree)
        {
            if (tree == null || tree.Root == null) return;
            CloseLangModal();

            _langModalLayer = new CanvasLayer
            {
                Name = "HeagonLangModalLayer",
                Layer = 128,
                ProcessMode = Node.ProcessModeEnum.Always,
            };
            MarkOwnNode(_langModalLayer);

            var backdrop = new ColorRect
            {
                Name = "HeagonLangBackdrop",
                Color = new Color(0f, 0f, 0f, 0.62f),
                MouseFilter = Control.MouseFilterEnum.Stop,
            };
            backdrop.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            MarkOwnNode(backdrop);
            _langModalLayer.AddChild(backdrop);

            var center = new CenterContainer
            {
                Name = "HeagonLangCenter",
                MouseFilter = Control.MouseFilterEnum.Pass,
            };
            center.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            MarkOwnNode(center);
            _langModalLayer.AddChild(center);

            var card = new PanelContainer
            {
                Name = "HeagonLangCard",
                CustomMinimumSize = new Vector2(390, 0),
            };
            MarkOwnNode(card);
            card.AddThemeStyleboxOverride("panel", MakeLangModalBox(
                new Color(0.13f, 0.15f, 0.21f, 0.98f),
                new Color(0.48f, 0.56f, 0.68f, 0.95f),
                12, 2, 22, 18));
            center.AddChild(card);

            ShowLanguagePickerStep(card, tree);
            tree.Root.AddChild(_langModalLayer);
        }

        private static void ClearChildren(Node parent)
        {
            foreach (Node child in parent.GetChildren())
            {
                parent.RemoveChild(child);
                child.QueueFree();
            }
        }

        private static void ShowLanguagePickerStep(PanelContainer card, SceneTree tree)
        {
            ClearChildren(card);
            var vbox = new VBoxContainer { Name = "HeagonLangPickerBox" };
            MarkOwnNode(vbox);
            vbox.AddThemeConstantOverride("separation", 10);
            card.AddChild(vbox);

            var title = new Label
            {
                Name = "HeagonLangModalTitle",
                Text = T("Select Language", "Chọn ngôn ngữ", "选择语言"),
                HorizontalAlignment = HorizontalAlignment.Center,
            };
            MarkOwnNode(title);
            ApplyModalFont(title, 20);
            title.AddThemeColorOverride("font_color", new Color(0.95f, 0.90f, 0.55f, 1f));
            vbox.AddChild(title);

            (string code, string label)[] choices =
            {
                ("zh", "简体中文"),
                ("en", "English"),
                ("vi", "Tiếng Việt"),
            };

            foreach (var (code, label) in choices)
            {
                bool active = CurrentLang == code;
                string caption = active ? $"{label} ✓" : label;
                var bg = active ? new Color(0.15f, 0.34f, 0.20f, 0.96f) : new Color(0.20f, 0.23f, 0.31f, 0.96f);
                var border = active ? new Color(0.45f, 0.88f, 0.45f, 1f) : new Color(0.44f, 0.50f, 0.62f, 0.9f);
                var btn = MakeModalButton($"HeagonLangChoice_{code}", caption, bg, border, 17, 320, 42);
                btn.Pressed += () =>
                {
                    if (active) CloseLangModal();
                    else ShowLanguageConfirmStep(card, tree, code, label);
                };
                vbox.AddChild(btn);
            }

            var cancelBtn = MakeModalButton(
                "HeagonLangCancel",
                T("Cancel", "Hủy", "取消"),
                new Color(0.28f, 0.16f, 0.18f, 0.96f),
                new Color(0.75f, 0.42f, 0.45f, 0.9f),
                16, 320, 38);
            cancelBtn.Pressed += CloseLangModal;
            vbox.AddChild(cancelBtn);
        }

        private static void ShowLanguageConfirmStep(PanelContainer card, SceneTree tree, string targetCode, string targetLabel)
        {
            ClearChildren(card);
            var vbox = new VBoxContainer { Name = "HeagonLangConfirmBox" };
            MarkOwnNode(vbox);
            vbox.AddThemeConstantOverride("separation", 14);
            card.AddChild(vbox);

            var title = new Label
            {
                Name = "HeagonLangConfirmTitle",
                Text = T("Confirm Language Switch", "Xác nhận đổi ngôn ngữ", "确认切换语言"),
                HorizontalAlignment = HorizontalAlignment.Center,
            };
            MarkOwnNode(title);
            ApplyModalFont(title, 20);
            title.AddThemeColorOverride("font_color", new Color(0.95f, 0.90f, 0.55f, 1f));
            vbox.AddChild(title);

            var msg = new Label
            {
                Name = "HeagonLangConfirmMsg",
                Text = T(
                    $"Switch language to {targetLabel}?",
                    $"Xác nhận đổi ngôn ngữ sang {targetLabel}?",
                    $"确定将语言切换为 {targetLabel}？"),
                HorizontalAlignment = HorizontalAlignment.Center,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                CustomMinimumSize = new Vector2(340, 0),
            };
            MarkOwnNode(msg);
            ApplyModalFont(msg, 16);
            vbox.AddChild(msg);

            var actions = new HBoxContainer
            {
                Name = "HeagonLangConfirmActions",
                Alignment = BoxContainer.AlignmentMode.Center,
            };
            MarkOwnNode(actions);
            actions.AddThemeConstantOverride("separation", 14);
            vbox.AddChild(actions);

            var cancelBtn = MakeModalButton(
                "HeagonLangConfirmCancel",
                T("Cancel", "Hủy", "取消"),
                new Color(0.28f, 0.16f, 0.18f, 0.96f),
                new Color(0.75f, 0.42f, 0.45f, 0.9f),
                16, 145, 40);
            cancelBtn.Pressed += CloseLangModal;
            actions.AddChild(cancelBtn);

            var confirmBtn = MakeModalButton(
                "HeagonLangConfirmOk",
                T("Confirm", "Xác nhận", "确认"),
                new Color(0.15f, 0.38f, 0.22f, 0.96f),
                new Color(0.45f, 0.88f, 0.45f, 1f),
                16, 145, 40);
            confirmBtn.Pressed += () =>
            {
                CloseLangModal();
                SetLanguage(targetCode, tree);
            };
            actions.AddChild(confirmBtn);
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
                    Position = new Vector2(Math.Max(74f, shovelCb.Position.X - 18f), shovelCb.Position.Y + 54f),
                };
                MarkOwnNode(row);

                var btn = MakeModalButton(
                    "HeagonLangPickerBtn",
                    T("Language: English", "Ngôn ngữ: Tiếng Việt", "语言：简体中文"),
                    new Color(0.16f, 0.25f, 0.22f, 0.96f),
                    new Color(0.55f, 0.82f, 0.48f, 0.95f),
                    15, 250, 34);

                void RefreshBtnText(string _)
                {
                    if (GodotObject.IsInstanceValid(btn))
                        btn.Text = T("Language: English", "Ngôn ngữ: Tiếng Việt", "语言：简体中文");
                }

                row.TreeEntered += () =>
                {
                    OnLanguageChanged += RefreshBtnText;
                    RefreshBtnText(CurrentLang);
                };
                row.TreeExited += () =>
                {
                    OnLanguageChanged -= RefreshBtnText;
                    CloseLangModal();
                };
                btn.Pressed += () => OpenLanguagePickerModal(dlg.GetTree());

                row.AddChild(btn);
                parent.AddChild(row);
            }
            catch (Exception ex)
            {
                GD.PrintErr($"[PvzheAddon] InjectOptionDialogLanguageRow error: {ex.Message}");
            }
        }
    }
}
