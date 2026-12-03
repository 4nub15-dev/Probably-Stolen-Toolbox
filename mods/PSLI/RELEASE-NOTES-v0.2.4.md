> Historical release note; not current installation instructions. See README.md for v0.4.0.

# PS Livestock Identifier v0.2.4
November 7, 2026

The tooltip now serializes schema-1 identity records explicitly for external registries and enriched save copies. Before committing a registry, the writer rereads the temporary file and checks every record against memory. Incomplete files remain available for recovery and are rejected on load. Keep originals and recover known assignments before replacing incomplete registries.

The production build targets Probably Stolen 0.46D. Managed identity and enriched-copy tests cover persistence, reloading, malformed registries, and name reservations. Full runtime confirmation requires two exports across a Slot 4 reload.
