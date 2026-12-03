# PS Aquaponics v0.1.20

Read-only aquaculture planner for Probably Stolen. Integrated into private Toolbox staging, not a public release.

## Use

Open `index.html`. Select a vanilla `.es3` save copy or compatible raw PSIDE JSON (`ps_inventory_data_exporter/0.4-raw`). The exporter version label alone does not determine compatibility. For PSIDE, use your configured export hotkey and choose the JSON in your configured export folder under `GameSlot#/Saves`.

The tool displays RAS livestock, feed planning, water quality, growth and power forecasts. File contents are processed locally in the browser; the tool does not upload imported files or write to game saves. Shared navigation is optional; the original standalone interface remains usable without it.

## Forecast limits

Vanilla and partial captures do not necessarily establish runtime conditions. The calculator distinguishes observed data, conditional forecasts and unavailable inputs. Power forecasts account for charging before draw and battery capacity; special power sources require their specific inputs. Exact food removal/placement, converter billing freshness, carcass waste and overflow remain limited. Forecasts are not guarantees of future game events.

## Verification

The integration adds only the shared navigation to the reviewed standalone v0.1.20 HTML. Removing those additions reconstructs the exact original bytes (SHA-256: eb0da0ff87683f85bc14e54d7525a0c63f7eacea873e1e4624f4713b339e219f). Browser harness checks using a paired native and PSIDE capture passed with unchanged dashboard output, food reservations and re-import. Navigation URL resolution, narrow landing layout and missing-script fallback passed with simulated local assets. No automatic save-data requests observed. The imported HTML, homepage and navigation blobs match the tested corrected candidate exactly. Live hosted navigation, broader historical captures and special-source gameplay validation remain pending.

Probably Stolen and its game artwork belong to their respective rights holders. The Toolbox is a free, unofficial, non-commercial community resource that complements the game and uses authentic game artwork where appropriate. No ownership of the game artwork or official endorsement is claimed.
