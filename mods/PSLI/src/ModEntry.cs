using System;
using System.Collections.Generic;
using UnityEngine;

namespace PSLivestockIdentifier
{
    /// <summary>
    /// Adds permanent rat labels and UIDs; preserves existing cage tooltip behavior.
    /// In Probably Stolen, SaveItemNode.uuid is a serialization-local ID, while
    /// GameItem.uniqueId is the persistent identity of the living item.
    /// </summary>
    public sealed class ModEntry : IMod
    {
        private ModLog _log;
        private RatIdentityService _identities;
        private FishIdentityService _fish;
        private EnrichedSaveObserverV025 _saveCopies;
        private ConfigEntry<bool> _showCageUid;
        private PlayerStore _indexedStore;
        private readonly string[] _indexedJson = new string[11];
        private readonly Dictionary<int, long> _savedCageIdByUniqueId =
            new Dictionary<int, long>();

        public void Init(ModManifest manifest)
        {
            _log = new ModLog(manifest);
            _identities = new RatIdentityService(_log);
            _fish = new FishIdentityService(_log);
            _saveCopies = new EnrichedSaveObserverV025(_log, _identities, _fish);
            // The built-in mod configuration UI adds a gear button to this mod's
            // entry in the Mods menu. The saved default is OFF.
            ModConfig config = ModHelper.GetConfig(manifest.ID);
            _showCageUid = config.Define(
                "show_cage_uid", false, "Cage Tooltip", () => "Show cage UID",
                tooltip: () => "Also display the persistent cage UID used by telemetry exports.");
            _log.Log("Ready. Permanent rat names with grey UIDs; cage UID remains optional.");
        }

        public void OnEnable()
        {
            ModHook.OnCreateTooltipLate += OnCreateTooltip;
            ModHook.OnGameLoadedLate += OnGameLoaded;
            _identities.Enable();
            _fish.Enable();
            _saveCopies.Enable();
        }

        public void OnDisable()
        {
            ModHook.OnCreateTooltipLate -= OnCreateTooltip;
            ModHook.OnGameLoadedLate -= OnGameLoaded;
            _saveCopies.Disable();
            _fish.Disable();
            _identities.Disable();
            ResetIndex();
        }

        private void OnGameLoaded()
        {
            // Do not retain a previous save's mapping after switching slots.
            ResetIndex();
            _identities.Reload();
            _fish.Reload();
            _saveCopies.OnGameLoaded();
        }

        private void ResetIndex()
        {
            _indexedStore = null;
            Array.Clear(_indexedJson, 0, _indexedJson.Length);
            _savedCageIdByUniqueId.Clear();
        }

        private void OnCreateTooltip(RichTextBuilder tooltip, GameItem item)
        {
            if (tooltip == null || item == null)
                return;

            bool isRat = item.identifier == "rat";
            bool isCage = item.identifier == "animal_cage";
            bool isFish = FishIdentityService.IsFish(item);
            if (!isRat && !isCage && !isFish)
                return;

            // Prefer the saved Cage # used by PS Ranching Tool. The persistent
            // UID is supplementary and OFF by default in the mod's settings.
            if (isCage)
            {
                // Initialize for the path where no store/snapshot is available.
                long savedCageId = 0;
                bool foundSavedCage = false;
                if (PlayerStore.HasInstance)
                {
                    PlayerStore store = PlayerStore.Instance;
                    if (store != null)
                    {
                        RefreshIndexIfChanged(store);
                        foundSavedCage = _savedCageIdByUniqueId.TryGetValue(item.uniqueId, out savedCageId);
                    }
                }

                if (foundSavedCage)
                    tooltip.AddLine("Cage #" + savedCageId);
                else
                    tooltip.AddLine("Cage # unavailable (not saved)");

                if (_showCageUid != null && _showCageUid.Value)
                    tooltip.AddLine("Cage UID: " + item.uniqueId);
                return;
            }

            if (isFish)
            {
                FishIdentityRecord fish = _fish.Get(item);
                if (fish != null) tooltip.AddLine(fish.name);
                tooltip.AddLine(item.uniqueId > 0 ? "UID: " + item.uniqueId : "UID: unavailable", color: RenderHandler.ColorPalette.Gray);
                return;
            }

            RatIdentityRecord identity = _identities.Get(item);
            if (identity != null)
                tooltip.AddLine(identity.name);
            tooltip.AddLine(item.uniqueId > 0 ? "UID: " + item.uniqueId : "UID: unavailable", color: RenderHandler.ColorPalette.Gray);
        }

        private void RefreshIndexIfChanged(PlayerStore store)
        {
            // Exactly the eleven inventory JSON strings produced by SaveGame().
            // Each has its own local UUID sequence; uniqueId is global, so it is
            // safe to combine them into one uniqueId -> saved UUID lookup.
            string[] sources =
            {
                store.mainInvJSON,
                store.backInvJSON,
                store.hiddenInvJSON,
                store.showcaseInvJSON,
                store.soldInvJSON,
                store.hirelingInvJSON,
                store.vendingMachineInvJSON,
                store.vendingFountainInvJSON,
                store.trashcanInvJSON,
                store.docInvJSON,
                store.cassettePlayerInvJSON
            };

            bool changed = !ReferenceEquals(_indexedStore, store);
            if (!changed)
            {
                for (int i = 0; i < sources.Length; ++i)
                {
                    if (!String.Equals(_indexedJson[i], sources[i], StringComparison.Ordinal))
                    {
                        changed = true;
                        break;
                    }
                }
            }
            if (!changed)
                return;

            _savedCageIdByUniqueId.Clear();
            _indexedStore = store;
            for (int i = 0; i < sources.Length; ++i)
            {
                _indexedJson[i] = sources[i];
                ReadSavedIds(sources[i], i);
            }
            _log.Log("Indexed " + _savedCageIdByUniqueId.Count + " cage IDs from the latest in-memory save snapshot.");
        }

        private void ReadSavedIds(string json, int sourceIndex)
        {
            if (String.IsNullOrWhiteSpace(json))
                return;

            try
            {
                // The game uses Unity's JsonUtility and this exact SaveState
                // format to encode/decode its inventory save data.
                SaveState state = JsonUtility.FromJson<SaveState>(json);
                if (state == null || state.saveItems == null)
                    return;

                foreach (SaveItemNode node in state.saveItems)
                {
                    if (node == null || node.uniqueId <= 0)
                        continue;

                    if (node.identifier == "animal_cage")
                        _savedCageIdByUniqueId[node.uniqueId] = node.uuid;
                }
            }
            catch (Exception e)
            {
                _log.Warning("Could not read saved inventory " + sourceIndex + ": " + e.Message);
            }
        }
    }
}
