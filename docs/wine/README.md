# PS Wine Tool v0.3.2

A read-only wine batch planner and saved cellar for Probably Stolen.

## Use

Open `index.html`. The batch planner estimates wine score, quality, fermentation cycles, selling value and profit using the chosen berries, yeast, water grade, ingredient costs and aging. Recipe presets and the illustrated ingredient guide are included.

The saved cellar accepts native saves, legacy enriched saves and compatible PSIDE JSON with schema `ps_inventory_data_exporter/0.4-raw`. It displays bottles, fermentation state, score, age and winemaking supplies. Select the saved cellar tab to import a file. Imports are processed locally; no game save is modified or uploaded. The illustrative example cellar is synthetic.

The shared Toolbox navigation is optional. Without its separate assets the original standalone interface works.

## Verification

The standalone numbered and Latest HTML have identical SHA-256: 7b6837e7536b82f6ecec6923bd4cec6e8efbda6f47d1d8b070bf506bd270865c. Integration adds only optional navigation; removing those additions restores the original bytes. Integrated HTML SHA-256: 0031e22b733a4906112049e49cea6c218f3949bb3e6123487aeae68b3cec9b47.

Local Chromium harness checks confirmed all five recipe presets, the illustrative cellar and native/PSIDE imports have identical outputs before and after integration. The paired real captures each produced 17 bottle and 36 supply rows. Navigation active state, route resolution, homepage card, 390px planner layout and missing-script fallback passed. No JavaScript errors or unexpected requests were observed. Input hashes remained unchanged. Direct browser navigation was blocked by the environment; shared navigation was tested in an isolated document using a synthetic script URL. Actual hosted testing, legacy enriched-save regression and independent current-game fermentation formula validation remain pending. Estimates are not guarantees of live game outcomes.

Probably Stolen and its original game artwork belong to their respective rights holders. This free, unofficial, non-commercial community tool complements the game; no ownership or official endorsement is claimed.
