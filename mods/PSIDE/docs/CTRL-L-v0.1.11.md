# PSIDE v0.1.11: Ctrl + L and typing protection

2026-11-06, America/Regina. Approved scope: change the export shortcut to Ctrl + L and block export while typing.

## Behaviour

- Hold either Ctrl key, then press L. One new key-down produces one manual snapshot.
- Plain L, Shift + L and Alt + L do not export. Extra Shift/Alt modifiers are excluded, including an AltGr-style Ctrl + right Alt combination.
- Game text-entry focus, the focused console, active keybind capture and an unfocused application block the shortcut.
- A blocked keypress is not queued for later. Leaving a text field with L held does not export. Release and press the base key again after returning to normal gameplay.
- Existing custom base-key settings remain intact, but Ctrl is required with that key too. Default and unconfigured installations use Ctrl + L.
- The native keybind picker still stores a single base key. Its row is labelled `PSIDE export snapshot (hold Ctrl + selected key)`; logs also state the full chord. Select the base key only when rebinding.

The runtime driver still requires a loaded game and prevents reentrant capture. Typing-guard errors suppress export. Export remains manual, with the existing collision-safe timestamped JSON filenames and configured/default `GameSlot#/Saves` destination.

## Source evidence

The supplied game assembly exposes public `StoreUIManager.IsAnyTyping()`. Its implementation checks the game's explicit typing state, focused QuantumConsole input and the selected TextMeshPro or legacy InputField. The game's label-renaming UI also enters the explicit typing state. The exporter calls this helper directly, without adding UI dependencies, querying hidden Unity state or changing focus.

The existing `KeyBindHelper.SuppressHotkeys` covers keybind capture and its completion frame. It does not itself cover ordinary text entry, which explains why it was insufficient for the previous L-only trigger. Both checks are now used.

## Scope and approval correction

This release is based on the verified v0.1.9 source, with only the shortcut, its settings label, version metadata, tests and documentation changed. The raw schema stays `ps_inventory_data_exporter/0.4-raw` and capture output semantics are unchanged.

The separate v0.1.10 naming-export work was built after a feasibility question without implementation approval. It is retained as an unapproved draft and is excluded here. This release does not read PSLI's registry or export its permanent-name metadata. That feature remains separate discussion pending approval. Nothing is added to or changed in vanilla saves.

## Build and checks

Production compiled against the supplied 0.46D game assembly and Unity reference modules, targeting netstandard2.1: **0 warnings, 0 errors**.

**63 managed checks passed:** 29 retained raw-capture/serialization/file checks plus 34 shortcut checks. The shortcut harness exercises the same production Poll path with simulated key/focus values. It covers both Ctrl keys, held keys, text focus, leaving text focus, capture suppression, application focus, guard exceptions, extra modifiers, invalid base keys and custom base keys.

Managed raw-capture checks use actual game data classes initialized as synthetic fixtures. The prior documented test-host-compatible Unity reference copies are used only in test output, not the production package or supplied game assembly. No Unity scene/native input, game loader or Windows installer ran in this environment. The native focus helper was inspected and production linkage compiled, but its actual focus behaviour still needs the in-game check below.

Only the mod DLL and manifest are staged under `MOVE CONTENTS TO MOD FOLDER/Mods/ps_inventory_data_exporter`. Source, tests, build files, dependencies and compiler output remain outside installed Mods. Existing `files` and `reflection-external` declarations, Steam discovery, manual fallback, automatic installation and -StageOnly workflow are retained. Existing exports/settings are preserved.

## Install and check

1. Close Probably Stolen, extract the source kit outside Mods, and run BUILD.cmd as usual.
2. Load a save. Press L normally: no export should occur.
3. Hold left Ctrl and press L: one export should occur. Repeat with right Ctrl if desired.
4. Open a rat/cage rename field or another text input and type names containing L. No export should occur. Ctrl + L should also stay blocked in that field.
5. Return to gameplay, release the keys, and press Ctrl + L again. Export should resume normally.

If a custom base key was previously selected, use Ctrl plus that key or rebind the base key to L. This build is not installed on the user's computer by delivery; BUILD.cmd performs installation locally when run.
