# AGENTS.md

## Purpose and authority

These instructions govern work in Probably-Stolen-Toolbox. The user's current request defines the authorized scope. A proposal, roadmap entry, prior conversation, issue, or test result does not by itself authorize implementation, publication, or changes to another project.

Treat CFF as the private research, development, evidence, and release archive. Treat this GitHub repository as the version-controlled home for the specific community tools and mods the user has approved for inclusion. Do not assume that a CFF artifact is ready to import or publish.

## Before changing files

- Inspect the current branch, working tree, relevant source, README, and changelog before editing. For a project with a CFF record, consult its current handoff and the relevant project evidence before asserting status or behavior.
- State the exact files and outcome in scope. Make the smallest change that fulfills the request. Preserve existing behavior and unrelated work. Do not add features, dependencies, broad refactors, folders, or projects without authorization.
- Keep stages distinct: idea, research, planned change, source candidate, built artifact, automated or browser-checked artifact, user-tested artifact, and published release. Report only the stage supported by evidence.
- Never claim access to or validation on the user's computer, game, or installed mods unless the user supplies the relevant results.

## Development and version control

- Keep changes reviewable and focused. Use a topic branch and pull request for substantive changes when the repository workflow supports it. Do not overwrite or force-push shared history.
- Preserve prior working versions and source evidence. Use clear, incremental version numbers for versioned tools and mods. Do not replace a released artifact until its successor has been reviewed and verified.
- Keep generated builds and install payloads separate from source. Do not install, deploy, or distribute anything to the user's system without a specific request.
- Do not import tools or projects, restructure the repository, or begin step 3 or later work as part of establishing these instructions.

## Testing and verification

- Choose checks that match the change and the available environment. Run relevant existing checks when implementation work is authorized. Do not create tests that merely mirror the code.
- Report exactly what was checked and its result. Distinguish source review, static checks, unit or synthetic tests, browser checks, successful compilation, and real in-game or user validation.
- A passing test harness, build, copied file, or ZIP does not prove live game correctness. Identify untested game-only or Windows-only behavior and any material uncertainty.

## Documentation and changelogs

- Keep a concise README and a maintained CHANGELOG with each released tool or mod. Update them when an authorized change affects user behavior, installation, compatibility, limitations, or release status.
- Record research findings with the inspected source, method, game or tool version, and level of evidence. Record future ideas as proposals, not completed behavior.
- Update relevant CFF handoff or research records when an authorized change materially affects current status, evidence, procedures, or next steps. Keep one canonical current reference and preserve superseded records as history. Do not create redundant dated notes for routine reads.
- Release notes must describe the artifact that was actually verified. Do not imply that documentation, source, binaries, or gameplay validation exist when they do not.

## CFF and GitHub responsibilities

- CFF remains the source archive and research record. GitHub is the reviewed, version-controlled distribution source for approved toolbox projects. Keep links and version identities consistent across both.
- Do not modify, move, rename, archive, upload, or delete CFF files unless the user explicitly authorizes that CFF work. Do not publish or make a repository public without explicit authorization.
- Do not create a GitHub release, tag, workflow, Pages site, package, or public announcement unless the user explicitly authorizes that release action.
- Preserve stable CFF Latest file IDs by updating their contents in place only as part of an authorized, verified CFF release. Keep superseded numbered releases in their designated archive.
- When transferring an artifact, verify its project, version, contents, source lineage, documentation, and validation status first. A source-only package is not an install-ready build.

## Safety and release control

- Never edit, patch, reserialize, or force-save a native Probably Stolen `.es3` save. Keep mod registries and derived exports outside native saves, following the current CFF project-specific safety record.
- Do not change game files, installed mods, user data, credentials, repository visibility, or account settings unless the user explicitly requests that exact action.
- Do not release prematurely. Before any release, provide a concrete reviewable artifact and its verification status. Release only after explicit user authorization for the release.
- If instructions conflict, follow the user's latest explicit direction for the task, while preserving these safety boundaries unless the user explicitly changes them.
