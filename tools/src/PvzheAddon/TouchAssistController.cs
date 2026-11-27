using System;
using System.Collections.Generic;
using System.Reflection;
using Godot;

namespace PvzheAddon
{
    /// <summary>
    /// Native Godot 4.7 Mobile Touch Assist overlay solving every PC-only / non-touch mechanic
    /// in PvZ Hybrid Remake v0.33 with near-zero per-frame CPU/GC overhead:
    ///  - Dirty-flagged layout (0 layout calls/frame during steady gameplay).
    ///  - Per-battle cached CanMowerMove() check (0 map-grid loops per frame).
    ///  - Event/cadence-gated MousePressComponent & DragMoveComponent detection (avoids Variant array boxing every frame).
    ///  - Cached CanvasItem visibility updates (0 redundant Godot P/Invoke property sets).
    /// </summary>
    public static class TouchAssistController
    {
        private enum DpadMode { Auto = 0, AlwaysOn = 1, AlwaysOff = 2 }

        private static CanvasLayer _layer;
        private static Button _pillBtn;
        private static PanelContainer _barPanel;
        private static HBoxContainer _barBox;

        private static Button _menuLangBtn;
        private static Button _cancelBtn;
        private static Button _sandboxInspectBtn;
        private static bool _sandboxInspectArmed;

        private static Control _dpadRoot;
        private static Button _dpadUp, _dpadDown, _dpadLeft, _dpadRight, _dpadCycle;
        private static Label _dpadBadge;
        private static DpadMode _dpadMode = DpadMode.Auto;
        private static Vector2I _heldDir = Vector2I.Zero;
        private static double _repeatTimer;
        private static int _selectedMovableIdx;

        // Cached per-battle detection state
        private static ulong _cachedBattleControlId;
        private static bool _cachedBattleHasMowerMove;
        private static bool _hasDragMovePlants;
        private static bool _hasMousePressPlants;
        private static bool _cachedAimingActive;
        private static int _dragScanCounter;
        private static int _aimScanCounter;
        private static int _mousePressPresenceCounter;

        // Layout dirty-flagging
        private static Vector2 _lastViewportSize = Vector2.Zero;
        private static bool _layoutDirty = true;

        private static Button _btnDpadMode;
        private static Button _btnPlantHp;
        private static Button _btnZombieHp;
        private static Button _btnPacketFront;
        private static Button _btnZoomIn;
        private static Button _btnZoomOut;
        private static Button _btnPlayers;
        private static Button _btnLang;

