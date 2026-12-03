using System;
using System.Collections.Generic;

namespace PSLivestockIdentifier
{
    // Uses existing per-item nightly delegates, not method patches or a second mod.
    internal sealed class RatIdentityService
    {
        internal const string ModId = "ps_livestock_identifier";
        private readonly ModLog _log;
        private PlayerStore _store;
        private RatIdentityRegistry _registry;
        private RatIdentityFileStore _files;
        private string _runId;
        private int _slot;
        private bool _blocked;
        private bool _active;
        private int _cycleDepth;
        private int _nightDay = -1;
        private readonly HashSet<GameItem> _wrapped = new HashSet<GameItem>();
        private readonly List<Action> _unhooks = new List<Action>();
        private readonly HashSet<string> _warnings = new HashSet<string>();
        private readonly HashSet<int> _ambiguous = new HashSet<int>();

        public RatIdentityService(ModLog log) { _log = log; }

        public void Enable()
        {
            if (_active) return;
            _active = true;
            ModHook.OnGoingSleepEarly += BeforeNight;
            ModHook.OnGoingSleepLate += AfterNight;
            ModHook.OnWakingUpLate += AfterWake;
            ModHook.OnShutterOpenedEarly += Scan;
            ModHook.OnShutterClosedLate += Scan;
            ModHook.OnPlaceInventorInventoryItemLate += OnPlacement;
            Reload();
        }

        public void Disable()
        {
            if (!_active) return;
            _active = false;
            ModHook.OnGoingSleepEarly -= BeforeNight;
            ModHook.OnGoingSleepLate -= AfterNight;
            ModHook.OnWakingUpLate -= AfterWake;
            ModHook.OnShutterOpenedEarly -= Scan;
            ModHook.OnShutterClosedLate -= Scan;
            ModHook.OnPlaceInventorInventoryItemLate -= OnPlacement;
            ClearContext();
        }

        public void Reload() { ClearContext(); Scan(); }

        private void ClearContext()
        {
            foreach (Action unhook in _unhooks) unhook();
            _unhooks.Clear();
            _wrapped.Clear();
            _warnings.Clear();
            _ambiguous.Clear();
            _store = null;
            _registry = null;
            _files = null;
            _blocked = false;
            _runId = null;
            _nightDay = -1;
        }

        private bool EnsureContext()
        {
            if (!_active || !PlayerStore.HasInstance || PlayerStore.Instance == null || StoreStation.Instance == null) return false;
            PlayerStore store = PlayerStore.Instance;
            // Starter inventories can be created before InitialSave assigns the run and slot.
            // Never attach a temporary registry to that not-yet-initialized playthrough.
            if (String.IsNullOrEmpty(store.runID) || store.saveSlotId < 0) return false;
            if (!ReferenceEquals(_store, store) || _slot != store.saveSlotId || _runId != (store.runID ?? ""))
            {
                ClearContext();
                _store = store;
                _slot = store.saveSlotId;
                _runId = store.runID ?? "";
                try
                {
                    _files = new RatIdentityFileStore(ModHelper.GetModFolder(ModId), _slot, _runId);
                    string source;
                    RatIdentityData data = _files.LoadOrCreate(out source);
                    _registry = new RatIdentityRegistry(data);
                    _log.Log("Rat identities: " + source + ". File: " + _files.RegistryPath);
                }
                catch (Exception ex)
                {
                    _blocked = true;
                    Warn("registry", "Rat naming paused; saved identity data was left intact: " + ex.Message);
                }
            }
            return !_blocked && _registry != null;
        }

        private int Day { get { return Math.Max(StoreStation.GetDayCounter(), _nightDay); } }
        private void OnPlacement(List<GameItem> items) { if (_cycleDepth == 0) Scan(); }
        private void BeforeNight()
        {
            // Register all current rats before any ages advance, and wrap newly bought animals.
            Scan();
            if (_store != null) _nightDay = StoreStation.GetDayCounter() + 1;
        }
        private void AfterNight() { Scan(); }
        private void AfterWake() { _nightDay = -1; Scan(); }

        public RatIdentityRecord Get(GameItem item)
        {
            if (_cycleDepth != 0 || !EnsureContext()) return null;
            Scan();
            return _blocked || _registry == null || _ambiguous.Contains(item.uniqueId) ? null : _registry.Find(item.uniqueId);
        }

        internal RatIdentityData CopyData()
        {
            if (!EnsureContext()) return null;
            Scan();
            if (_blocked || _registry == null || _ambiguous.Count > 0) return null;
            var copy = new RatIdentityData { schema = _registry.Data.schema, slot = _slot, runId = _runId };
            foreach (RatIdentityRecord rat in _registry.Data.rats)
                copy.rats.Add(new RatIdentityRecord { uid = rat.uid, name = rat.name, origin = rat.origin,
                    birthDay = rat.birthDay, firstSeenDay = rat.firstSeenDay });
            return copy;
        }

