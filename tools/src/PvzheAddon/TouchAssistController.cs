using System;
using System.Collections.Generic;
using System.Reflection;
using Godot;

namespace PvzheAddon
{
    /// <summary>
    /// Native Godot 4.7 Mobile Touch Assist overlay:
    ///  - Ultra-compact Main Menu language switch pill ("VI" / "EN").
    ///  - Per-Hero floating drag handle right above each movable Hero's head:
    ///      * ONLY appears in stages/plants that actually support movement (19 Hero/Shooting/Challenge/HybridPark/Apple
    ///        stages + Super Wall-nut Man / Robot DragMoveComponent). Zero movement UI on the 723 normal stages!
    ///      * Supports multiple Heroes simultaneously (even multi-touch!) with 1 handle per movable Hero stack.
    ///      * 100% grid-snapped: Heroes ONLY move through authoritative engine grid moves (TryMoveCell / TryMoveTo)
    ///        with a crisp grid-cell highlight box — physically impossible for a Hero to float off-grid.
    ///      * Auto-hides immediately whenever holding a Seed Packet, Upgrade Card, Shovel, or Glove so it NEVER
    ///        blocks planting or upgrading on any tile!
    ///  - Suppresses native MowerManager drag when holding a card or dragging a Hero handle so tapping a Hero to
    ///    plant an upgrade or Pumpkin never accidentally drags the Hero away.
    ///  - Context Right-Click "× CANCEL" / "× HỦY" button, Sandbox "R-Click Pick", Hammer touch-snap, widened
    ///    double-tap window, and compact draggable PAD/ĐK battle quick bar.
    /// </summary>
    public static class TouchAssistController
    {
        private enum DpadMode { AlwaysOff = 0, AlwaysOn = 1 }

        private sealed class HeroHandleSlot
        {
            public Panel HandlePanel;
            public Panel SnapBox;
            public StyleBoxFlat SnapValidStyle;
            public StyleBoxFlat SnapBlockedStyle;
            public StyleBoxFlat HandleNormalStyle;
            public StyleBoxFlat HandleDragStyle;

            public bool Active;
            public bool Visible;
            public bool IsMowerMove;
            public ulong PlantId;
            public TowerDefenseCharacter Plant;
            public DragMoveComponent DragComp;
            public Vector2I GridPos;

            public Vector2 CenterVp;
            public bool Dragging;
            public int TouchIndex = -1; // >=0 touch finger index; -2 real desktop mouse
            public Vector2 GrabOffsetVp;
            public Vector2I HoverGrid;
        }

        private const int MaxHeroHandles = 8;
        private const float HeroHandleSize = 36f;
        private const float HeroHandleHitRadiusSq = 30f * 30f; // generous 60px touch diameter centered on handle

        private static CanvasLayer _layer;
        private static Button _pillBtn;
        private static PanelContainer _barPanel;
        private static HBoxContainer _barBox;

        private static Button _menuLangBtn;
        private static Button _cancelBtn;
        private static Button _sandboxInspectBtn;
        private static bool _sandboxInspectArmed;

        // Per-Hero grid-snapped drag handle pool (pure MouseFilter.Ignore visuals + _Input router!)
        private static readonly HeroHandleSlot[] _heroSlots = new HeroHandleSlot[MaxHeroHandles];
        private static readonly List<(bool isMower, TowerDefenseCharacter plant, DragMoveComponent drag, Vector2I grid)> _discoveredHeroes
            = new List<(bool, TowerDefenseCharacter, DragMoveComponent, Vector2I)>(8);
        private static readonly HashSet<Vector2I> _seenMowerGrids = new HashSet<Vector2I>();
        private static readonly HashSet<ulong> _seenHeroIds = new HashSet<ulong>();
        private static int _heroScanCounter;
        private static bool _hasAnyMovableHero;
        private static ulong _suppressEmulMouseUntilFrame;
        private static Rect2 _cachedSeedBankRect = new Rect2(0, 0, 0, 0);

        // Optional compact D-Pad (OFF by default; toggleable in ĐK bar ONLY on Hero/movable stages!)
        private static Control _dpadRoot;
        private static Button _dpadUp, _dpadDown, _dpadLeft, _dpadRight, _dpadCycle;
        private static Label _dpadBadge;
        private static DpadMode _dpadMode = DpadMode.AlwaysOff;
        private static Vector2I _heldDir = Vector2I.Zero;
        private static double _repeatTimer;
        private static int _selectedMovableIdx;

        // Cached per-battle detection state
        private static ulong _cachedBattleControlId;
        private static bool _hasMousePressPlants;
        private static bool _cachedAimingActive;
        private static int _aimScanCounter;
        private static int _mousePressPresenceCounter;

        // Layout dirty-flagging
        private static Vector2 _lastViewportSize = Vector2.Zero;
        private static bool _layoutDirty = true;

        private static Button _btnDpadMode;
        private static Button _btnAutoSun;
        private static Button _btnPlantHp;
        private static Button _btnZombieHp;
        private static Button _btnPacketFront;
        private static Button _btnZoomIn;
        private static Button _btnZoomOut;
        private static Button _btnPlayers;
        private static Button _btnLang;