        private static readonly FieldInfo FiMowerPreviewSprite = typeof(TowerDefenseMowerManager).GetField("_previewSprite", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo FiMowerPreviewGrid = typeof(TowerDefenseMowerManager).GetField("_previewGridPosition", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo MiMowerMovePreview = typeof(TowerDefenseMowerManager).GetMethod("MovePreviewTo", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo MiMowerTryMove = typeof(TowerDefenseMowerManager).GetMethod("TryMoveCell", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        private static readonly MethodInfo MiMowerGetPos = typeof(TowerDefenseMowerManager).GetMethod("GetMowerPreviewPosition", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo MiDragTryMoveDir = typeof(DragMoveComponent).GetMethod("TryMoveInDirection", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo MiMouseCancelAim = typeof(MousePressComponent).GetMethod("CancelAim", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo FiMouseDoubleWin = typeof(MousePressComponent).GetField("_doublePressWindow", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo MiZenCancelTool = typeof(ZenGardenScreen).GetMethod("CancelTool", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        private static readonly FieldInfo FiHammerSprite = typeof(TowerDefenseHammerMode).GetField("hammer", BindingFlags.Instance | BindingFlags.NonPublic);

        private static bool _barOpen;
        private static bool _lastBarInBattle;
        private static bool _lastBarInMainMenu;
        private static bool _draggingPill;
        private static Vector2 _pillDragStart;
        private static Vector2 _pillPos = new Vector2(-1, -1);
        private static bool _pillMoved;
        private static bool _initialized;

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
            GD.Print("[PvzheAddon] TouchAssistController UI ready.");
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

        private static void StyleButton(Button b, Color bg, Color border, int fontSize = 15, int radius = 10)
        {
            LocaleManager.MarkOwnNode(b);
            var normal = MakeBox(bg, border, radius, 2, 10, 6);
            var pressed = MakeBox(bg.Lightened(0.22f), border.Lightened(0.25f), radius, 2, 10, 6);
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

        private static void BuildMainMenuLangButton()
        {
            _menuLangBtn = new Button
            {
                Name = "HeagonMenuLangBtn",
                CustomMinimumSize = new Vector2(142, 42),
                Visible = false,
            };
            StyleButton(_menuLangBtn, new Color(0.10f, 0.24f, 0.14f, 0.88f), new Color(0.55f, 0.90f, 0.38f, 0.95f), 16, 14);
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
                CustomMinimumSize = new Vector2(58, 38),
            };
            StyleButton(_pillBtn, new Color(0.09f, 0.12f, 0.18f, 0.78f), new Color(0.45f, 0.82f, 1.0f, 0.85f), 14, 16);
            _pillBtn.GuiInput += OnPillGuiInput;
            _layer.AddChild(_pillBtn);

            _barPanel = new PanelContainer
            {
                Name = "HeagonTouchBar",
                Visible = false,
            };
            LocaleManager.MarkOwnNode(_barPanel);
            _barPanel.AddThemeStyleboxOverride("panel", MakeBox(new Color(0.06f, 0.08f, 0.12f, 0.86f), new Color(0.38f, 0.75f, 0.95f, 0.85f), 12, 2, 8, 6));

            _barBox = new HBoxContainer { Name = "HeagonTouchBarBox" };
            LocaleManager.MarkOwnNode(_barBox);
            _barBox.AddThemeConstantOverride("separation", 6);
            _barPanel.AddChild(_barBox);

            _btnDpadMode = MakeBarButton("D-Pad", new Color(0.16f, 0.34f, 0.22f, 0.92f), () =>
            {
                _dpadMode = (DpadMode)(((int)_dpadMode + 1) % 3);
                RefreshLabels();
            });
            _btnPlantHp = MakeBarButton("P-HP", new Color(0.14f, 0.28f, 0.18f, 0.92f), TogglePlantHealth);
            _btnZombieHp = MakeBarButton("Z-HP", new Color(0.36f, 0.14f, 0.18f, 0.92f), ToggleZombieHealth);
            _btnPacketFront = MakeBarButton("Top", new Color(0.24f, 0.22f, 0.34f, 0.92f), TogglePacketFront);
            _btnZoomIn = MakeBarButton("+", new Color(0.16f, 0.24f, 0.36f, 0.92f), () => TriggerZoom(true));
            _btnZoomOut = MakeBarButton("-", new Color(0.16f, 0.24f, 0.36f, 0.92f), () => TriggerZoom(false));
            _btnPlayers = MakeBarButton("P", new Color(0.28f, 0.24f, 0.14f, 0.92f), TogglePlayerStatus);
            _btnLang = MakeBarButton("EN/VI", new Color(0.14f, 0.28f, 0.36f, 0.92f), () =>
            {
                LocaleManager.CycleLanguage(_layer.GetTree());
                RefreshLabels();
            });

            _layer.AddChild(_barPanel);
        }

        private static Button MakeBarButton(string text, Color bg, Action onPress)
        {
            var b = new Button { Name = "HeagonBarBtn_" + text, Text = text, CustomMinimumSize = new Vector2(46, 36) };
            StyleButton(b, bg, new Color(0.75f, 0.85f, 0.95f, 0.75f), 13, 8);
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
                CustomMinimumSize = new Vector2(118, 48),
                Visible = false,
            };
            StyleButton(_cancelBtn, new Color(0.72f, 0.14f, 0.14f, 0.90f), new Color(1.0f, 0.75f, 0.72f, 0.95f), 16, 14);
            _cancelBtn.Pressed += ExecuteCancelRightClick;
            _layer.AddChild(_cancelBtn);
        }

        private static void BuildSandboxInspectButton()
        {
            _sandboxInspectBtn = new Button
            {
                Name = "HeagonSandboxInspectBtn",
                CustomMinimumSize = new Vector2(130, 42),
                Visible = false,
            };
            StyleButton(_sandboxInspectBtn, new Color(0.18f, 0.26f, 0.42f, 0.88f), new Color(0.55f, 0.82f, 1.0f, 0.95f), 14, 12);
            _sandboxInspectBtn.Pressed += () =>
            {
                _sandboxInspectArmed = !_sandboxInspectArmed;
                RefreshLabels();
            };
            _layer.AddChild(_sandboxInspectBtn);
        }

        private static void BuildVirtualDpad()
        {
            _dpadRoot = new Control
            {
                Name = "HeagonVirtualDpad",
                CustomMinimumSize = new Vector2(196, 196),
                Size = new Vector2(196, 196),
                MouseFilter = Control.MouseFilterEnum.Ignore,
                Visible = false,
            };
            LocaleManager.MarkOwnNode(_dpadRoot);

            const float sz = 60f;
            const float gap = 4f;
            float cx = 68f;
            float cy = 68f;

            _dpadUp = MakeDirButton(new Vector2(cx, cy - sz - gap), new Vector2(sz, sz), Vector2I.Up);
            _dpadDown = MakeDirButton(new Vector2(cx, cy + sz + gap), new Vector2(sz, sz), Vector2I.Down);
            _dpadLeft = MakeDirButton(new Vector2(cx - sz - gap, cy), new Vector2(sz, sz), Vector2I.Left);
            _dpadRight = MakeDirButton(new Vector2(cx + sz + gap, cy), new Vector2(sz, sz), Vector2I.Right);

            _dpadCycle = new Button
            {
                Name = "HeagonDpadCycle",
                Text = "NEXT",
                Position = new Vector2(cx + 4, cy + 4),
                Size = new Vector2(sz - 8, sz - 8),
            };
            StyleButton(_dpadCycle, new Color(0.16f, 0.28f, 0.16f, 0.78f), new Color(0.65f, 0.95f, 0.50f, 0.85f), 14, 26);
            _dpadCycle.Pressed += CycleMovableTarget;
            _dpadRoot.AddChild(_dpadCycle);

            _dpadBadge = new Label
            {
                Name = "HeagonDpadBadge",
                Position = new Vector2(0, -22),
                Size = new Vector2(196, 20),
                HorizontalAlignment = HorizontalAlignment.Center,
            };
            LocaleManager.MarkOwnNode(_dpadBadge);
            if (LocaleManager.UiFont != null) _dpadBadge.AddThemeFontOverride("font", LocaleManager.UiFont);
            _dpadBadge.AddThemeFontSizeOverride("font_size", 13);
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
            StyleButton(b, new Color(0.08f, 0.11f, 0.16f, 0.68f), new Color(0.55f, 0.92f, 0.45f, 0.85f), 18, 16);
            var arrow = new Polygon2D
            {
                Name = "HeagonArrow",
                Position = size * 0.5f,
                Color = new Color(0.92f, 1.0f, 0.88f, 0.96f),
                Antialiased = true,
            };
            LocaleManager.MarkOwnNode(arrow);
            if (dir == Vector2I.Up)
                arrow.Polygon = new[] { new Vector2(0, -13), new Vector2(14, 10), new Vector2(-14, 10) };
            else if (dir == Vector2I.Down)
                arrow.Polygon = new[] { new Vector2(0, 13), new Vector2(14, -10), new Vector2(-14, -10) };
            else if (dir == Vector2I.Left)
                arrow.Polygon = new[] { new Vector2(-13, 0), new Vector2(10, -14), new Vector2(10, 14) };
            else
                arrow.Polygon = new[] { new Vector2(13, 0), new Vector2(-10, -14), new Vector2(-10, 14) };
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
                    ? "[VI] Tiếng Việt"
                    : (LocaleManager.CurrentLang == "en" ? "[EN] English" : "[ZH] 中文");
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
                _dpadBadge.Text = LocaleManager.T("MOVE D-PAD", "DI CHUYỂN");
            if (_btnDpadMode != null && GodotObject.IsInstanceValid(_btnDpadMode))
            {
                string modeStr = _dpadMode == DpadMode.Auto ? LocaleManager.T("Auto", "Tự")
                               : (_dpadMode == DpadMode.AlwaysOn ? LocaleManager.T("On", "Bật") : LocaleManager.T("Off", "Tắt"));
                _btnDpadMode.Text = $"D-Pad:{modeStr}";
                bool pHp = GetBoolConfig("ShowPlantHealth");
                bool zHp = GetBoolConfig("ShowZombieHealth");
                bool pFront = GetBoolConfig("PacketUIFront");
                _btnPlantHp.Text = LocaleManager.T(pHp ? "Plant HP:ON" : "Plant HP", pHp ? "Máu Cây:BẬT" : "Máu Cây");
                _btnZombieHp.Text = LocaleManager.T(zHp ? "Zom HP:ON" : "Zom HP", zHp ? "Máu Zom:BẬT" : "Máu Zom");
                _btnPacketFront.Text = LocaleManager.T(pFront ? "Top:ON" : "Cards Top", pFront ? "Trên:BẬT" : "Thẻ Trên");
                _btnPlayers.Text = LocaleManager.T("Players", "Người Chơi");
                _btnLang.Text = LocaleManager.CurrentLang == "vi" ? "VI / EN" : "EN / VI";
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

            SetVis(_menuLangBtn, inMainMenu);
            bool showPill = !isLoading && scene != "Loading";
            SetVis(_pillBtn, showPill);
            if (!showPill && _barPanel.Visible)
            {
                _barOpen = false;
                _barPanel.Visible = false;
            }

            // Only update quick-bar button visibility when bar is open (saves 7 P/Invoke checks/frame!)
            if (_barOpen)
            {
                SetVis(_btnDpadMode, inBattle);
                SetVis(_btnPlantHp, inBattle);
                SetVis(_btnZombieHp, inBattle);
                SetVis(_btnPacketFront, inBattle);
                SetVis(_btnPlayers, inBattle && Global.IsMultiplayerMode);
                SetVis(_btnZoomIn, !inMainMenu);
                SetVis(_btnZoomOut, !inMainMenu);
                if (inBattle != _lastBarInBattle || inMainMenu != _lastBarInMainMenu)
                {
                    _lastBarInBattle = inBattle;
                    _lastBarInMainMenu = inMainMenu;
                    _layoutDirty = true;
                }
            }

            if (inBattle)
            {
                var ctrl = td.currentControl;
                ulong ctrlId = (ctrl != null && GodotObject.IsInstanceValid(ctrl)) ? ctrl.GetInstanceId() : 0UL;
                if (ctrlId != _cachedBattleControlId)
                {
                    _cachedBattleControlId = ctrlId;
                    _cachedBattleHasMowerMove = CheckMapHasMowerMove();
                    _hasDragMovePlants = false;
                    _hasMousePressPlants = false;
                    _cachedAimingActive = false;
                    _dragScanCounter = 40;
                    _mousePressPresenceCounter = 25;
                }

                // Only scan characters for DragMoveComponent every 45 frames if the map itself isn't already CanMowerMove
                if (!_cachedBattleHasMowerMove && ++_dragScanCounter >= 45)
                {
                    _dragScanCounter = 0;
                    _hasDragMovePlants = ScanForDragMovePlants(td);
                }
            }
            else
            {
                _cachedBattleControlId = 0UL;
                _cachedBattleHasMowerMove = false;
                _hasDragMovePlants = false;
                _hasMousePressPlants = false;
                _cachedAimingActive = false;
                _heldDir = Vector2I.Zero;
            }

            bool hasMovable = _cachedBattleHasMowerMove || _hasDragMovePlants;
            bool showDpad = inBattle && (
                _dpadMode == DpadMode.AlwaysOn ||
                (_dpadMode == DpadMode.Auto && hasMovable)
            );
            SetVis(_dpadRoot, showDpad);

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
                var ppc = td.GetPacketPickControl();
                if (ppc != null && GodotObject.IsInstanceValid(ppc) && ppc.IsPicking())
                {
                    needCancel = true;
                }
                else
                {
                    // Refresh whether any aimable plant exists once per ~1s; only poll aiming every 6 frames if present!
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

            // Dirty-flagged layout: only recompute on viewport resize or explicit UI change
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

            _menuLangBtn.Position = new Vector2(sz.X - _menuLangBtn.Size.X - 18, 16);

            if (_pillPos.X < 0)
            {
                _pillPos = new Vector2(sz.X - 74, sz.Y * 0.42f);
            }
            _pillPos = new Vector2(
                Mathf.Clamp(_pillPos.X, 8, Math.Max(8, sz.X - _pillBtn.Size.X - 8)),
                Mathf.Clamp(_pillPos.Y, 8, Math.Max(8, sz.Y - _pillBtn.Size.Y - 8))
            );
            _pillBtn.Position = _pillPos;

            if (_barPanel.Visible)
            {
                _barPanel.ResetSize();
                Vector2 bsz = _barPanel.GetCombinedMinimumSize();
                _barPanel.Size = bsz;
                float bx = Mathf.Clamp(_pillPos.X - bsz.X - 8, 8, Math.Max(8, sz.X - bsz.X - 8));
                float by = Mathf.Clamp(_pillPos.Y, 8, Math.Max(8, sz.Y - bsz.Y - 8));
                _barPanel.Position = new Vector2(bx, by);
            }

            float leftOffset = sz.X < 900 ? 124f : 216f;
            _dpadRoot.Position = new Vector2(leftOffset, sz.Y - _dpadRoot.Size.Y - 22f);
            _cancelBtn.Position = new Vector2(sz.X - _cancelBtn.Size.X - 16f, sz.Y - 220f);
            _sandboxInspectBtn.Position = new Vector2(sz.X - _sandboxInspectBtn.Size.X - 16f, sz.Y - 64f);
        }

        private static bool CheckMapHasMowerMove()
        {
            try
            {
                var mapFeature = TowerDefenseManager.GetMapFeature();
                if (mapFeature == null || !GodotObject.IsInstanceValid(mapFeature) || mapFeature.config == null) return false;
                int gx = mapFeature.config.gridNum.X;
                int gy = mapFeature.config.gridNum.Y;
                for (int x = 1; x <= gx; x++)
                {
                    for (int y = 1; y <= gy; y++)
                    {
                        var cell = TowerDefenseManager.GetMapCell(new Vector2I(x, y));
                        if (cell != null && GodotObject.IsInstanceValid(cell) && cell.CanMowerMove())
                            return true;
                    }
                }
            }
            catch { }
            return false;
        }

        private static bool ScanForDragMovePlants(TowerDefenseManager td)
        {
            try
            {
                var chars = td.GetCharacter();
                if (chars == null) return false;
                int cnt = chars.Count;
                for (int i = 0; i < cnt; i++)
                {
                    var ch = chars[i].AsGodotObject() as TowerDefenseCharacter;
                    if (ch == null || !GodotObject.IsInstanceValid(ch) || ch.die) continue;
                    if (GetDragMoveComponent(ch) != null) return true;
                }
            }
            catch { }
            return false;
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
