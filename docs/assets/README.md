# Shared Toolbox navigation

Load the classic deferred script from the local assets directory and insert the `ps-toolbox-nav` element with its page attribute (home, appraisal, ranching, aquaponics, wine, machines, mods). Example for an individual webtool:

```html
<ps-toolbox-nav page="appraisal"></ps-toolbox-nav>
<script src="../assets/toolbox-nav.js" defer></script>
```

The component uses local PNG files, resolves routes relative to its own script, isolates styles in a shadow root and makes unimported destinations inactive. The route table is the single source of navigation availability. It has no third-party dependencies or automatic remote calls. A standalone calculator must remain functional if the separate navigation script and images are absent.

## Icon sources

| Icon | Source |
|---|---|
| Home | 4nub's supplied Wolfy logo, resized to 64px and optimized for the header |
| Appraisal | Original magnifier sprite |
| Ranching | Original animal_cage sprite |
| Aquaponics | Original ras_full sprite |
| Wine | Master Vintage finished bottle artwork used by PS Wine Tool v0.3.2 |
| Machines | Original purifier sprite (Items/items_tool2) |
| Mods | Original module_red_2 sprite |

Probably Stolen artwork belongs to its respective rights holders. The Toolbox uses authentic artwork to support a free, unofficial, non-commercial community resource. No ownership of the game's artwork or official endorsement is claimed.

## Verification

The shared script passed syntax validation; a local offline browser harness with a synthetic script URL and embedded copies of the same icons checked all seven images, active state, disabled destinations, relative link resolution and mobile navigation width. Direct local navigation was blocked in the test environment. No live website or tool integration has been performed yet.
