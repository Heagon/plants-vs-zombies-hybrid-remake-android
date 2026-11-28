using System;
using System.Collections.Generic;
using System.Reflection;
using Godot;

namespace PvzheAddon
{
    /// <summary>
    /// Automatically collects dropped Sun after it has rested on the ground for >= 2.0 seconds.
    ///
    /// Safety guarantees:
    ///  - Enabled by default; toggleable in the PAD/ĐK battle quick bar and persisted to user://heagon_autosun.txt.
    ///  - Uses battle elapsed time (pauses cleanly whenever SceneTree.Paused or TowerDefenseControlNew.waitPause is true).
    ///  - Tracks pooled TowerDefenseSunBase nodes by (instanceId, _leaseVersion) so recycled pool objects never
    ///    inherit stale ground timers from earlier drops.
    ///  - Only starts the 2.0s timer once the Sun has genuinely landed on the ground (sky-drop `over == true` OR
    ///    bounce-arc `!moveComponent.HasActiveMovement` after spawn scale-in).
    ///  - Never auto-collects negative/enemy suns (`GetCollectValue() <= 0`), tactical explosive/trigger suns
    ///    (`TowerDefenseSunDoom`, `TowerDefenseSunIce`, `TowerDefenseSunJalapeno`, `TowerDefenseSunMagic`),
    ///    `TowerDefenseBrainSun` (which natively auto-collects), or another player's `AccountOwned` sun in Multiplayer.
    /// </summary>
    public static class SunAutoCollector
    {
        private const string PrefPath = "user://heagon_autosun.txt";
        private const double GroundDelaySeconds = 2.0;
        private static readonly StringName SunDropGroup = new StringName("SunDropItem");
        private static readonly FieldInfo FiLeaseVersion =
            typeof(TowerDefenseSunBase).GetField("_leaseVersion", BindingFlags.Instance | BindingFlags.NonPublic);

        private struct TrackedSun
        {
            public int LeaseVersion;
            public double GroundedAt;
            public ulong LastSeenScan;
        }

        private static bool _loadedPref;
        private static bool _enabled = true;
        private static ulong _cachedCtrlId;
        private static double _battleClock;
        private static int _scanFrameCounter;
        private static ulong _scanEpoch;

        private static readonly Dictionary<ulong, TrackedSun> _tracked = new Dictionary<ulong, TrackedSun>(64);
        private static readonly List<ulong> _staleIds = new List<ulong>(32);

        public static bool Enabled
        {
            get
            {
                EnsureLoaded();
                return _enabled;
            }
        }

        public static void EnsureLoaded()
        {
            if (_loadedPref) return;
            _loadedPref = true;
            _enabled = true;
            try
            {
                if (FileAccess.FileExists(PrefPath))
                {
                    string v = (FileAccess.GetFileAsString(PrefPath) ?? "").Trim();
                    if (v == "0" || v.Equals("false", StringComparison.OrdinalIgnoreCase))
                        _enabled = false;
                    else if (v == "1" || v.Equals("true", StringComparison.OrdinalIgnoreCase))
                        _enabled = true;
                }
            }
            catch { }
        }

        public static void Toggle()
        {
            EnsureLoaded();
            _enabled = !_enabled;
            try
            {
                using var fa = FileAccess.Open(PrefPath, FileAccess.ModeFlags.Write);
                fa?.StoreString(_enabled ? "1" : "0");
            }
            catch { }
            if (!_enabled)
            {
                _tracked.Clear();
            }
            GD.Print($"[PvzheAddon] SunAutoCollector toggled -> {(_enabled ? "ON (2.0s)" : "OFF")}");
        }

        public static void OnFrame(Node anchor, double delta, bool inBattle)
        {
            EnsureLoaded();

            if (!inBattle)
            {
                if (_cachedCtrlId != 0UL || _tracked.Count > 0)
                {
                    _cachedCtrlId = 0UL;
                    _battleClock = 0.0;
                    _tracked.Clear();
                }
                return;
            }

            var td = TowerDefenseManager.Instance;
            var ctrl = td?.currentControl;
            ulong ctrlId = (ctrl != null && GodotObject.IsInstanceValid(ctrl)) ? ctrl.GetInstanceId() : 0UL;
            if (ctrlId != _cachedCtrlId)
            {
                _cachedCtrlId = ctrlId;
                _battleClock = 0.0;
                _scanFrameCounter = 0;
                _tracked.Clear();
            }

            if (!_enabled) return;

            var tree = anchor?.GetTree();
            if (tree == null || tree.Paused) return;
            if (ctrl is TowerDefenseControlNew ctrlNew && (!ctrlNew.isGameRunning || ctrlNew.waitPause))
                return;

            // Advance battle clock only while unpaused gameplay is running
            if (delta > 0.0 && delta < 0.5)
                _battleClock += delta;

            // Scan every 6 physics frames (~0.1s resolution, negligible CPU cost)
            if (++_scanFrameCounter < 6) return;
            _scanFrameCounter = 0;

            try
            {
                ScanAndCollect(tree);
            }
            catch (Exception ex)
            {
                GD.PrintErr($"[PvzheAddon] SunAutoCollector error: {ex.Message}");
            }
        }

