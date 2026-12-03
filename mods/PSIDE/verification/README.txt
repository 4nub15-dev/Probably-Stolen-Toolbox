Optional development verification sources, outside installed Mods.
Requires .NET 8 and compatible game managed references.
From the source-kit project folder:
  dotnet run --project verification/Verification.csproj -c Release -p:PS_GAME_DIR="<game root>"
This initializes synthetic objects without running game constructors or a Unity scene.
It does not validate the game UI, native JsonUtility decoder, mod loader or installer.
Compiler-only Unity references may need a local harness adapter; they are not distributed.
Historical verification evidence remains in the private project archive. The tests here are source only; see the current README for status.
Only src/ is compiled into the mod DLL.

The v0.1.11 suite adds 34 checks of the production shortcut path, including
left/right Control, blocked text entry, focus/capture suppression, no replay
after a blocked press, no repeated held-key export and custom base-key handling.
StoreUIManager.IsAnyTyping is the runtime focus guard. Its native Unity input
and focus behaviour requires the short in-game check in the release notes.

V0.1.12: PsliBridgeTests.Run and ShortcutTests.Run both execute after the
retained raw graph tests. Compile the combined source against game 0.46D.
The identity test may write verification/results/fixture-names.json; create
verification/results before running if it does not already exist.

V0.1.15 adds ExportNoticeTests.Run: exact path and collision suffix, five-second expiry, replacement, warning and failure states. The included suite needs the game assemblies and .NET 8. Actual overlay layout and Unity input require in-game verification.
