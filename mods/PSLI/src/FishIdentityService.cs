using System;
using System.Collections.Generic;

namespace PSLivestockIdentifier
{
    internal sealed class FishIdentityService
    {
        private readonly ModLog _log;
        private readonly HashSet<string> _warnings = new HashSet<string>();
        private readonly HashSet<int> _ambiguous = new HashSet<int>();
        private PlayerStore _store;
        private FishIdentityRegistry _registry;
        private FishIdentityFileStore _files;
        private int _slot;
        private string _runId;
        private bool _active;
        private bool _blocked;
        private readonly FishBreedingObserver _breeding;
        private int _nightDay = -1;
        private sealed class Observation
        {
            internal string Species, Sex, Kind, Origin;
            internal int Count, Day;
            internal int? Age;
        }
        private readonly Dictionary<GameItem, Observation> _pending = new Dictionary<GameItem, Observation>();

        internal FishIdentityService(ModLog log) { _log = log; _breeding = new FishBreedingObserver(this); }

        internal void Enable()
        {
            if (_active) return;
            _active = true;
            ModHook.OnGoingSleepEarly += BeforeNight;
            ModHook.OnGoingSleepLate += Scan;
            ModHook.OnWakingUpLate += AfterWake;
            ModHook.OnShutterOpenedEarly += Scan;
            ModHook.OnShutterClosedLate += Scan;
            ModHook.OnPlaceInventorInventoryItemLate += OnPlacement;
            Reload();
        }

        internal void Disable()
        {
            if (!_active) return;
            _active = false;
            ModHook.OnGoingSleepEarly -= BeforeNight;
            ModHook.OnGoingSleepLate -= Scan;
            ModHook.OnWakingUpLate -= AfterWake;
            ModHook.OnShutterOpenedEarly -= Scan;
            ModHook.OnShutterClosedLate -= Scan;
            ModHook.OnPlaceInventorInventoryItemLate -= OnPlacement;
            ClearContext();
        }

        private void OnPlacement(List<GameItem> items) { Scan(); }
        private void BeforeNight()
        {
            Scan();
            if (_store != null) _nightDay = StoreStation.GetDayCounter() + 1;
        }
        private void AfterWake() { _nightDay = -1; Scan(); }
        internal int Day { get { return Math.Max(StoreStation.GetDayCounter(), _nightDay); } }
        internal bool Matches(PlayerStore store, int slot, string runId)
        {
            return _active && PlayerStore.HasInstance && ReferenceEquals(PlayerStore.Instance, store) &&
                store.saveSlotId == slot && store.runID == runId && EnsureContext();
        }
        internal FishIdentityRecord Find(int uid) { return _registry?.Find(uid); }
        internal bool IsHomebred(GameItem item)
        {
            Observation pending;
            return _pending.TryGetValue(item, out pending) ? pending.Origin == RatIdentityRegistry.Homebred :
                Find(item.uniqueId)?.origin == RatIdentityRegistry.Homebred;
        }
        internal void ObservationFailed(Exception ex) { Warn("breeding", "Fish breeding observation unavailable: " + ex.Message); }
        internal void Reload() { ClearContext(); Scan(); }
        private void ClearContext()
        {
            _breeding.Clear();
            _pending.Clear();
            _nightDay = -1;
            _store = null;
            _registry = null;
            _files = null;
            _runId = null;
            _blocked = false;
            _warnings.Clear();
            _ambiguous.Clear();
        }

        private bool EnsureContext()
        {
            if (!_active || !PlayerStore.HasInstance || PlayerStore.Instance == null || StoreStation.Instance == null)
                return false;
            PlayerStore store = PlayerStore.Instance;
            if (store.saveSlotId < 0 || String.IsNullOrEmpty(store.runID)) return false;
            if (!ReferenceEquals(_store, store) || _slot != store.saveSlotId || _runId != store.runID)
            {
                ClearContext();
                _store = store;
                _slot = store.saveSlotId;
                _runId = store.runID;
                try
                {
                    _files = new FishIdentityFileStore(ModHelper.GetModFolder(RatIdentityService.ModId), _slot, _runId);
                    _registry = new FishIdentityRegistry(_files.LoadOrCreate());
                }
                catch (Exception ex)
                {
                    _blocked = true;
                    Warn("storage", "Fish identity storage unavailable: " + ex.Message);
                }
            }
            return !_blocked && _registry != null;
        }

        internal static bool IsFish(GameItem item)
        {
            return item != null && (Enabled(item, "FISH_ITEM_TAG") ||
                (Enabled(item, "FISH_GROUP_TAG") && (Enabled(item, "FISH_ROE_TAG") || Enabled(item, "FISH_FRY_TAG"))));
        }

