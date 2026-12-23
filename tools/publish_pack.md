# Publishing a content pack (Addressables, remote)

> **Read first:** the first release ships Pack 1 inside the app (see [`BUILD_KIT.md`](../docs/release/BUILD_KIT.md), "Packs"). This page applies only once a real CDN is set up.

Packs (paid cases + their art) ship as remote Addressables bundles; Chapter 1 and the Morning Edition stay in the
app. One group per pack: `Pack_<pack>` (Pack Together, LZ4), label `pack:<pack>`, built to
`UnityProject/ServerData/<BuildTarget>/`, loaded from `{cdn_base}/<BuildTarget>/` where `cdn_base` is a Remote Config key
(default `https://cdn.REPLACE_WITH_DOMAIN/fogbound`).

## 1. Author
1. Write each case in `content/cases/<id>.json` with `"free": false, "pack": "<pack>"` (e.g. `pack1`), art in
   `UnityProject/Assets/_Fogbound/Content/Packs/<pack>/Art/` (PNG, same import rules as Chapter 1).
2. `python tools/validate_cases.py --strings content/strings` → green; `python tools/extract_strings.py content/cases/<id>.json`
   and the VI table.
3. `python tools/sync_content.py` (copies the JSON into `Assets/_Fogbound/Content/Packs/<pack>/` and lists it in the
   case index with `"pack"`). Pack string tables ship inside the app (they are tiny) — a pack whose strings are not in
   the installed app version needs an app update; plan pack releases with an app release, or keep text in the case JSON
   (the game falls back to it).
4. Unity: Fogbound → Content → Build Pack Groups (creates/refreshes `Pack_<pack>`).

## 2. Build the bundles
One command per platform (each switches the active target, builds the pack groups + remote catalog, and switches
back inside the Editor):
- Unity menu: Fogbound → Content → Build Pack Bundles → Android / iOS / Windows.
- Headless (Editor closed), from the repo root in PowerShell:
  ```powershell
  $U = "C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe"
  & $U -batchmode -nographics -projectPath UnityProject -buildTarget Android -executeMethod Fogbound.EditorTools.BuildScripts.BuildPacksAndroid -quit -logFile Logs\packs-android.log
  & $U -batchmode -nographics -projectPath UnityProject -buildTarget iOS -executeMethod Fogbound.EditorTools.BuildScripts.BuildPacksIOS -quit -logFile Logs\packs-ios.log
  & $U -batchmode -nographics -projectPath UnityProject -buildTarget Win64 -executeMethod Fogbound.EditorTools.BuildScripts.BuildPacksWindows -quit -logFile Logs\packs-windows.log
  ```
- Player builds (Fogbound → Build → …) also build Addressables for their target first.
- Output: `UnityProject/ServerData/<BuildTarget>/` — the pack bundles plus `catalog_*.json/.hash` (remote catalog).

## 3. Upload (owner: CDN account)
1. Create a bucket served over HTTPS (Cloudflare R2 + custom domain is the cheapest fit; any static CDN works).
2. Upload `ServerData/Android`, `ServerData/iOS`, `ServerData/StandaloneWindows64` to `<cdn_base>/Android/` etc.
   Keep old bundle files for at least one release (players on the previous catalog still fetch them).
3. Set Remote Config `cdn_base` to the bucket URL (no trailing slash). Clients read it at boot.

## 4. Sell it
- A pack whose cases carry `"artPending": true` (stand-in art, `docs/ART_REQUESTS.md`) is hidden from the shop and the
  case list. When the art lands, remove the flag from every case of the pack and re-run `tools/sync_content.py`.
- iOS/Android: create the non-consumable product (`pack1_lamplighter`, …) in App Store Connect / Play Console with the
  same id as `Fogbound.Core.StoreCatalog`; prices come from the store.
- Steam: create the DLC, put its AppID in `Fogbound.Services.SteamIds.DlcByPack`.

## 5. Verify
- Fresh install, buy the pack (sandbox tester) → the case door shows "Tap to fetch the case files" → download → play.
- Airplane mode after one download → the pack case still opens (Addressables cache).

Updating a published pack: change content, rebuild with **Update a Previous Build** (Addressables content update, using
`UnityProject/Assets/AddressableAssetsData/<platform>/addressables_content_state.bin`), upload the new bundles + catalog.
