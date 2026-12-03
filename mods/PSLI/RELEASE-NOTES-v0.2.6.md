> Historical release note; not current installation instructions. See README.md for v0.4.0.

# PS Livestock Identifier v0.2.6: compile correction

**Based on:** v0.2.5 source candidate, itself based on the supplied v0.2.4 Codex kit.
**Status:** source candidate. Build and in-game operation unverified here.

## Fix

The first v0.2.5 build failed with exactly two CS0234 compiler errors in `EnrichedSaveObserverV025.cs`, lines 259 and 262. The game's `Directory` namespace shadows the framework `Directory` type. Both references are now fully qualified as `System.IO.Directory.Exists` and `System.IO.Directory.EnumerateFiles`. No further production logic changes were made.

All current version declarations, installer output and test expectation were updated to v0.2.6. There is no prebuilt DLL in this source kit.

## Intended operation (unchanged)

- On game load, create a read-only enriched JSON export of the exact selected save, including a history save.
- After a subsequent completed native slot save, create a new matching enriched JSON export independently of verbose console logging.
- Preserve the existing DataContract rat identity serialization and `psli` JSON schema; skip copies with identical source content and identity registry.
- Never write to the native `.es3` file or game save data; use the mod's `GameSlot#/Run-*/Saves/` directory.

## Historical Windows validation plan

1. Close Probably Stolen and extract outside Mods.
2. Run `BUILD.cmd`. Confirm **0 build errors**, then confirm mod version 0.2.6 in game.
3. Load a morning history save and check for the corresponding enriched JSON copy.
4. Advance a day and check for a second JSON copy after the native save completes.
5. Verify the originals are untouched and the existing names remain stable.

**Note:** The two failed v0.2.5 references were audited and corrected. No working .NET compiler or running game was available in the packaging environment, so successful compilation and in-game behavior must not be asserted.
