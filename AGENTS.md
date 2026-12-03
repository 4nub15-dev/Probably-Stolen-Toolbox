# AGENTS.md

## Purpose and authority

These instructions govern work in Probably-Stolen-Toolbox. The user's current request defines the authorized scope. Record the user's actual decisions; do not turn assistant-suggested precautions into project rules or blockers without explicit user approval. Distinguish actual external requirements from project preferences, and identify concrete concerns separately if they arise. A proposal, roadmap entry, prior conversation, issue, or test result does not by itself authorize implementation, publication, or changes to another project.

Treat CFF as the private research, development, evidence, and release archive. Treat this GitHub repository as the version-controlled home for the specific community tools and mods the user has approved for inclusion. Do not assume that a CFF artifact is ready to import or publish.

## Approved project scope

Only the following projects are approved for inclusion in this repository:

Webtools:
- Appraisal Workbench
- PS Wine Tool
- PS Ranching Tool
- PS Aquaponics
- PS Machine Stat Calculator

Game mods:
- PS Inventory Data Exporter (PSIDE)
- PS Livestock Identifier (PSLI)

This is an explicit allowlist, not an instruction to import or release everything immediately. Do not add, import, list in navigation, or publish any other project without the user's explicit approval. Keep each approved project's import and release subject to the established review and authorization process.

## Working roles and step-by-step execution

- Make the required execution mode unmistakable at the start of each step: STAY IN GPT (NO CODEX NEEDED), or SWITCH TO CODEX (CODEX REQUIRED). If Codex is needed, give it a small self-contained task, exact scope, expected output, verification and stopping point.
- Normal GPT handles CFF/source research, feature planning, documentation, source review, and available verification; use its connected GitHub tools for suitable small repository operations. Codex handles specifically authorized local or repository code edits and CLI operations that GPT cannot perform. The user handles actual in-game and Windows-specific validation when needed.
- Complete and report only the current approved step. Do not start the next step, perform unrelated searches, or spend Codex credits on repeated builds, broad research or tests outside the requested scope. Run necessary checks once when authorized and report blockers instead of improvising around them.
- For local mod edits, work inside the identified existing project folder, preserve the previous working release, and create the requested numbered source candidate there. Do not assume GPT can access Codex's local filesystem. Codex must not upload to CFF, publish, merge, or deploy unless the user specifically assigns that action.

## Before changing files

- Inspect the current branch, working tree (when accessible), relevant source, README, and changelog before editing. For a project with a CFF record, consult its current handoff and the relevant project evidence before asserting status or behavior. If CFF or another required source is inaccessible, identify the exact missing evidence and ask the user or GPT to supply it. Do not guess, substitute stale summaries, or pretend that an inaccessible source was inspected. Continue only with independent work that does not rely on that missing evidence.
- State the exact files and outcome in scope. Make the smallest change that fulfills the request. Preserve existing behavior and unrelated work. Do not add features, dependencies, broad refactors, folders, or projects without authorization.
- Keep stages distinct: idea, research, planned change, source candidate, built artifact, automated or browser-checked artifact, user-tested artifact, and published release. Report only the stage supported by evidence.
- Never claim access to or validation on the user's computer, game, or installed mods unless the user supplies the relevant results.

## Development and version control

- Keep changes reviewable and focused. Use a topic branch and pull request for substantive changes when the repository workflow supports it. Do not overwrite or force-push shared history.
- Preserve prior working versions and source evidence. Use clear, incremental version numbers for versioned tools and mods. Do not replace a released artifact until its successor has been reviewed and verified.
- Keep generated builds and install payloads separate from source. Do not install, deploy, or distribute anything to the user's system without a specific request.
- When importing a project, establish its exact current source lineage, artifact version and intended destination first. If the version or contents disagree between CFF, a local install, and GitHub, document and reconcile the discrepancy; never silently reuse a version number or treat an unverified source candidate as a stable release.
- For approved GitHub-hosted projects, use the reviewed Git commit as the canonical source for subsequent repository development, while CFF retains private research, source/release archives and validation records. Before starting a change, establish the intended branch, commit and project version; synchronize the local checkout safely and preserve any uncommitted user work. Local candidates and CFF-only revisions are not automatically the canonical GitHub source. Reconcile divergent changes explicitly; never blindly overwrite a newer copy or edit multiple independent copies in parallel. For an approved release, record the matching commit, project version and artifact checksum where practical, and verify the corresponding GitHub and CFF artifacts. If a mirror cannot be updated, report it as pending rather than claim synchronization.

## Research, mechanics and interface fidelity

- Use original inspected game code and data for game mechanics. Distinguish directly verified game formulas, observed exports, third-party guidance, inferred behavior and unknowns. Record game version, source and sample or test conditions. Do not fabricate fields, coefficients, identities, or outcomes.
- Keep interface language and sizing consistent with the existing tool; avoid unsolicited modes, controls or redesigns. Use authentic Probably Stolen artwork and sprites where appropriate in development and distribution of the Toolbox; do not substitute invented artwork without reason. The Toolbox is a free, unofficial, non-commercial community resource intended to complement the game, not compete with it. Original game artwork remains the property of its respective rights holders. Do not claim ownership or official endorsement. The use of authentic game artwork is an approved project design choice, not a separate approval gate.
- Preserve existing standalone/offline HTML functionality alongside hosted versions, backwards-compatible save and export imports, and existing user settings and presets wherever possible. Shared navigation or hosting must not make a working offline tool require a network connection. Do not silently break file formats, storage keys or saved presets; any necessary incompatible change requires an approved migration and clearly documented limitations. Test affected offline and hosted behavior and representative old and new import formats when feasible.