        internal FishIdentityRecord Get(GameItem item)
        {
            Scan();
            return _breeding.IsCycling || _blocked || _registry == null || _ambiguous.Contains(item.uniqueId) ? null : _registry.Find(item.uniqueId);
        }

        internal FishIdentityData CopyData()
        {
            Scan();
            if (_breeding.IsCycling || _blocked || _registry == null || _ambiguous.Count > 0) return null;
            var copy = new FishIdentityData { slot = _slot, runId = _runId };
            foreach (FishIdentityRecord record in _registry.Data.fish)
                copy.fish.Add(new FishIdentityRecord { uid = record.uid, name = record.name, origin = record.origin,
                    speciesTag = record.speciesTag, sex = record.sex, kind = record.kind, batchCount = record.batchCount,
                    birthDay = record.birthDay, birthDayEstimated = record.birthDayEstimated,
                    birthDayUncertain = record.birthDayUncertain, firstSeenDay = record.firstSeenDay });
            return copy;
        }

        internal void Scan()
        {
            try
            {
                if (_breeding.IsCycling || !EnsureContext()) return;
                var seen = new Dictionary<int, GameItem>();
                var fish = new List<GameItem>();
                _ambiguous.Clear();
                foreach (GameItem item in _store.FindAllItem(false))
                {
                    if (item != null && Enabled(item, MachineRAS.RAS_TAG) && Enabled(item, "IS_OWNED_TAG"))
                        _breeding.Wrap(item);
                    if (!IsFish(item)) continue;
                    if (item.uniqueId <= 0)
                    {
                        Assign(item, RawTag(item, "BOUGHT_PRICE_TAG") != null ? RatIdentityRegistry.Purchased : RatIdentityRegistry.Unknown, Day);
                        continue;
                    }
                    GameItem other;
                    if (seen.TryGetValue(item.uniqueId, out other))
                    {
                        if (!ReferenceEquals(item, other)) _ambiguous.Add(item.uniqueId);
                    }
                    else { seen.Add(item.uniqueId, item); fish.Add(item); }
                }
                fish.Sort((a, b) => a.uniqueId.CompareTo(b.uniqueId));
                foreach (GameItem item in fish)
                {
                    if (_ambiguous.Contains(item.uniqueId) || _registry.Find(item.uniqueId) != null) continue;
                    Assign(item, RawTag(item, "BOUGHT_PRICE_TAG") != null ? RatIdentityRegistry.Purchased : RatIdentityRegistry.Unknown, Day);
                    if (_blocked) break;
                }
            }
            catch (Exception ex) { Warn("scan", "Could not refresh fish identities: " + ex.Message); }
        }

        internal void Assign(GameItem item, string origin, int day)
        {
            if (_blocked || _registry == null || item == null || _ambiguous.Contains(item.uniqueId)) return;
            if (_registry.Find(item.uniqueId) != null) return;
            try
            {
                Observation observation;
                if (!_pending.TryGetValue(item, out observation))
                {
                    string kind = Enabled(item, "FISH_GROUP_TAG") ?
                        (Enabled(item, "FISH_ROE_TAG") ? "roe" : "fry") : "individual";
                    TagState age = RawTag(item, "FISH_AGE_TAG");
                    observation = new Observation { Species = RawTag(item, "FISH_SPECIES_TAG")?.GetString(),
                        Sex = RawTag(item, "FISH_SEX_TAG")?.GetString(), Kind = kind,
                        Count = kind == "individual" ? 1 : RawTag(item, "FISH_GROUP_COUNT_TAG")?.valueInt ?? 0,
                        Day = day, Age = age != null && age.valueEnabled ? (int?)age.valueInt : null, Origin = origin };
                    _pending.Add(item, observation);
                }
                if (item.uniqueId <= 0) return;
                _registry.Assign(item.uniqueId, observation.Species, observation.Sex, observation.Kind,
                    observation.Count, observation.Day, observation.Age, observation.Origin);
            }
            catch (Exception ex) { Warn("fish:" + item.uniqueId, "Could not assign fish UID " + item.uniqueId + ": " + ex.Message); return; }
            try { _files.Save(_registry.Data); _pending.Remove(item); }
            catch (Exception ex)
            {
                _blocked = true;
                _registry = null;
                Warn("storage", "Fish identity storage unavailable: " + ex.Message);
            }
        }

        internal static TagState RawTag(GameItem item, string name)
        {
            TagState value;
            return item.state != null && item.state.dict.TryGetValue(name, out value) ? value : null;
        }
        private static bool Enabled(GameItem item, string name)
        {
            TagState value;
            if (item.modifiedState != null && item.modifiedState.dict.TryGetValue(name, out value))
                return value != null && value.valueEnabled;
            return RawTag(item, name)?.valueEnabled == true;
        }
        private void Warn(string key, string message) { if (_warnings.Add(key)) _log.Warning(message); }
    }
}
