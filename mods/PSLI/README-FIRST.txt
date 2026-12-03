PS Livestock Identifier v0.4.0, source-only clean rebrand

The project, namespace, assembly, staging folder, and installed folder are
PSLivestockIdentifier and PS_Livestock_Identifier as appropriate. The mod ID is
ps_livestock_identifier. Enriched copies use psli and the schema
ps_livestock_identifier/enriched-save/1.

Rat and fish registry filenames, schema 1, naming rules, tooltips, and slot/run/UID
matching retain their behavior. Registries belong to this installation subtree.
Legacy registry-folder imports and legacy modData migration are removed.
The installer stops if Mods/PS_Rat_Identifier_Tooltip exists. Back up and move the old test
installation outside Mods before deploying the new identifier. See README.md
for manual registry preservation; do not delete old identity data.

This source package includes the staging manifest and build scripts. Compilation,
tests, installation, and checksum generation are pending. No compiled binaries
or game assemblies are included. Earlier release notes describe historical work.