        public void Scan()
        {
            if (_cycleDepth != 0) return;
            try
            {
                if (!EnsureContext()) return;
                List<GameItem> items = _store.FindAllItem(false);
                var caught = new HashSet<GameItem>();
                foreach (GameItem item in items)
                {
                    if (item != null && HasEnabledTag(item, "MOUSE_TRAP_TAG") && HasEnabledTag(item, "IS_OWNED_TAG"))
                    {
                        GameItem rat = RatTrap.GetTrapSlot(item)?.childItem;
                        if (IsRat(rat)) caught.Add(rat);
                    }
                }
                var rats = new List<GameItem>();
                var seen = new Dictionary<int, GameItem>();
                _ambiguous.Clear();
                foreach (GameItem item in items)
                {
                    if (item == null) continue;
                    bool own = HasEnabledTag(item, "IS_OWNED_TAG");
                    if (own && (IsRat(item) || HasEnabledTag(item, "MOUSE_TRAP_TAG"))) WrapCycle(item);
                    if (!IsRat(item) || (!own && !caught.Contains(item))) continue;
                    int uid = item.uniqueId;
                    if (uid <= 0) continue;
                    GameItem other;
                    if (seen.TryGetValue(uid, out other) && !ReferenceEquals(item, other)) _ambiguous.Add(uid);
                    else if (!seen.ContainsKey(uid)) { seen.Add(uid, item); rats.Add(item); }
                }
                // Deterministic bootstrap for existing animals, independent of hover order.
                rats.Sort((a, b) => a.uniqueId.CompareTo(b.uniqueId));
                foreach (GameItem rat in rats)
                {
                    if (_ambiguous.Contains(rat.uniqueId))
                    {
                        Warn("duplicate:" + rat.uniqueId, "Duplicate live rat UID detected; no identity assigned for UID " + rat.uniqueId);
                        continue;
                    }
                    string origin = caught.Contains(rat) ? RatIdentityRegistry.Caught :
                        HasPurchaseRecord(rat) ? RatIdentityRegistry.Purchased : RatIdentityRegistry.Unknown;
                    Assign(rat, origin, Day);
                    if (_blocked) break;
                }
            }
            catch (Exception ex) { Warn("scan", "Could not refresh rat identities: " + ex.Message); }
        }

        private void Assign(GameItem rat, string origin, int day)
        {
            try
            {
                int uid = rat.uniqueId;
                if (uid <= 0) return;
                RatIdentityRecord record = _registry.Find(uid);
                if (record == null)
                {
                    TagState sex = RawTag(rat, "ANIMAL_SEXE_TAG");
                    if (sex == null) return;
                    // The game treats a missing age tag as integer zero. Newly spawned pups
                    // can lack the tag until their first nightly age increment.
                    record = _registry.Assign(uid, sex.GetString(), day, Age(rat), origin);
                    try { _files.Save(_registry.Data); }
                    catch
                    {
                        // Never display an assignment that could not be committed externally.
                        _blocked = true;
                        _registry = null;
                        throw;
                    }
                    _log.Log("Assigned " + record.name + " to rat UID " + uid + " (" + record.origin + ").");
                }

            }
            catch (Exception ex) { Warn("rat:" + rat.uniqueId, "Could not assign rat UID " + rat.uniqueId + ": " + ex.Message); }
        }

        private void WrapCycle(GameItem item)
        {
            if (_wrapped.Contains(item) || item.onCycleEndSlotItemFunc == null) return;
            bool trap = HasEnabledTag(item, "MOUSE_TRAP_TAG");
            Action<GameItem, GameInventory, SlotMarker> original = item.onCycleEndSlotItemFunc;
            Action<GameItem, GameInventory, SlotMarker> wrapper = (curItem, inventory, marker) =>
            {
                HashSet<GameItem> before = null;
                try
                {
                    if (_active && EnsureContext()) before = SnapshotRats();
                }
                catch (Exception ex) { Warn("before-cycle", ex.Message); }
                _cycleDepth++;
                try { original(curItem, inventory, marker); }
                finally { _cycleDepth--; }
                // Original game exceptions propagate normally. Only our observation is guarded.
                try
                {
                    if (!_active || before == null || !EnsureContext()) return;
                    int nextDay = Math.Max(Day, StoreStation.GetDayCounter() + 1);
                    if (trap)
                    {
                        GameItem caught = RatTrap.GetTrapSlot(curItem)?.childItem;
                        if (IsRat(caught) && !before.Contains(caught)) Assign(caught, RatIdentityRegistry.Caught, nextDay);
                    }
                    else
                    {
                        foreach (GameItem rat in SnapshotRats())
                            if (!before.Contains(rat) && Age(rat) == 0)
                                Assign(rat, RatIdentityRegistry.Homebred, nextDay);
                    }
                }
                catch (Exception ex) { Warn("after-cycle", "Could not record rat origin: " + ex.Message); }
            };
            item.onCycleEndSlotItemFunc = wrapper;
            _wrapped.Add(item);
            _unhooks.Add(() => { if (item.onCycleEndSlotItemFunc == wrapper) item.onCycleEndSlotItemFunc = original; });
        }

        private HashSet<GameItem> SnapshotRats()
        {
            var rats = new HashSet<GameItem>();
            foreach (GameItem item in _store.FindAllItem(false)) if (IsRat(item)) rats.Add(item);
            return rats;
        }
        private static bool IsRat(GameItem item) { return item != null && item.identifier == "rat"; }
        private static TagState RawTag(GameItem item, string name)
        {
            TagState value;
            return item.state != null && item.state.dict.TryGetValue(name, out value) ? value : null;
        }
        private static bool HasEnabledTag(GameItem item, string name)
        {
            TagState value;
            if (item.modifiedState != null && item.modifiedState.dict.TryGetValue(name, out value)) return value != null && value.valueEnabled;
            return RawTag(item, name)?.valueEnabled == true;
        }
        private static bool HasPurchaseRecord(GameItem item) { return RawTag(item, "BOUGHT_PRICE_TAG") != null; }
        private static int Age(GameItem item) { return RawTag(item, "ANIMAL_AGE_TAG")?.valueInt ?? 0; }
        private void Warn(string key, string message) { if (_warnings.Add(key)) _log.Warning(message); }
    }
}