        private static void ScanAndCollect(SceneTree tree)
        {
            var nodes = tree.GetNodesInGroup(SunDropGroup);
            int count = nodes != null ? nodes.Count : 0;
            if (count == 0)
            {
                if (_tracked.Count > 0) _tracked.Clear();
                return;
            }

            _scanEpoch++;
            bool isMp = Global.IsMultiplayerMode;
            EconomyAccountId localPeerAccount = default;
            bool hasLocalPeerAccount = false;
            if (isMp && MultiPlayerManager.Instance != null && !string.IsNullOrEmpty(MultiPlayerManager.Instance.peerId))
            {
                hasLocalPeerAccount = EconomyAccountId.TryFromPeerId(MultiPlayerManager.Instance.peerId, out localPeerAccount);
            }

            for (int i = 0; i < count; i++)
            {
                var sun = nodes[i] as TowerDefenseSunBase;
                if (sun == null || !GodotObject.IsInstanceValid(sun) || !sun.IsInsideTree()) continue;
                if (sun.isCollect || sun.die || sun.autoCollect) continue;
                if (!IsEligibleForAutoCollect(sun, isMp, hasLocalPeerAccount, localPeerAccount)) continue;

                ulong id = sun.GetInstanceId();
                int lease = ReadLeaseVersion(sun);

                // Landed on ground: sky-drop sets `over == true`, Sunflower bounce stops MoveComponent (`!HasActiveMovement`)
                var mc = sun.moveComponent;
                bool isGrounded = sun.over || (mc != null && GodotObject.IsInstanceValid(mc) && !mc.HasActiveMovement);
                if (!isGrounded)
                {
                    _tracked.Remove(id);
                    continue;
                }

                // Also require initial spawn scale-in tween to be mostly settled so fresh spawns never start early
                var sp = sun.sprite;
                if (sp != null && GodotObject.IsInstanceValid(sp) && sp.Scale.X < 0.35f)
                {
                    _tracked.Remove(id);
                    continue;
                }

                if (!_tracked.TryGetValue(id, out var entry) || entry.LeaseVersion != lease)
                {
                    _tracked[id] = new TrackedSun
                    {
                        LeaseVersion = lease,
                        GroundedAt = _battleClock,
                        LastSeenScan = _scanEpoch,
                    };
                    continue;
                }

                entry.LastSeenScan = _scanEpoch;
                if (_battleClock - entry.GroundedAt >= GroundDelaySeconds)
                {
                    _tracked.Remove(id);
                    sun.Collection();
                }
                else
                {
                    _tracked[id] = entry;
                }
            }

            // Prune entries whose suns were collected manually, expired, or pooled
            if (_tracked.Count > 0)
            {
                _staleIds.Clear();
                foreach (var kv in _tracked)
                {
                    if (kv.Value.LastSeenScan != _scanEpoch)
                        _staleIds.Add(kv.Key);
                }
                for (int i = 0; i < _staleIds.Count; i++)
                    _tracked.Remove(_staleIds[i]);
            }
        }

        private static bool IsEligibleForAutoCollect(
            TowerDefenseSunBase sun,
            bool isMp,
            bool hasLocalPeerAccount,
            EconomyAccountId localPeerAccount)
        {
            // Skip BrainSun (natively auto-collects on scale tween end) and tactical explosive/trigger suns
            // (DoomSun, IceSun, JalapenoSun, MagicSun) which the base game intentionally leaves for manual timing.
            if (sun is TowerDefenseBrainSun
                || sun is TowerDefenseSunDoom
                || sun is TowerDefenseSunIce
                || sun is TowerDefenseSunJalapeno
                || sun is TowerDefenseSunMagic)
            {
                return false;
            }

            // Never auto-collect enemy/negative sun (e.g. zombieCamp QXSun)
            if (sun.GetCollectValue() <= 0L)
                return false;

            // Multiplayer ownership safety: never collect another player's AccountOwned sun
            if (isMp && sun.OwnershipPolicy == SunDropOwnershipPolicy.AccountOwned)
            {
                var acc = sun.AccountId;
                if (!acc.IsLocal && (!hasLocalPeerAccount || acc != localPeerAccount))
                    return false;
            }

            return true;
        }

        private static int ReadLeaseVersion(TowerDefenseSunBase sun)
        {
            try
            {
                if (FiLeaseVersion != null)
                    return (int)FiLeaseVersion.GetValue(sun);
            }
            catch { }
            return 0;
        }
    }
}