## Testing and verification

- Choose checks that match the change and the available environment. Run relevant existing checks when implementation work is authorized. Do not create tests that merely mirror the code.
- Report exactly what was checked and its result. Distinguish source review, static checks, unit or synthetic tests, browser checks, successful compilation, and real in-game or user validation.
- A passing test harness, build, copied file, or ZIP does not prove live game correctness. Identify untested game-only or Windows-only behavior and any material uncertainty.

## Documentation and changelogs

- Keep a concise README and a maintained CHANGELOG with each released tool or mod. Update them when an authorized change affects user behavior, installation, compatibility, limitations, or release status.
- Record research findings with the inspected source, method, game or tool version, and level of evidence. Record future ideas as proposals, not completed behavior.
- For authorized CFF documentation work, route verified research to 03 Verified Game Research, new ideas and their status to 02 Feature Lists and Future Roadmap, real development changes to 04 Consolidated Project READMEs and the project's README/CHANGELOG, and meaningful changes in versions, test results, blockers, procedures or next steps to 01 Current Development Handoff. Keep one canonical current reference and preserve superseded records as history. Do not create redundant dated notes for routine reads.
- Release notes must describe the artifact that was actually verified. Do not imply that documentation, source, binaries, or gameplay validation exist when they do not.

## CFF and GitHub responsibilities

- CFF remains the source archive and research record. GitHub is the reviewed, version-controlled distribution source for approved toolbox projects. Keep links and version identities consistent across both.
- Do not modify, move, rename, archive, upload, or delete CFF files unless the user explicitly authorizes that CFF work. Do not publish or make a repository public without explicit authorization.
- Do not create a GitHub release, tag, workflow, Pages site, package, or public announcement unless the user explicitly authorizes that release action.
- Before pushing or merging into a branch or path used by GitHub Pages or another deployment workflow, check the actual deployment configuration and triggers. Treat any change that would automatically publish or deploy as a release action requiring explicit user approval, even if described as only a merge, commit, or documentation edit. Keep unapproved changes in non-deploying branches or drafts. If the deployment behavior cannot be established, stop before the potentially publishing action and report the uncertainty. Verify the deployed version and stable public URL only after an authorized deployment.
- Preserve stable CFF Latest file IDs by updating their contents in place only as part of an authorized, verified CFF release. Keep superseded numbered releases in their designated archive.
- When transferring an artifact, verify its project, version, contents, source lineage, documentation, and validation status first. A source-only package is not an install-ready build. Preserve stable release URLs, verify the actual uploaded version, and record the matching Git commit or tag in the private release record when applicable. Do not automatically synchronize all of CFF to GitHub.
- Treat every GitHub commit and its history as potentially public, even while the repository is private. Do not commit private CFF URLs or IDs, personal game saves/exports, user-specific identifiers, credentials, local absolute paths, proprietary game assemblies, or third-party code without compatible rights. Authentic Probably Stolen artwork used in the approved community tools is not subject to a separate project artwork approval requirement. Inspect tracked files, candidate packages and history before approving a public release or changing visibility. Keep private research in CFF; never use public issue descriptions, logs or release assets as private storage.
- Keep webtool save files, exports, imported data and user presets on the user's device. Process these locally in the browser by default, with no upload to a backend, third-party service, analytics, telemetry or remote logging. Hosting a static webtool must not turn local file selection into a data transfer. Any exception requires explicit user approval of the data, destination, purpose and behavior. Use sanitized or synthetic fixtures for public tests and examples.

## Safety and release control

- Never edit, patch, set ModData in, reserialize, or force-save a native Probably Stolen `.es3` save. Never overwrite native UID or runtime game object tags. Keep mod registries and derived exports outside native saves, following the current CFF project-specific safety record.
- For PSLI, preserve separate rat/fish registries under the installed mod subtree, partitioned by GameSlot#/Run-<runId>/, with rat-identities.json, fish-identities.json and Saves. Enriched snapshots are derived read-only copies, not modified native saves. Require slot, run and unambiguous positive native uniqueId for identity joins; saved uuid and custom labels are not stable identity keys. Display Unknown/ambiguous rather than guessing.
- Preserve existing mod-owned data when upgrading. Keep source, tests, build scripts, bin/obj and Unity/game assembly references outside the live Mods folder. Maintain existing MOVE CONTENTS TO MOD FOLDER staging conventions with only the intended install payload.
- Do not change game files, installed mods, user data, credentials, repository visibility, or account settings unless the user explicitly requests that exact action.
- Do not release prematurely. Before any release, provide a concrete reviewable artifact and its verification status. Release only after explicit user authorization for the release.
- If instructions conflict, follow the user's latest explicit direction for the task, while preserving these safety boundaries unless the user explicitly changes them.