        private static readonly FieldInfo FiMowerPreviewSprite = typeof(TowerDefenseMowerManager).GetField("_previewSprite", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo FiMowerPreviewGrid = typeof(TowerDefenseMowerManager).GetField("_previewGridPosition", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo FiMowerIsDragging = typeof(TowerDefenseMowerManager).GetField("_isDraggingPreview", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo MiMowerMovePreview = typeof(TowerDefenseMowerManager).GetMethod("MovePreviewTo", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo MiMowerTryMove = typeof(TowerDefenseMowerManager).GetMethod("TryMoveCell", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        private static readonly MethodInfo MiMowerGetPos = typeof(TowerDefenseMowerManager).GetMethod("GetMowerPreviewPosition", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo MiDragTryMoveDir = typeof(DragMoveComponent).GetMethod("TryMoveInDirection", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo MiDragTryMoveTo = typeof(DragMoveComponent).GetMethod("TryMoveTo", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo MiMouseCancelAim = typeof(MousePressComponent).GetMethod("CancelAim", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo FiMouseDoubleWin = typeof(MousePressComponent).GetField("_doublePressWindow", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo MiZenCancelTool = typeof(ZenGardenScreen).GetMethod("CancelTool", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        private static readonly FieldInfo FiHammerSprite = typeof(TowerDefenseHammerMode).GetField("hammer", BindingFlags.Instance | BindingFlags.NonPublic);

        private static bool _barOpen;
        private static bool _lastBarInBattle;
        private static bool _lastBarInMainMenu;
        private static bool _lastBarHasMovable;
        private static bool _draggingPill;
        private static Vector2 _pillDragStart;
        private static Vector2 _pillPos = new Vector2(-1, -1);
        private static bool _pillMoved;
        private static bool _initialized;

        public static bool IsDraggingAnyHeroHandle
        {
            get
            {
                for (int i = 0; i < MaxHeroHandles; i++)
                {
                    var s = _heroSlots[i];
                    if (s != null && s.Dragging) return true;
                }
                return false;
            }
        }

        public static bool ShouldSuppressMowerInput()
        {
            if (IsDraggingAnyHeroHandle) return true;
            try
            {
                var td = TowerDefenseManager.Instance;
                var ppc = td?.GetPacketPickControl();
                if (ppc != null && GodotObject.IsInstanceValid(ppc) && ppc.IsPicking())
                    return true;
            }
            catch { }
            return false;
        }

        private static void SetVis(CanvasItem item, bool visible)
        {
            if (item != null && item.Visible != visible)
                item.Visible = visible;
        }

        public static void EnsureInitialized(Node anchor)
        {
            if (_layer != null && GodotObject.IsInstanceValid(_layer)) return;
            var tree = anchor?.GetTree();
            if (tree?.Root == null) return;

            _layer = new CanvasLayer
            {
                Name = "HeagonTouchAssistLayer",
                Layer = 120,
                ProcessMode = Node.ProcessModeEnum.Always,
            };
            LocaleManager.MarkOwnNode(_layer);
            tree.Root.AddChild(_layer);

            BuildHeroHandlePool();
            BuildMainMenuLangButton();
            BuildTouchPillAndBar();
            BuildCancelButton();
            BuildSandboxInspectButton();
            BuildVirtualDpad();

            if (!_initialized)
            {
                _initialized = true;
                LocaleManager.OnLanguageChanged += _ => RefreshLabels();
            }
            _layoutDirty = true;
            RefreshLabels();
            GD.Print("[PvzheAddon] TouchAssistController UI ready (per-Hero grid-snap handles + tiny VI/EN pill).");
        }

        private static StyleBoxFlat MakeBox(Color bg, Color border, int radius = 12, int bw = 2, int padH = 10, int padV = 6)
        {
            return new StyleBoxFlat
            {
                BgColor = bg,
                BorderColor = border,
                BorderWidthLeft = bw,
                BorderWidthRight = bw,
                BorderWidthTop = bw,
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
        }

        private static void StyleButton(Button b, Color bg, Color border, int fontSize = 15, int radius = 10, int padH = 10, int padV = 6)
        {
            LocaleManager.MarkOwnNode(b);
            var normal = MakeBox(bg, border, radius, 2, padH, padV);
            var pressed = MakeBox(bg.Lightened(0.22f), border.Lightened(0.25f), radius, 2, padH, padV);
            b.AddThemeStyleboxOverride("normal", normal);
            b.AddThemeStyleboxOverride("hover", normal);
            b.AddThemeStyleboxOverride("pressed", pressed);
            b.AddThemeStyleboxOverride("focus", normal);
            b.AddThemeColorOverride("font_color", new Color(0.97f, 0.98f, 1.0f));
            b.AddThemeColorOverride("font_outline_color", new Color(0f, 0f, 0f, 0.85f));
            b.AddThemeConstantOverride("outline_size", 2);
            b.AddThemeFontSizeOverride("font_size", fontSize);
            if (LocaleManager.UiFont != null) b.AddThemeFontOverride("font", LocaleManager.UiFont);
            b.FocusMode = Control.FocusModeEnum.None;
        }

        private static void BuildHeroHandlePool()
        {
            const float handleSz = HeroHandleSize;
            for (int i = 0; i < MaxHeroHandles; i++)
            {
                var slot = new HeroHandleSlot
                {
                    SnapValidStyle = MakeBox(new Color(0.22f, 0.95f, 0.35f, 0.24f), new Color(0.55f, 1.0f, 0.45f, 0.94f), 8, 3, 0, 0),
                    SnapBlockedStyle = MakeBox(new Color(0.95f, 0.32f, 0.18f, 0.24f), new Color(1.0f, 0.55f, 0.35f, 0.92f), 8, 3, 0, 0),
                    HandleNormalStyle = MakeBox(new Color(0.06f, 0.20f, 0.10f, 0.78f), new Color(0.52f, 0.98f, 0.44f, 0.95f), 18, 2, 0, 0),
                    HandleDragStyle = MakeBox(new Color(0.16f, 0.52f, 0.22f, 0.94f), new Color(0.88f, 1.0f, 0.55f, 1.0f), 18, 3, 0, 0),
                };

                // Grid-cell snap preview box (underneath handle, non-blocking)
                slot.SnapBox = new Panel
                {
                    Name = "HeagonHeroSnapBox_" + i,
                    Visible = false,
                    MouseFilter = Control.MouseFilterEnum.Ignore,
                };
                LocaleManager.MarkOwnNode(slot.SnapBox);
                slot.SnapBox.AddThemeStyleboxOverride("panel", slot.SnapValidStyle);
                _layer.AddChild(slot.SnapBox);

                // Pure visual circular drag handle (MouseFilter = Ignore -> NEVER grabs gui.mouse_focus or blocks Seed Bank!)
                var panel = new Panel
                {
                    Name = "HeagonHeroHandle_" + i,
                    CustomMinimumSize = new Vector2(handleSz, handleSz),
                    Size = new Vector2(handleSz, handleSz),
                    MouseFilter = Control.MouseFilterEnum.Ignore,
                    Visible = false,
                };
                LocaleManager.MarkOwnNode(panel);
                panel.AddThemeStyleboxOverride("panel", slot.HandleNormalStyle);

                // Crisp vector 4-way move arrows centered inside handle (0 font glyph dependency!)
                Vector2 c = new Vector2(handleSz * 0.5f, handleSz * 0.5f);
                Color arrowCol = new Color(0.95f, 1.0f, 0.90f, 0.98f);
                AddMiniArrow(panel, c, new[] { new Vector2(0, -12), new Vector2(5, -6), new Vector2(-5, -6) }, arrowCol);
                AddMiniArrow(panel, c, new[] { new Vector2(0, 12), new Vector2(5, 6), new Vector2(-5, 6) }, arrowCol);
                AddMiniArrow(panel, c, new[] { new Vector2(-12, 0), new Vector2(-6, -5), new Vector2(-6, 5) }, arrowCol);
                AddMiniArrow(panel, c, new[] { new Vector2(12, 0), new Vector2(6, -5), new Vector2(6, 5) }, arrowCol);
                AddMiniArrow(panel, c, new[] { new Vector2(-2.5f, -2.5f), new Vector2(2.5f, -2.5f), new Vector2(2.5f, 2.5f), new Vector2(-2.5f, 2.5f) }, new Color(0.65f, 1.0f, 0.55f, 1f));

                slot.HandlePanel = panel;
                _layer.AddChild(panel);
                _heroSlots[i] = slot;
            }
        }

        private static void AddMiniArrow(Control parent, Vector2 center, Vector2[] pts, Color color)
        {
            var poly = new Polygon2D
            {
                Position = center,
                Polygon = pts,
                Color = color,
                Antialiased = true,
            };
            LocaleManager.MarkOwnNode(poly);
            parent.AddChild(poly);
        }

        private static void BuildMainMenuLangButton()
        {
            // Ultra-compact language toggle ("VI" / "EN") taking minimal screen space!
            _menuLangBtn = new Button
            {
                Name = "HeagonMenuLangBtn",
                CustomMinimumSize = new Vector2(42, 28),
                Visible = false,
            };
            StyleButton(_menuLangBtn, new Color(0.10f, 0.24f, 0.14f, 0.86f), new Color(0.55f, 0.90f, 0.38f, 0.95f), 13, 10, 8, 3);
            _menuLangBtn.Pressed += () =>
            {
                LocaleManager.CycleLanguage(_layer.GetTree());
                RefreshLabels();
            };
            _layer.AddChild(_menuLangBtn);
        }

        private static void BuildTouchPillAndBar()
        {
            _pillBtn = new Button
            {
                Name = "HeagonTouchPill",
                Text = "PAD",
                CustomMinimumSize = new Vector2(46, 32),
            };
            StyleButton(_pillBtn, new Color(0.09f, 0.12f, 0.18f, 0.78f), new Color(0.45f, 0.82f, 1.0f, 0.85f), 13, 14, 8, 4);
            _pillBtn.GuiInput += OnPillGuiInput;
            _layer.AddChild(_pillBtn);

            _barPanel = new PanelContainer
            {
                Name = "HeagonTouchBar",
                Visible = false,
            };
            LocaleManager.MarkOwnNode(_barPanel);
            _barPanel.AddThemeStyleboxOverride("panel", MakeBox(new Color(0.06f, 0.08f, 0.12f, 0.86f), new Color(0.38f, 0.75f, 0.95f, 0.85f), 12, 2, 7, 5));

            _barBox = new HBoxContainer { Name = "HeagonTouchBarBox" };
            LocaleManager.MarkOwnNode(_barBox);
            _barBox.AddThemeConstantOverride("separation", 5);
            _barPanel.AddChild(_barBox);

            _btnDpadMode = MakeBarButton("D-Pad", new Color(0.16f, 0.34f, 0.22f, 0.92f), () =>
            {
                _dpadMode = _dpadMode == DpadMode.AlwaysOff ? DpadMode.AlwaysOn : DpadMode.AlwaysOff;
                RefreshLabels();
            });
            _btnAutoSun = MakeBarButton("AutoSun", new Color(0.42f, 0.30f, 0.08f, 0.92f), () =>
            {
                SunAutoCollector.Toggle();
                RefreshLabels();
            });
            _btnPlantHp = MakeBarButton("P-HP", new Color(0.14f, 0.28f, 0.18f, 0.92f), TogglePlantHealth);
            _btnZombieHp = MakeBarButton("Z-HP", new Color(0.36f, 0.14f, 0.18f, 0.92f), ToggleZombieHealth);
            _btnPacketFront = MakeBarButton("Top", new Color(0.24f, 0.22f, 0.34f, 0.92f), TogglePacketFront);
            _btnZoomIn = MakeBarButton("+", new Color(0.16f, 0.24f, 0.36f, 0.92f), () => TriggerZoom(true));
            _btnZoomOut = MakeBarButton("-", new Color(0.16f, 0.24f, 0.36f, 0.92f), () => TriggerZoom(false));
            _btnPlayers = MakeBarButton("P", new Color(0.28f, 0.24f, 0.14f, 0.92f), TogglePlayerStatus);
            _btnLang = MakeBarButton("VI", new Color(0.14f, 0.28f, 0.36f, 0.92f), () =>
            {
                LocaleManager.CycleLanguage(_layer.GetTree());
                RefreshLabels();
            });

            _layer.AddChild(_barPanel);
        }

        private static Button MakeBarButton(string text, Color bg, Action onPress)
        {
            var b = new Button { Name = "HeagonBarBtn_" + text, Text = text, CustomMinimumSize = new Vector2(40, 32) };
            StyleButton(b, bg, new Color(0.75f, 0.85f, 0.95f, 0.75f), 13, 8, 8, 4);
            b.Pressed += onPress;
            _barBox.AddChild(b);
            return b;
        }

        private static void OnPillGuiInput(InputEvent ev)
        {
            if (ev is InputEventScreenTouch st)
            {
                if (st.Pressed)
                {
                    _draggingPill = true;
                    _pillMoved = false;
                    _pillDragStart = st.Position;
                }
                else if (_draggingPill)
                {
                    _draggingPill = false;
                    if (!_pillMoved)
                    {
                        _barOpen = !_barOpen;
                        SetVis(_barPanel, _barOpen);
                        RefreshLabels();
                        _layoutDirty = true;
                        LayoutOverlays();
                    }
                }
            }
            else if (ev is InputEventScreenDrag sd && _draggingPill)
            {
                if ((sd.Position - _pillDragStart).Length() > 10f)
                {
                    _pillMoved = true;
                    _pillPos = _pillBtn.Position + sd.Relative;
                    _layoutDirty = true;
                    LayoutOverlays();
                }
            }
            else if (ev is InputEventMouseButton mb && mb.ButtonIndex == MouseButton.Left && !mb.Pressed && !_draggingPill)
            {
                _barOpen = !_barOpen;
                SetVis(_barPanel, _barOpen);
                RefreshLabels();
                _layoutDirty = true;
                LayoutOverlays();
            }
        }

        private static void BuildCancelButton()
        {
            _cancelBtn = new Button
            {
                Name = "HeagonCancelBtn",
                CustomMinimumSize = new Vector2(104, 44),
                Visible = false,
            };
            StyleButton(_cancelBtn, new Color(0.72f, 0.14f, 0.14f, 0.90f), new Color(1.0f, 0.75f, 0.72f, 0.95f), 15, 14, 10, 5);
            _cancelBtn.Pressed += ExecuteCancelRightClick;
            _layer.AddChild(_cancelBtn);
        }

        private static void BuildSandboxInspectButton()
        {
            _sandboxInspectBtn = new Button
            {
                Name = "HeagonSandboxInspectBtn",
                CustomMinimumSize = new Vector2(124, 40),
                Visible = false,
            };
            StyleButton(_sandboxInspectBtn, new Color(0.18f, 0.26f, 0.42f, 0.88f), new Color(0.55f, 0.82f, 1.0f, 0.95f), 14, 12, 10, 5);
            _sandboxInspectBtn.Pressed += () =>
            {
                _sandboxInspectArmed = !_sandboxInspectArmed;
                RefreshLabels();
            };
            _layer.AddChild(_sandboxInspectBtn);
        }

        private static void BuildVirtualDpad()
        {
            // Compact optional D-Pad (OFF by default; positioned on far-left margin outside lawn when toggled ON)
            _dpadRoot = new Control
            {
                Name = "HeagonVirtualDpad",
                CustomMinimumSize = new Vector2(154, 154),
                Size = new Vector2(154, 154),
                MouseFilter = Control.MouseFilterEnum.Ignore,
                Visible = false,
            };
            LocaleManager.MarkOwnNode(_dpadRoot);

            const float sz = 48f;
            const float gap = 3f;
            float cx = 53f;
            float cy = 53f;

            _dpadUp = MakeDirButton(new Vector2(cx, cy - sz - gap), new Vector2(sz, sz), Vector2I.Up);
            _dpadDown = MakeDirButton(new Vector2(cx, cy + sz + gap), new Vector2(sz, sz), Vector2I.Down);
            _dpadLeft = MakeDirButton(new Vector2(cx - sz - gap, cy), new Vector2(sz, sz), Vector2I.Left);
            _dpadRight = MakeDirButton(new Vector2(cx + sz + gap, cy), new Vector2(sz, sz), Vector2I.Right);

            _dpadCycle = new Button
            {
                Name = "HeagonDpadCycle",
                Text = "NEXT",
                Position = new Vector2(cx + 3, cy + 3),
                Size = new Vector2(sz - 6, sz - 6),
            };
            StyleButton(_dpadCycle, new Color(0.16f, 0.28f, 0.16f, 0.78f), new Color(0.65f, 0.95f, 0.50f, 0.85f), 12, 21, 2, 2);
            _dpadCycle.Pressed += CycleMovableTarget;
            _dpadRoot.AddChild(_dpadCycle);

            _dpadBadge = new Label
            {
                Name = "HeagonDpadBadge",
                Position = new Vector2(0, -19),
                Size = new Vector2(154, 18),
                HorizontalAlignment = HorizontalAlignment.Center,
            };
            LocaleManager.MarkOwnNode(_dpadBadge);
            if (LocaleManager.UiFont != null) _dpadBadge.AddThemeFontOverride("font", LocaleManager.UiFont);
            _dpadBadge.AddThemeFontSizeOverride("font_size", 12);
            _dpadBadge.AddThemeColorOverride("font_color", new Color(0.85f, 1.0f, 0.78f, 0.95f));
            _dpadBadge.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.9f));
            _dpadBadge.AddThemeConstantOverride("outline_size", 3);
            _dpadRoot.AddChild(_dpadBadge);

            _layer.AddChild(_dpadRoot);
        }

        private static Button MakeDirButton(Vector2 pos, Vector2 size, Vector2I dir)
        {
            var b = new Button
            {
                Name = "HeagonDpad_" + dir.X + "_" + dir.Y,
                Text = "",
                Position = pos,
                Size = size,
            };
            StyleButton(b, new Color(0.08f, 0.11f, 0.16f, 0.68f), new Color(0.55f, 0.92f, 0.45f, 0.85f), 16, 14, 0, 0);
            var arrow = new Polygon2D
            {
                Name = "HeagonArrow",
                Position = size * 0.5f,
                Color = new Color(0.92f, 1.0f, 0.88f, 0.96f),
                Antialiased = true,
            };
            LocaleManager.MarkOwnNode(arrow);
            if (dir == Vector2I.Up)
                arrow.Polygon = new[] { new Vector2(0, -10), new Vector2(11, 8), new Vector2(-11, 8) };
            else if (dir == Vector2I.Down)
                arrow.Polygon = new[] { new Vector2(0, 10), new Vector2(11, -8), new Vector2(-11, -8) };
            else if (dir == Vector2I.Left)
                arrow.Polygon = new[] { new Vector2(-10, 0), new Vector2(8, -11), new Vector2(8, 11) };
            else
                arrow.Polygon = new[] { new Vector2(10, 0), new Vector2(-8, -11), new Vector2(-8, 11) };
            b.AddChild(arrow);
            b.ButtonDown += () =>
            {
                _heldDir = dir;
                _repeatTimer = 0.22;
                StepMovablePlant(dir);
            };
            b.ButtonUp += () =>
            {
                if (_heldDir == dir) _heldDir = Vector2I.Zero;
            };
            _dpadRoot.AddChild(b);
            return b;
        }

        public static void RefreshLabels()
        {
            if (_menuLangBtn != null && GodotObject.IsInstanceValid(_menuLangBtn))
            {
                _menuLangBtn.Text = LocaleManager.CurrentLang == "vi"
                    ? "VI"
                    : (LocaleManager.CurrentLang == "en" ? "EN" : "ZH");
                _menuLangBtn.ResetSize();
            }
            if (_pillBtn != null && GodotObject.IsInstanceValid(_pillBtn))
                _pillBtn.Text = _barOpen ? "×" : LocaleManager.T("PAD", "ĐK");
            if (_cancelBtn != null && GodotObject.IsInstanceValid(_cancelBtn))
                _cancelBtn.Text = LocaleManager.T("× CANCEL", "× HỦY");
            if (_sandboxInspectBtn != null && GodotObject.IsInstanceValid(_sandboxInspectBtn))
            {
                _sandboxInspectBtn.Text = _sandboxInspectArmed
                    ? LocaleManager.T("R-CLICK: ON", "CHỌN PHẢI: BẬT")
                    : LocaleManager.T("R-Click Pick", "Chọn Chuột Phải");
            }
            if (_dpadCycle != null && GodotObject.IsInstanceValid(_dpadCycle))
                _dpadCycle.Text = LocaleManager.T("NEXT", "ĐỔI");
            if (_dpadBadge != null && GodotObject.IsInstanceValid(_dpadBadge))
                _dpadBadge.Text = LocaleManager.T("HERO PAD", "ĐIỀU KHIỂN");
            if (_btnDpadMode != null && GodotObject.IsInstanceValid(_btnDpadMode))
            {
                string modeStr = _dpadMode == DpadMode.AlwaysOn ? LocaleManager.T("ON", "BẬT") : LocaleManager.T("OFF", "TẮT");
                _btnDpadMode.Text = $"D-Pad:{modeStr}";
                bool autoSun = SunAutoCollector.Enabled;
                _btnAutoSun.Text = LocaleManager.T(autoSun ? "AutoSun:ON" : "AutoSun:OFF", autoSun ? "Nhặt MT:BẬT" : "Nhặt MT:TẮT");
                bool pHp = GetBoolConfig("ShowPlantHealth");
                bool zHp = GetBoolConfig("ShowZombieHealth");
                bool pFront = GetBoolConfig("PacketUIFront");
                _btnPlantHp.Text = LocaleManager.T(pHp ? "Plant HP:ON" : "Plant HP", pHp ? "Máu Cây:BẬT" : "Máu Cây");
                _btnZombieHp.Text = LocaleManager.T(zHp ? "Zom HP:ON" : "Zom HP", zHp ? "Máu Zom:BẬT" : "Máu Zom");
                _btnPacketFront.Text = LocaleManager.T(pFront ? "Top:ON" : "Cards Top", pFront ? "Trên:BẬT" : "Thẻ Trên");
                _btnPlayers.Text = LocaleManager.T("Players", "Người Chơi");
                _btnLang.Text = LocaleManager.CurrentLang == "vi" ? "VI" : (LocaleManager.CurrentLang == "en" ? "EN" : "ZH");
            }
            _layoutDirty = true;
        }

        public static void OnFrame(Node sceneManager, double delta)
        {
            EnsureInitialized(sceneManager);
            if (_layer == null || !GodotObject.IsInstanceValid(_layer)) return;

            string scene = SceneManager.CurrentScene ?? "";
            bool isLoading = SceneManager.Instance != null && SceneManager.Instance.isLoading;
            bool inMainMenu = scene == "MainMenu" && !isLoading;
            var td = scene == "TowerDefense" && !isLoading ? TowerDefenseManager.Instance : null;
            bool inBattle = td != null && td.IsGameRunning();
            bool inSandbox = scene == "Sandbox" && !isLoading;
            bool inZen = scene == "ZenGarden" && !isLoading;

            SunAutoCollector.OnFrame(sceneManager, delta, inBattle);

            SetVis(_menuLangBtn, inMainMenu);
            bool showPill = !isLoading && scene != "Loading" && !inMainMenu;
            SetVis(_pillBtn, showPill);
            if (!showPill && _barPanel.Visible)
            {
                _barOpen = false;
                _barPanel.Visible = false;
            }

            bool isPicking = false;
            if (inBattle)
            {
                var ppc = td.GetPacketPickControl();
                if (ppc != null && GodotObject.IsInstanceValid(ppc) && ppc.IsPicking())
                    isPicking = true;

                var ctrl = td.currentControl;
                ulong ctrlId = (ctrl != null && GodotObject.IsInstanceValid(ctrl)) ? ctrl.GetInstanceId() : 0UL;
                if (ctrlId != _cachedBattleControlId)
                {
                    _cachedBattleControlId = ctrlId;
                    _hasAnyMovableHero = false;
                    _hasMousePressPlants = false;
                    _cachedAimingActive = false;
                    _heroScanCounter = 12; // scan immediately on battle start
                    _mousePressPresenceCounter = 25;
                    ClearAllHeroHandles();
                }

                // Refresh movable Heroes every 12 frames (catches mid-battle spawns/upgrades cheaply!)
                if (++_heroScanCounter >= 12)
                {
                    _heroScanCounter = 0;
                    RefreshMovableHeroSlots(td);
                }

                UpdateHeroHandlesPerFrame(isPicking);
            }
            else
            {
                if (_cachedBattleControlId != 0UL || _hasAnyMovableHero)
                {
                    _cachedBattleControlId = 0UL;
                    _hasAnyMovableHero = false;
                    _hasMousePressPlants = false;
                    _cachedAimingActive = false;
                    _heldDir = Vector2I.Zero;
                    ClearAllHeroHandles();
                }
            }

            // Quick bar visibility: ONLY show D-Pad toggle on stages that ACTUALLY have movable Heroes!
            if (_barOpen)
            {
                SetVis(_btnDpadMode, inBattle && _hasAnyMovableHero);
                SetVis(_btnAutoSun, inBattle);
                SetVis(_btnPlantHp, inBattle);
                SetVis(_btnZombieHp, inBattle);
                SetVis(_btnPacketFront, inBattle);
                SetVis(_btnPlayers, inBattle && Global.IsMultiplayerMode);
                SetVis(_btnZoomIn, !inMainMenu);
                SetVis(_btnZoomOut, !inMainMenu);
                if (inBattle != _lastBarInBattle || inMainMenu != _lastBarInMainMenu || _hasAnyMovableHero != _lastBarHasMovable)
                {
                    _lastBarInBattle = inBattle;
                    _lastBarInMainMenu = inMainMenu;
                    _lastBarHasMovable = _hasAnyMovableHero;
                    _layoutDirty = true;
                }
            }

            // Optional D-Pad: ONLY shown when explicitly turned ON on a movable Hero stage AND NOT holding a seed card!
            bool showDpad = inBattle && _hasAnyMovableHero && _dpadMode == DpadMode.AlwaysOn && !isPicking;
            SetVis(_dpadRoot, showDpad);
            if (!showDpad) _heldDir = Vector2I.Zero;

            if (showDpad && _heldDir != Vector2I.Zero)
            {
                _repeatTimer -= delta;
                if (_repeatTimer <= 0.0)
                {
                    _repeatTimer = 0.14;
                    StepMovablePlant(_heldDir);
                }
            }

            // Context Cancel button
            bool needCancel = false;
            if (inBattle)
            {
                if (isPicking)
                {
                    needCancel = true;
                }
                else
                {
                    if (++_mousePressPresenceCounter >= 30)
                    {
                        _mousePressPresenceCounter = 0;
                        ScanMousePressAiming(td, out _hasMousePressPlants, out _cachedAimingActive);
                    }
                    else if (_hasMousePressPlants && ++_aimScanCounter >= 6)
                    {
                        _aimScanCounter = 0;
                        ScanMousePressAiming(td, out _hasMousePressPlants, out _cachedAimingActive);
                    }
                    needCancel = _cachedAimingActive;
                }
            }
            else if (inZen)
            {
                var zen = FindCurrentZenGarden();
                if (zen != null && zen.Tool != ZenGardenTool.None) needCancel = true;
            }
            SetVis(_cancelBtn, needCancel);

            SetVis(_sandboxInspectBtn, inSandbox);
            if (!inSandbox) _sandboxInspectArmed = false;

            var vp = _layer.GetViewport();
            if (vp != null)
            {
                Vector2 sz = vp.GetVisibleRect().Size;
                if (_layoutDirty || sz != _lastViewportSize)
                {
                    _lastViewportSize = sz;
                    _layoutDirty = false;
                    LayoutOverlays(sz);
                }
            }
        }

        // =====================================================================
        // Per-Hero Floating Drag Handles (Multi-Hero, Multi-Touch, 100% Grid-Snapped)
        // =====================================================================

        private static void ClearAllHeroHandles()
        {
            for (int i = 0; i < MaxHeroHandles; i++)
            {
                var s = _heroSlots[i];
                if (s == null) continue;
                s.Active = false;
                s.Visible = false;
                s.Dragging = false;
                s.TouchIndex = -1;
                s.Plant = null;
                s.DragComp = null;
                s.PlantId = 0UL;
                if (s.HandlePanel != null)
                {
                    s.HandlePanel.AddThemeStyleboxOverride("panel", s.HandleNormalStyle);
                    SetVis(s.HandlePanel, false);
                }
                SetVis(s.SnapBox, false);
            }
            _suppressEmulMouseUntilFrame = 0UL;
            _cachedSeedBankRect = new Rect2(0, 0, 0, 0);
        }

        private static void RefreshMovableHeroSlots(TowerDefenseManager td)
        {
            _discoveredHeroes.Clear();
            _seenMowerGrids.Clear();
            _seenHeroIds.Clear();

            try
            {
                // 1. Discover every CanMowerMove() cell (1 handle per movable Hero stack!)
                var mapFeature = TowerDefenseManager.GetMapFeature();
                if (mapFeature != null && GodotObject.IsInstanceValid(mapFeature) && mapFeature.config != null)
                {
                    int gx = mapFeature.config.gridNum.X;
                    int gy = mapFeature.config.gridNum.Y;
                    for (int y = 1; y <= gy; y++)
                    {
                        for (int x = 1; x <= gx; x++)
                        {
                            var gp = new Vector2I(x, y);
                            var cell = TowerDefenseManager.GetMapCell(gp);
                            if (cell == null || !GodotObject.IsInstanceValid(cell) || !cell.CanMowerMove()) continue;
                            if (!_seenMowerGrids.Add(gp)) continue;

                            TowerDefensePlant primary = PickPrimaryPlantInCell(cell);
                            if (primary == null) continue;
                            ulong pid = primary.GetInstanceId();
                            if (!_seenHeroIds.Add(pid)) continue;
                            _discoveredHeroes.Add((true, primary, null, gp));
                            if (_discoveredHeroes.Count >= MaxHeroHandles) break;
                        }
                        if (_discoveredHeroes.Count >= MaxHeroHandles) break;
                    }
                }

                // 2. Discover DragMoveComponent plants (Super Wall-nut Man, Robot)
                if (_discoveredHeroes.Count < MaxHeroHandles)
                {
                    var chars = td.GetCharacter();
                    if (chars != null)
                    {
                        int cnt = chars.Count;
                        for (int i = 0; i < cnt; i++)
                        {
                            var ch = chars[i].AsGodotObject() as TowerDefenseCharacter;
                            if (ch == null || !GodotObject.IsInstanceValid(ch) || ch.die || ch.isDestroy) continue;
                            var dmc = GetDragMoveComponent(ch);
                            if (dmc == null) continue;
                            ulong pid = ch.GetInstanceId();
                            if (!_seenHeroIds.Add(pid)) continue;
                            _discoveredHeroes.Add((false, ch, dmc, ch.gridPos));
                            if (_discoveredHeroes.Count >= MaxHeroHandles) break;
                        }
                    }
                }
            }
            catch { }

            _hasAnyMovableHero = _discoveredHeroes.Count > 0;

            // Preserve active drag bindings by PlantId so dragging never gets interrupted by a scan!
            var assigned = new bool[_discoveredHeroes.Count];
            for (int sIdx = 0; sIdx < MaxHeroHandles; sIdx++)
            {
                var slot = _heroSlots[sIdx];
                if (slot == null || !slot.Active) continue;

                int found = -1;
                for (int d = 0; d < _discoveredHeroes.Count; d++)
                {
                    if (!assigned[d] && _discoveredHeroes[d].plant.GetInstanceId() == slot.PlantId)
                    {
                        found = d;
                        break;
                    }
                }

                if (found >= 0)
                {
                    assigned[found] = true;
                    var h = _discoveredHeroes[found];
                    slot.IsMowerMove = h.isMower;
                    slot.Plant = h.plant;
                    slot.DragComp = h.drag;
                    slot.GridPos = h.plant.gridPos;
                }
                else
                {
                    slot.Active = false;
                    slot.Visible = false;
                    slot.Dragging = false;
                    slot.TouchIndex = -1;
                    slot.Plant = null;
                    slot.DragComp = null;
                    slot.PlantId = 0UL;
                    slot.HandlePanel.AddThemeStyleboxOverride("panel", slot.HandleNormalStyle);
                    SetVis(slot.HandlePanel, false);
                    SetVis(slot.SnapBox, false);
                }
            }

            // Assign newly discovered Heroes into free slots
            for (int d = 0; d < _discoveredHeroes.Count; d++)
            {
                if (assigned[d]) continue;
                for (int sIdx = 0; sIdx < MaxHeroHandles; sIdx++)
                {
                    var slot = _heroSlots[sIdx];
                    if (slot != null && !slot.Active)
                    {
                        var h = _discoveredHeroes[d];
                        slot.Active = true;
                        slot.Visible = false;
                        slot.IsMowerMove = h.isMower;
                        slot.Plant = h.plant;
                        slot.PlantId = h.plant.GetInstanceId();
                        slot.DragComp = h.drag;
                        slot.GridPos = h.plant.gridPos;
                        slot.Dragging = false;
                        slot.TouchIndex = -1;
                        break;
                    }
                }
            }
        }

        private static TowerDefensePlant PickPrimaryPlantInCell(TowerDefenseCellInstance cell)
        {
            TowerDefensePlant fallback = null;
            for (int i = 0; i < cell.characterList.Count; i++)
            {
                if (cell.characterList[i] is TowerDefensePlant p && GodotObject.IsInstanceValid(p) && !p.die && !p.isDestroy)
                {
                    if (fallback == null) fallback = p;
                    // Prefer main shooter/unit over pumpkin surround or lilypad pot
                    if (cell.characterSurround != p) return p;
                }
            }
            return fallback;
        }

        private static Rect2 ComputeSeedBankViewportRect(Vector2 vpSize)
        {
            try
            {
                if (TowerDefenseManager.Instance?.currentControl is TowerDefenseControlNew ctrl
                    && GodotObject.IsInstanceValid(ctrl)
                    && ctrl.bankUILayer != null
                    && GodotObject.IsInstanceValid(ctrl.bankUILayer))
                {
                    int n = ctrl.bankUILayer.GetChildCount();
                    for (int i = 0; i < n; i++)
                    {
                        var sb = FindSeedBankControl(ctrl.bankUILayer.GetChild(i));
                        if (sb != null && sb.IsVisibleInTree() && sb.Size.X > 40f && sb.Size.Y > 30f)
                        {
                            Transform2D xform = sb.GetGlobalTransformWithCanvas();
                            Vector2 tl = xform * Vector2.Zero;
                            Vector2 br = xform * sb.Size;
                            return new Rect2(tl, new Vector2(Math.Max(1f, br.X - tl.X), Math.Max(1f, br.Y - tl.Y)));
                        }
                    }
                }
            }
            catch { }
            // Safe default top-left Seed Bank region
            return new Rect2(0f, 0f, vpSize.X * 0.44f, vpSize.Y * 0.165f);
        }

        private static Control FindSeedBankControl(Node node)
        {
            if (node == null || !GodotObject.IsInstanceValid(node)) return null;
            if (node is TowerDefenseInGameSeedBank sb) return sb;
            int n = node.GetChildCount();
            for (int i = 0; i < n; i++)
            {
                var found = FindSeedBankControl(node.GetChild(i));
                if (found != null) return found;
            }
            return null;
        }

        private static bool IsPointOverHudOrSeedBank(Vector2 vpPos, Vector2 vpSize)
        {
            // Seed Bank top-left ALWAYS has absolute priority over Hero handles
            if (_cachedSeedBankRect.Size.X > 10f && _cachedSeedBankRect.Grow(8f).HasPoint(vpPos))
                return true;
            // Top-right Pause Menu + 2x SpeedUp toggle area
            if (vpPos.X >= vpSize.X - 180f && vpPos.Y <= 140f)
                return true;
            // Our own Touch Assist pill / bar / cancel button
            if (_pillBtn != null && _pillBtn.Visible && new Rect2(_pillBtn.Position, _pillBtn.Size).Grow(6f).HasPoint(vpPos))
                return true;
            if (_barPanel != null && _barPanel.Visible && new Rect2(_barPanel.Position, _barPanel.Size).Grow(4f).HasPoint(vpPos))
                return true;
            if (_cancelBtn != null && _cancelBtn.Visible && new Rect2(_cancelBtn.Position, _cancelBtn.Size).Grow(4f).HasPoint(vpPos))
                return true;
            return false;
        }

        private static void UpdateHeroHandlesPerFrame(bool isPicking)
        {
            var mapFeature = TowerDefenseManager.GetMapFeature();
            var mapControl = mapFeature?.mapControl;
            var vp = _layer?.GetViewport();
            if (mapFeature == null || mapControl == null || !GodotObject.IsInstanceValid(mapControl) || vp == null)
            {
                ClearAllHeroHandles();
                return;
            }

            Vector2 vpSize = vp.GetVisibleRect().Size;
            _cachedSeedBankRect = ComputeSeedBankViewportRect(vpSize);
            Transform2D canvasXform = mapControl.GetCanvasTransform();
            Vector2 gridSize = TowerDefenseManager.Instance.GetMapGridSize();
            bool paused = false;
            try
            {
                var tree = _layer.GetTree();
                if (tree != null && tree.Paused) paused = true;
                if (TowerDefenseManager.Instance?.currentControl is TowerDefenseControlNew c && c.waitPause) paused = true;
            }
            catch { }

            for (int i = 0; i < MaxHeroHandles; i++)
            {
                var slot = _heroSlots[i];
                if (slot == null || !slot.Active) continue;

                // Validate Hero is still alive
                if (slot.Plant == null || !GodotObject.IsInstanceValid(slot.Plant) || slot.Plant.die || slot.Plant.isDestroy)
                {
                    slot.Active = false;
                    slot.Visible = false;
                    slot.Dragging = false;
                    slot.TouchIndex = -1;
                    slot.HandlePanel.AddThemeStyleboxOverride("panel", slot.HandleNormalStyle);
                    SetVis(slot.HandlePanel, false);
                    SetVis(slot.SnapBox, false);
                    continue;
                }

                // Auto-hide ALL Hero handles whenever holding a Seed Card, Upgrade Card, Shovel, Glove, or Paused!
                if (isPicking || paused)
                {
                    if (slot.Dragging)
                        CancelHeroDrag(slot);
                    slot.Visible = false;
                    SetVis(slot.HandlePanel, false);
                    SetVis(slot.SnapBox, false);
                    continue;
                }

                // Always sync handle strictly to the Hero's authoritative committed grid cell (NEVER floating!)
                Vector2I curGrid = slot.Plant.gridPos;
                slot.GridPos = curGrid;

                Vector2 handlePos = ComputeHeroHandleViewportPos(canvasXform, gridSize, curGrid, slot.HandlePanel.Size, vpSize);
                slot.HandlePanel.Position = handlePos;
                slot.CenterVp = handlePos + slot.HandlePanel.Size * 0.5f;
                slot.Visible = true;
                SetVis(slot.HandlePanel, true);

                if (slot.Dragging)
                {
                    PositionSnapBox(slot, canvasXform, gridSize, slot.HoverGrid);
                }
                else
                {
                    SetVis(slot.SnapBox, false);
                }
            }
        }

        private static Vector2 ComputeHeroHandleViewportPos(
            Transform2D canvasXform,
            Vector2 gridSize,
            Vector2I gridPos,
            Vector2 btnSize,
            Vector2 vpSize)
        {
            Vector2 cellPlantWorld = TowerDefenseManager.GetMapCellPlantPos(gridPos);
            var cell = TowerDefenseManager.GetMapCell(gridPos);
            double gh = (cell != null && GodotObject.IsInstanceValid(cell)) ? cell.GetGroundHeight(0.0) : 0.0;
            float headLift = (float)(gh + Math.Clamp(gridSize.Y * 0.74f, 48f, 76f));
            Vector2 targetCenterVp = canvasXform * (cellPlantWorld - new Vector2(0f, headLift));

            // Smart Row-1 Seed Bank avoidance: NEVER let a Hero handle overlap the top Seed Bank or clip off top edge!
            Rect2 candidateRect = new Rect2(targetCenterVp - btnSize * 0.5f, btnSize);
            bool overlapsSeedBank = _cachedSeedBankRect.Size.X > 10f && _cachedSeedBankRect.Grow(8f).Intersects(candidateRect);
            if (overlapsSeedBank || candidateRect.Position.Y < 8f)
            {
                float footDrop = (float)Math.Clamp(gridSize.Y * 0.22f, 16f, 28f);
                targetCenterVp = canvasXform * (cellPlantWorld + new Vector2(0f, footDrop));
            }

            return new Vector2(
                Mathf.Clamp(targetCenterVp.X - btnSize.X * 0.5f, 4f, Math.Max(4f, vpSize.X - btnSize.X - 4f)),
                Mathf.Clamp(targetCenterVp.Y - btnSize.Y * 0.5f, 4f, Math.Max(4f, vpSize.Y - btnSize.Y - 4f))
            );
        }

        private static void PositionSnapBox(HeroHandleSlot slot, Transform2D canvasXform, Vector2 gridSize, Vector2I targetGrid)
        {
            try
            {
                Vector2 centerWorld = TowerDefenseManager.Instance.GetMapCellPosCenter(targetGrid);
                Vector2 half = gridSize * 0.48f;
                Vector2 tl = canvasXform * (centerWorld - half);
                Vector2 br = canvasXform * (centerWorld + half);
                slot.SnapBox.Position = tl;
                slot.SnapBox.Size = new Vector2(Math.Max(16f, br.X - tl.X), Math.Max(16f, br.Y - tl.Y));
                bool isValidOrCurrent = targetGrid == slot.GridPos || CanHeroMoveToGrid(slot, targetGrid);
                slot.SnapBox.AddThemeStyleboxOverride("panel", isValidOrCurrent ? slot.SnapValidStyle : slot.SnapBlockedStyle);
                SetVis(slot.SnapBox, true);
            }
            catch
            {
                SetVis(slot.SnapBox, false);
            }
        }

        private static void CancelAllActiveHeroDrags()
        {
            for (int i = 0; i < MaxHeroHandles; i++)
            {
                var s = _heroSlots[i];
                if (s != null && s.Dragging)
                    CancelHeroDrag(s);
            }
        }

        private static void CancelHeroDrag(HeroHandleSlot slot)
        {
            slot.Dragging = false;
            slot.TouchIndex = -1;
            if (slot.HandlePanel != null)
                slot.HandlePanel.AddThemeStyleboxOverride("panel", slot.HandleNormalStyle);
            SetVis(slot.SnapBox, false);
            ClearNativeMowerDragState();
        }

        private static void ClearNativeMowerDragState()
        {
            try
            {
                var mgr = FindMowerManager();
                if (mgr != null && GodotObject.IsInstanceValid(mgr) && FiMowerIsDragging != null)
                    FiMowerIsDragging.SetValue(mgr, false);
            }
            catch { }
        }

        private static bool HasDraggingTouchZero()
        {
            for (int i = 0; i < MaxHeroHandles; i++)
            {
                var s = _heroSlots[i];
                if (s != null && s.Dragging && s.TouchIndex == 0) return true;
            }
            return false;
        }

        /// <summary>
        /// Global battle input router hooked at start of TowerDefenseControlNew._Input(InputEvent).
        /// Uses pure viewport coordinates (zero double-offset!) and NEVER touches GUI mouse_focus,
        /// so Seed Bank buttons, Upgrade cards, Pumpkins, Shovel, and Glove work 100% cleanly before & after drags!
        /// Returns true ONLY when an event was actively consumed by a Hero drag handle.
        /// </summary>
        public static bool OnBattleInput(TowerDefenseControlNew ctrl, InputEvent ev)
        {
            if (ev == null || !_hasAnyMovableHero) return false;
            if (ctrl == null || !GodotObject.IsInstanceValid(ctrl) || !ctrl.isGameRunning || ctrl.waitPause)
            {
                CancelAllActiveHeroDrags();
                return false;
            }
            var tree = ctrl.GetTree();
            if (tree != null && tree.Paused)
            {
                CancelAllActiveHeroDrags();
                return false;
            }

            var td = TowerDefenseManager.Instance;
            var ppc = td?.GetPacketPickControl();
            if (ppc != null && GodotObject.IsInstanceValid(ppc) && ppc.IsPicking())
            {
                CancelAllActiveHeroDrags();
                return false;
            }

            // On Android (emulate_mouse_from_touch = true), touch finger 0 emits a paired InputEventMouse with Device == -1.
            // Swallow ONLY while finger 0 is actively dragging a Hero handle (or on its release frame) — NEVER swallow Seed Bank taps!
            if (ev is InputEventMouse && (long)ev.Device == -1L)
            {
                if (HasDraggingTouchZero() || Engine.GetProcessFrames() <= _suppressEmulMouseUntilFrame)
                {
                    ctrl.GetViewport()?.SetInputAsHandled();
                    return true;
                }
                return false;
            }

            var mapFeature = TowerDefenseManager.GetMapFeature();
            var mapControl = mapFeature?.mapControl;
            var vp = ctrl.GetViewport();
            if (mapFeature == null || mapControl == null || !GodotObject.IsInstanceValid(mapControl) || mapFeature.config == null || vp == null)
            {
                CancelAllActiveHeroDrags();
                return false;
            }

            // 1. Mobile multi-touch ScreenTouch (press / release / cancel) — ev.Position is EXACT viewport coords!
            if (ev is InputEventScreenTouch st)
            {
                if (st.Pressed)
                {
                    Vector2 vpSize = vp.GetVisibleRect().Size;
                    if (IsPointOverHudOrSeedBank(st.Position, vpSize)) return false;

                    int hit = FindClosestFreeHeroHandle(st.Position);
                    if (hit < 0) return false;

                    BeginHeroDrag(_heroSlots[hit], st.Index, st.Position, mapControl);
                    vp.SetInputAsHandled();
                    return true;
                }
                else
                {
                    int owned = FindDraggingSlotByTouch(st.Index);
                    if (owned < 0) return false;

                    var slot = _heroSlots[owned];
                    if (!st.Canceled && slot.Plant != null && GodotObject.IsInstanceValid(slot.Plant))
                    {
                        Vector2I clamped = ViewportToClampedGrid(mapFeature, mapControl, st.Position + slot.GrabOffsetVp);
                        if (clamped != slot.Plant.gridPos)
                            TrySnapHeroToGridOrStep(slot, clamped);
                    }
                    FinishHeroDrag(slot, mapControl);
                    if (st.Index == 0)
                        _suppressEmulMouseUntilFrame = Engine.GetProcessFrames() + 1UL;
                    vp.SetInputAsHandled();
                    return true;
                }
            }

            // 2. Mobile multi-touch ScreenDrag — ev.Position is EXACT viewport coords!
            if (ev is InputEventScreenDrag sd)
            {
                int owned = FindDraggingSlotByTouch(sd.Index);
                if (owned < 0) return false;

                UpdateHeroDrag(_heroSlots[owned], sd.Position, mapFeature, mapControl);
                vp.SetInputAsHandled();
                return true;
            }

            // 3. Real desktop mouse fallback (Device != -1) using sentinel TouchIndex = -2
            if (ev is InputEventMouseButton mb && mb.ButtonIndex == MouseButton.Left)
            {
                if (mb.Pressed)
                {
                    Vector2 vpSize = vp.GetVisibleRect().Size;
                    if (IsPointOverHudOrSeedBank(mb.Position, vpSize)) return false;

                    int hit = FindClosestFreeHeroHandle(mb.Position);
                    if (hit < 0) return false;

                    BeginHeroDrag(_heroSlots[hit], -2, mb.Position, mapControl);
                    vp.SetInputAsHandled();
                    return true;
                }
                else
                {
                    int owned = FindDraggingSlotByTouch(-2);
                    if (owned < 0) return false;

                    var slot = _heroSlots[owned];
                    if (slot.Plant != null && GodotObject.IsInstanceValid(slot.Plant))
                    {
                        Vector2I clamped = ViewportToClampedGrid(mapFeature, mapControl, mb.Position + slot.GrabOffsetVp);
                        if (clamped != slot.Plant.gridPos)
                            TrySnapHeroToGridOrStep(slot, clamped);
                    }
                    FinishHeroDrag(slot, mapControl);
                    vp.SetInputAsHandled();
                    return true;
                }
            }

            if (ev is InputEventMouseMotion mm)
            {
                int owned = FindDraggingSlotByTouch(-2);
                if (owned < 0) return false;

                UpdateHeroDrag(_heroSlots[owned], mm.Position, mapFeature, mapControl);
                vp.SetInputAsHandled();
                return true;
            }

            return false;
        }

        private static int FindClosestFreeHeroHandle(Vector2 vpPos)
        {
            int bestIdx = -1;
            float bestDistSq = HeroHandleHitRadiusSq;
            for (int i = 0; i < MaxHeroHandles; i++)
            {
                var s = _heroSlots[i];
                if (s == null || !s.Active || !s.Visible || s.Dragging) continue;
                if (s.Plant == null || !GodotObject.IsInstanceValid(s.Plant)) continue;
                float dSq = vpPos.DistanceSquaredTo(s.CenterVp);
                if (dSq <= bestDistSq)
                {
                    bestDistSq = dSq;
                    bestIdx = i;
                }
            }
            return bestIdx;
        }

        private static int FindDraggingSlotByTouch(int touchIndex)
        {
            for (int i = 0; i < MaxHeroHandles; i++)
            {
                var s = _heroSlots[i];
                if (s != null && s.Dragging && s.TouchIndex == touchIndex) return i;
            }
            return -1;
        }

        private static void BeginHeroDrag(HeroHandleSlot slot, int touchIndex, Vector2 touchVp, TowerDefenseMapControl mapControl)
        {
            slot.Dragging = true;
            slot.TouchIndex = touchIndex;
            slot.HoverGrid = slot.Plant.gridPos;

            // Compute grab offset from handle press point -> Hero's current grid cell center so Hero NEVER jumps on touch-down!
            Transform2D canvasXform = mapControl.GetCanvasTransform();
            Vector2 heroCellCenterVp = canvasXform * TowerDefenseManager.Instance.GetMapCellPosCenter(slot.Plant.gridPos);
            slot.GrabOffsetVp = heroCellCenterVp - touchVp;

            slot.HandlePanel.AddThemeStyleboxOverride("panel", slot.HandleDragStyle);
            PositionSnapBox(slot, canvasXform, TowerDefenseManager.Instance.GetMapGridSize(), slot.HoverGrid);

            if (slot.IsMowerMove)
            {
                var c = TowerDefenseManager.GetMapCell(slot.Plant.gridPos);
                if (c != null) EnsureMowerPreviewOnCell(c);
            }
            else
            {
                DragMoveComponent.CurrentMoveCharacter = slot.Plant;
            }
        }

        private static void UpdateHeroDrag(
            HeroHandleSlot slot,
            Vector2 fingerVp,
            TowerDefenseBattleFeatureMap mapFeature,
            TowerDefenseMapControl mapControl)
        {
            if (slot.Plant == null || !GodotObject.IsInstanceValid(slot.Plant))
            {
                CancelHeroDrag(slot);
                return;
            }

            Vector2I clamped = ViewportToClampedGrid(mapFeature, mapControl, fingerVp + slot.GrabOffsetVp);
            slot.HoverGrid = clamped;
            if (clamped != slot.Plant.gridPos)
                TrySnapHeroToGridOrStep(slot, clamped);
            PositionSnapBox(slot, mapControl.GetCanvasTransform(), TowerDefenseManager.Instance.GetMapGridSize(), clamped);
        }

        private static void FinishHeroDrag(HeroHandleSlot slot, TowerDefenseMapControl mapControl)
        {
            slot.Dragging = false;
            slot.TouchIndex = -1;
            slot.HandlePanel.AddThemeStyleboxOverride("panel", slot.HandleNormalStyle);
            SetVis(slot.SnapBox, false);
            ClearNativeMowerDragState();

            // Guarantee handle snaps strictly back to Hero's authoritative committed grid cell (ZERO floating!)
            if (slot.Plant != null && GodotObject.IsInstanceValid(slot.Plant))
            {
                slot.GridPos = slot.Plant.gridPos;
                var vp = _layer?.GetViewport();
                if (vp != null)
                {
                    Vector2 vpSize = vp.GetVisibleRect().Size;
                    Vector2 pos = ComputeHeroHandleViewportPos(
                        mapControl.GetCanvasTransform(),
                        TowerDefenseManager.Instance.GetMapGridSize(),
                        slot.GridPos,
                        slot.HandlePanel.Size,
                        vpSize);
                    slot.HandlePanel.Position = pos;
                    slot.CenterVp = pos + slot.HandlePanel.Size * 0.5f;
                }
            }
        }

        private static Vector2I ViewportToClampedGrid(
            TowerDefenseBattleFeatureMap mapFeature,
            TowerDefenseMapControl mapControl,
            Vector2 vpPos)
        {
            Vector2 worldPos = mapControl.GetCanvasTransform().AffineInverse() * vpPos;
            Vector2I raw = TowerDefenseManager.Instance.GetMapGridPosFromMouse(worldPos);
            return new Vector2I(
                Math.Clamp(raw.X, 1, mapFeature.config.gridNum.X),
                Math.Clamp(raw.Y, 1, mapFeature.config.gridNum.Y)
            );
        }

        private static bool CanHeroMoveToGrid(HeroHandleSlot slot, Vector2I targetGrid)
        {
            try
            {
                if (slot.Plant == null || !GodotObject.IsInstanceValid(slot.Plant)) return false;
                if (!TowerDefenseManager.Instance.CheckMapGridPosIn(targetGrid)) return false;
                var dstCell = TowerDefenseManager.GetMapCell(targetGrid);
                if (dstCell == null || !GodotObject.IsInstanceValid(dstCell)) return false;

                if (slot.IsMowerMove)
                {
                    var curCell = TowerDefenseManager.GetMapCell(slot.Plant.gridPos);
                    return curCell != null && GodotObject.IsInstanceValid(curCell)
                        && curCell.CanMowerMove() && curCell.CanMoveToCell(dstCell);
                }
                return dstCell.CanMoveCharacterHere(slot.Plant);
            }
            catch { return false; }
        }

        private static bool TrySnapHeroToGrid(HeroHandleSlot slot, Vector2I targetGrid)
        {
            try
            {
                if (slot.Plant == null || !GodotObject.IsInstanceValid(slot.Plant)) return false;
                if (targetGrid == slot.Plant.gridPos) return true;
                if (!TowerDefenseManager.Instance.CheckMapGridPosIn(targetGrid)) return false;

                var dstCell = TowerDefenseManager.GetMapCell(targetGrid);
                if (dstCell == null || !GodotObject.IsInstanceValid(dstCell)) return false;

                if (slot.IsMowerMove)
                {
                    var mgr = FindMowerManager();
                    var curCell = TowerDefenseManager.GetMapCell(slot.Plant.gridPos);
                    if (mgr == null || curCell == null || !GodotObject.IsInstanceValid(curCell)) return false;
                    if (!curCell.CanMowerMove() || !curCell.CanMoveToCell(dstCell)) return false;
                    bool moved = (bool)MiMowerTryMove.Invoke(mgr, new object[] { curCell, dstCell });
                    if (moved)
                    {
                        EnsureMowerPreviewOnCell(dstCell);
                        slot.GridPos = slot.Plant.gridPos;
                        return true;
                    }
                    return false;
                }
                else
                {
                    var dmc = slot.DragComp ?? GetDragMoveComponent(slot.Plant);
                    if (dmc != null && MiDragTryMoveTo != null)
                    {
                        DragMoveComponent.CurrentMoveCharacter = slot.Plant;
                        bool moved = (bool)MiDragTryMoveTo.Invoke(dmc, new object[] { targetGrid });
                        if (moved) slot.GridPos = slot.Plant.gridPos;
                        return moved;
                    }
                    var curCell = TowerDefenseManager.GetMapCell(slot.Plant.gridPos);
                    if (curCell != null && dstCell.CanMoveCharacterHere(slot.Plant) && curCell.MoveCharacterToCell(slot.Plant, dstCell))
                    {
                        slot.GridPos = slot.Plant.gridPos;
                        return true;
                    }
                    return false;
                }
            }
            catch { return false; }
        }

        private static bool TrySnapHeroToGridOrStep(HeroHandleSlot slot, Vector2I targetGrid)
        {
            // 1. Direct jump into exact target grid cell
            if (TrySnapHeroToGrid(slot, targetGrid)) return true;

            // 2. If target cell is blocked (e.g. obstacle/other Hero), step 1 grid cell along the dominant axis so dragging feels smooth!
            Vector2I cur = slot.Plant.gridPos;
            int dx = targetGrid.X - cur.X;
            int dy = targetGrid.Y - cur.Y;
            if (dx == 0 && dy == 0) return false;

            Vector2I stepX = dx != 0 ? new Vector2I(cur.X + Math.Sign(dx), cur.Y) : cur;
            Vector2I stepY = dy != 0 ? new Vector2I(cur.X, cur.Y + Math.Sign(dy)) : cur;

            if (Math.Abs(dx) >= Math.Abs(dy))
            {
                if (stepX != cur && TrySnapHeroToGrid(slot, stepX)) return true;
                if (stepY != cur && TrySnapHeroToGrid(slot, stepY)) return true;
            }
            else
            {
                if (stepY != cur && TrySnapHeroToGrid(slot, stepY)) return true;
                if (stepX != cur && TrySnapHeroToGrid(slot, stepX)) return true;
            }
            return false;
        }

        // =====================================================================
        // Overlay Layout & Helpers
        // =====================================================================

        private static void LayoutOverlays()
        {
            var vp = _layer?.GetViewport();
            if (vp == null) return;
            Vector2 sz = vp.GetVisibleRect().Size;
            _lastViewportSize = sz;
            _layoutDirty = false;
            LayoutOverlays(sz);
        }

        private static void LayoutOverlays(Vector2 sz)
        {
            if (_layer == null || !GodotObject.IsInstanceValid(_layer) || sz.X <= 10 || sz.Y <= 10) return;

            // Tiny VI/EN pill tucked neatly in top-right corner
            _menuLangBtn.ResetSize();
            Vector2 langSz = _menuLangBtn.GetCombinedMinimumSize();
            _menuLangBtn.Size = langSz;
            _menuLangBtn.Position = new Vector2(sz.X - langSz.X - 12f, 12f);

            if (_pillPos.X < 0)
            {
                _pillPos = new Vector2(sz.X - 60f, sz.Y * 0.42f);
            }
            _pillPos = new Vector2(
                Mathf.Clamp(_pillPos.X, 8, Math.Max(8, sz.X - _pillBtn.Size.X - 8)),
                Mathf.Clamp(_pillPos.Y, 8, Math.Max(8, sz.Y - _pillBtn.Size.Y - 8))
            );
            _pillBtn.Position = _pillPos;

            if (_barPanel.Visible)
            {
                _barPanel.Size = Vector2.Zero;
                _barPanel.ResetSize();
                Vector2 bsz = _barPanel.GetCombinedMinimumSize();
                _barPanel.Size = bsz;
                float bx = Mathf.Clamp(_pillPos.X - bsz.X - 8, 8, Math.Max(8, sz.X - bsz.X - 8));
                float by = Mathf.Clamp(_pillPos.Y, 8, Math.Max(8, sz.Y - bsz.Y - 8));
                _barPanel.Position = new Vector2(bx, by);
            }

            // Optional D-Pad (when manually toggled ON) sits far-left outside the grass!
            _dpadRoot.Position = new Vector2(12f, sz.Y - _dpadRoot.Size.Y - 18f);
            _cancelBtn.Position = new Vector2(sz.X - _cancelBtn.Size.X - 14f, sz.Y - 210f);
            _sandboxInspectBtn.Position = new Vector2(sz.X - _sandboxInspectBtn.Size.X - 14f, sz.Y - 62f);
        }

        private static void ScanMousePressAiming(TowerDefenseManager td, out bool anyPresent, out bool anyAiming)
        {
            anyPresent = false;
            anyAiming = false;
            try
            {
                var chars = td.GetCharacter();
                if (chars == null) return;
                int cnt = chars.Count;
                for (int i = 0; i < cnt; i++)
                {
                    var ch = chars[i].AsGodotObject() as TowerDefenseCharacter;
                    if (ch == null || !GodotObject.IsInstanceValid(ch) || ch.die || ch.componentManager == null) continue;
                    var mpc = ch.componentManager.GetRuntime<MousePressComponent>();
                    if (mpc != null && mpc.ToggleMode)
                    {
                        anyPresent = true;
                        if (mpc.IsPressed)
                        {
                            anyAiming = true;
                            return;
                        }
                    }
                }
            }
            catch { }
        }

        private static DragMoveComponent GetDragMoveComponent(TowerDefenseCharacter ch)
        {
            try
            {
                var dmc = ch?.componentManager?.GetRuntime<DragMoveComponent>();
                if (dmc != null && dmc.Alive) return dmc;
            }
            catch { }
            return null;
        }

        private static List<TowerDefenseCellInstance> CollectMowerCells()
        {
            var list = new List<TowerDefenseCellInstance>();
            var mapFeature = TowerDefenseManager.GetMapFeature();
            if (mapFeature == null || !GodotObject.IsInstanceValid(mapFeature) || mapFeature.config == null) return list;
            for (int y = 1; y <= mapFeature.config.gridNum.Y; y++)
            {
                for (int x = 1; x <= mapFeature.config.gridNum.X; x++)
                {
                    var cell = TowerDefenseManager.GetMapCell(new Vector2I(x, y));
                    if (cell != null && GodotObject.IsInstanceValid(cell) && cell.CanMowerMove())
                        list.Add(cell);
                }
            }
            return list;
        }

        private static List<(TowerDefenseCharacter ch, DragMoveComponent comp)> CollectDragMovePlants()
        {
            var list = new List<(TowerDefenseCharacter, DragMoveComponent)>();
            var td = TowerDefenseManager.Instance;
            if (td == null) return list;
            var chars = td.GetCharacter();
            if (chars == null) return list;
            int cnt = chars.Count;
            for (int i = 0; i < cnt; i++)
            {
                var ch = chars[i].AsGodotObject() as TowerDefenseCharacter;
                if (ch == null || !GodotObject.IsInstanceValid(ch) || ch.die) continue;
                var dmc = GetDragMoveComponent(ch);
                if (dmc != null) list.Add((ch, dmc));
            }
            return list;
        }

        private static void CycleMovableTarget()
        {
            _selectedMovableIdx++;
            var cells = CollectMowerCells();
            if (cells.Count > 0)
            {
                EnsureMowerPreviewOnCell(cells[_selectedMovableIdx % cells.Count]);
                return;
            }
            var drags = CollectDragMovePlants();
            if (drags.Count > 0)
            {
                DragMoveComponent.CurrentMoveCharacter = drags[_selectedMovableIdx % drags.Count].ch;
            }
        }

        private static TowerDefenseMowerManager FindMowerManager()
        {
            var ctrl = TowerDefenseManager.Instance?.currentControl as TowerDefenseControlNew;
            if (ctrl == null || !GodotObject.IsInstanceValid(ctrl)) return null;
            var feat = ctrl.GetFeature("Mower") as TowerDefenseBattleFeatureMower;
            return feat?.mowerManager;
        }

        private static void EnsureMowerPreviewOnCell(TowerDefenseCellInstance cell)
        {
            try
            {
                var mgr = FindMowerManager();
                if (mgr == null || cell == null) return;
                var sprite = FiMowerPreviewSprite?.GetValue(mgr) as AdobeAnimateSprite;
                if (sprite == null || !GodotObject.IsInstanceValid(sprite))
                {
                    string sname = mgr.config?.previewSpriteName ?? "MowerDefault";
                    sprite = TowerDefenseManager.GetCharacterSprite(sname);
                    if (sprite != null && GodotObject.IsInstanceValid(sprite))
                    {
                        Vector2 pos = (Vector2)MiMowerGetPos.Invoke(mgr, new object[] { cell.gridPos });
                        sprite.GlobalPosition = pos;
                        sprite.Scale = Vector2.One * (float)(mgr.config?.previewScale ?? 1.0);
                        var charNode = TowerDefenseManager.GetCharacterNode();
                        if (charNode != null && GodotObject.IsInstanceValid(charNode))
                        {
                            charNode.AddChild(sprite, forceReadableName: false, Node.InternalMode.Disabled);
                            FiMowerPreviewSprite.SetValue(mgr, sprite);
                        }
                    }
                }
                MiMowerMovePreview?.Invoke(mgr, new object[] { cell.gridPos });
            }
            catch { }
        }

        private static void StepMovablePlant(Vector2I dir)
        {
            try
            {
                var mgr = FindMowerManager();
                var mapFeature = TowerDefenseManager.GetMapFeature();
                if (mgr != null && mapFeature != null)
                {
                    var cells = CollectMowerCells();
                    if (cells.Count > 0)
                    {
                        Vector2I curGrid = (Vector2I)(FiMowerPreviewGrid?.GetValue(mgr) ?? Vector2I.Zero);
                        var curCell = TowerDefenseManager.Instance.CheckMapGridPosIn(curGrid)
                            ? TowerDefenseManager.GetMapCell(curGrid)
                            : null;
                        if (curCell == null || !GodotObject.IsInstanceValid(curCell) || !curCell.CanMowerMove())
                        {
                            curCell = cells[_selectedMovableIdx % cells.Count];
                            EnsureMowerPreviewOnCell(curCell);
                            curGrid = curCell.gridPos;
                        }
                        for (Vector2I nxt = curGrid + dir; TowerDefenseManager.Instance.CheckMapGridPosIn(nxt); nxt += dir)
                        {
                            var dst = TowerDefenseManager.GetMapCell(nxt);
                            if (dst != null && GodotObject.IsInstanceValid(dst) && curCell.CanMoveToCell(dst))
                            {
                                bool moved = (bool)MiMowerTryMove.Invoke(mgr, new object[] { curCell, dst });
                                if (moved) EnsureMowerPreviewOnCell(dst);
                                return;
                            }
                        }
                    }
                }

                var drags = CollectDragMovePlants();
                if (drags.Count > 0)
                {
                    DragMoveComponent active = null;
                    if (DragMoveComponent.CurrentMoveCharacter != null && GodotObject.IsInstanceValid(DragMoveComponent.CurrentMoveCharacter))
                        active = GetDragMoveComponent(DragMoveComponent.CurrentMoveCharacter);
                    if (active == null)
                    {
                        var pick = drags[_selectedMovableIdx % drags.Count];
                        DragMoveComponent.CurrentMoveCharacter = pick.ch;
                        active = pick.comp;
                    }
                    MiDragTryMoveDir?.Invoke(active, new object[] { dir });
                    return;
                }

                string act = dir == Vector2I.Up ? "P1Up"
                           : dir == Vector2I.Down ? "P1Down"
                           : dir == Vector2I.Left ? "P1Left" : "P1Right";
                TriggerActionPulse(act);
            }
            catch (Exception ex)
            {
                GD.PrintErr($"[PvzheAddon] StepMovablePlant error: {ex.Message}");
            }
        }

        private static ZenGardenScreen FindCurrentZenGarden()
        {
            return _layer?.GetTree()?.CurrentScene as ZenGardenScreen;
        }

        private static void ExecuteCancelRightClick()
        {
            try
            {
                var zen = FindCurrentZenGarden();
                if (zen != null)
                {
                    MiZenCancelTool?.Invoke(zen, null);
                    return;
                }

                var ppc = TowerDefenseManager.Instance?.GetPacketPickControl();
                if (ppc != null && GodotObject.IsInstanceValid(ppc) && ppc.IsPicking())
                    ppc.Release();

                var chars = TowerDefenseManager.Instance?.GetCharacter();
                if (chars != null)
                {
                    int cnt = chars.Count;
                    for (int i = 0; i < cnt; i++)
                    {
                        var ch = chars[i].AsGodotObject() as TowerDefenseCharacter;
                        if (ch == null || !GodotObject.IsInstanceValid(ch) || ch.die || ch.componentManager == null) continue;
                        var mpc = ch.componentManager.GetRuntime<MousePressComponent>();
                        if (mpc != null && mpc.ToggleMode && mpc.IsPressed)
                            MiMouseCancelAim?.Invoke(mpc, new object[] { Vector2.Zero });
                    }
                }

                _cachedAimingActive = false;
                TriggerActionPulse("Release");
            }
            catch (Exception ex)
            {
                GD.PrintErr($"[PvzheAddon] ExecuteCancelRightClick error: {ex.Message}");
            }
        }

        private static bool GetBoolConfig(string key)
        {
            try { return GameSaveManager.Instance != null && GameSaveManager.Instance.GetConfigValue(key).AsBool(); }
            catch { return false; }
        }

        private static void TogglePlantHealth()
        {
            try
            {
                bool next = !GetBoolConfig("ShowPlantHealth");
                GameSaveManager.Instance?.SetConfigValue("ShowPlantHealth", next);
                BattleEventBus.Instance?.EmitShowPlantHealth(next);
                GameSaveManager.Instance?.SaveGameConfig();
                RefreshLabels();
            }
            catch { }
        }

        private static void ToggleZombieHealth()
        {
            try
            {
                bool next = !GetBoolConfig("ShowZombieHealth");
                GameSaveManager.Instance?.SetConfigValue("ShowZombieHealth", next);
                BattleEventBus.Instance?.EmitShowZombieHealth(next);
                GameSaveManager.Instance?.SaveGameConfig();
                RefreshLabels();
            }
            catch { }
        }

        private static void TogglePacketFront()
        {
            try
            {
                bool next = !GetBoolConfig("PacketUIFront");
                GameSaveManager.Instance?.SetConfigValue("PacketUIFront", next);
                BattleEventBus.Instance?.EmitPacketUIFront(next);
                GameSaveManager.Instance?.SaveGameConfig();
                RefreshLabels();
            }
            catch { }
        }

        private static void TriggerActionPulse(string actionName)
        {
            try
            {
                Input.ParseInputEvent(new InputEventAction { Action = actionName, Pressed = true, Strength = 1f });
                Input.ParseInputEvent(new InputEventAction { Action = actionName, Pressed = false, Strength = 0f });
            }
            catch { }
        }

        private static void TriggerZoom(bool zoomIn)
        {
            try
            {
                TriggerActionPulse(zoomIn ? "RollUp" : "RollDown");
                var vp = _layer?.GetViewport();
                Vector2 center = vp != null ? vp.GetVisibleRect().Size * 0.5f : new Vector2(640, 360);
                Input.ParseInputEvent(new InputEventMouseButton
                {
                    ButtonIndex = zoomIn ? MouseButton.WheelUp : MouseButton.WheelDown,
                    Pressed = true,
                    Factor = 1f,
                    Position = center,
                    GlobalPosition = center,
                });
            }
            catch { }
        }

        private static void TogglePlayerStatus()
        {
            try
            {
                bool active = Input.IsActionPressed("ShowPlayerStatus");
                Input.ParseInputEvent(new InputEventAction { Action = "ShowPlayerStatus", Pressed = !active, Strength = active ? 0f : 1f });
            }
            catch { }
        }

        public static void OnHammerInput(TowerDefenseHammerMode hammerMode, InputEvent ev)
        {
            try
            {
                if (hammerMode == null || !GodotObject.IsInstanceValid(hammerMode)) return;
                if (ev is InputEventScreenTouch st && st.Pressed)
                {
                    var sprite = FiHammerSprite?.GetValue(hammerMode) as Node2D;
                    if (sprite != null && GodotObject.IsInstanceValid(sprite))
                    {
                        sprite.GlobalPosition = hammerMode.GetCanvasTransform().AffineInverse() * st.Position;
                    }
                }
            }
            catch { }
        }

        public static void OnMousePressConfigured(MousePressComponent mpc)
        {
            try
            {
                if (mpc == null || FiMouseDoubleWin == null || !Global.IsMobile) return;
                float cur = (float)FiMouseDoubleWin.GetValue(mpc);
                if (cur > 0f && cur < 0.42f)
                    FiMouseDoubleWin.SetValue(mpc, 0.42f);
            }
            catch { }
        }

        public static void OnSandboxBoardInput(InputEvent ev)
        {
            if (!_sandboxInspectArmed) return;
            if (ev is InputEventMouseButton mb && mb.Pressed && mb.ButtonIndex == MouseButton.Left)
                mb.ButtonIndex = MouseButton.Right;
        }
    }
}
