> Historical release note; not current installation instructions. See README.md for v0.4.0.

# PS Livestock Identifier v0.2.7

Unreleased source. Builds and tests have not been run.

- Corrected canonical species IDs to FISH_TILAPIA, FISH_GUTTER_TILAPIA,
  FISH_GRAFT_TILAPIA, FISH_EEL, FISH_ELECTRIC_EEL, and FISH_STURGEON.
- Replaced access to the private species/sex backing field with GetString().
- Added a MachineRAS nightly callback observer for bred roe and fully observed
  homebred batch transitions. New native UIDs always receive fresh names.
- Retained first observation metadata while waiting for native UID assignment.
- Kept independent per-slot/per-run fish persistence and additive enriched JSON.
- Added fish API definitions to the existing test doubles for source compatibility.

Assembly inspection used the installed Assembly-CSharp.dll in
S:/SteamLibrary/steamapps/common/Probably Stolen/Probably Stolen_Data/Managed.
Relevant owning methods are FishSpecies static initialization,
MachineRAS.CreateRAS/GetTankGrid, AquacultureHelper.TickTank/TryBreed/HatchRoe/
GrowFry/AgeOneDay, and TagState.GetString. The original game callback runs once
and retains its normal exception behavior. Observer failures are caught separately.
