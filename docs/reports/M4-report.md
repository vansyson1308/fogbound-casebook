# M4 — Stores: IAP, remote packs, disclosure, Steam build: report (2026-10-15)

**Status: PARTIAL.** Every exit criterion that can be met on this machine is met: a mock purchase downloads the pack and
its case plays to a verdict, the Windows build runs from `Builds/`, the AAB is 119 MB, and every store document is
written. What remains is owner-only: developer accounts, the release keystore, store listings and products, Steam app
and DLC ids, the CDN bucket, the IAP credentials in the proxy, the Windows IL2CPP module, and Pack 1's art.

## Summary (≤ 10 lines)
1. **IAP:** Unity IAP 5 (`UgsPurchases`) for App Store and Google Play. Products are defined in `Core/StoreCatalog` and prices come from the store. Orders are confirmed only after the proxy's `/v1/iap/verify` passes. Restore purchases works, and entitlements are granted exactly once (`IPurchases.Granted`). Mock purchases run in the Editor.
2. **Remote packs:** one Addressables group per pack (Pack Together, LZ4, remote path `{cdn_base}/[BuildTarget]`, remote catalog). `PackInstaller` downloads with progress and caches on the device. Case select shows locked, downloadable and ready pack doors. Publishing steps are in `tools/publish_pack.md`.
3. **Shop and hints:** the shop shows prices before purchase and has a restore button. Hints are 3 free per story case, then owned hints (`hints_10`); the daily never sells hints. Premium Study décor set and Inkwell outfits.
4. **Compliance:** privacy policy, AI disclosure for Steam / App Store / Google Play, age-rating answers, consent copy and listing are in `docs/store/`. The proxy has a reported-replies export (`GET /v1/reports`) and Delete my data (`POST /v1/delete`). Settings now has "Delete my data" and a toggle for anonymous statistics. The consent text names Anthropic's Claude and the 30-day log.
5. **Steam:** Steamworks.NET (STEAM define) for the player id and name, achievements (ACH_<ID>), DLC ownership and store overlay, and the floating gamepad keyboard. The Interrogation budget (`interrogation_cap`, default 200 on Steam, plus a bonus per pack) is shown in Settings. The layout is landscape (1920×1080 default window).
6. **Build scripts:** version is `1.0.<git commit count>` (also the Android versionCode). The release keystore comes from `FOGBOUND_KEYSTORE*` environment variables. The script switches the active target before building Addressables. Builds: AAB, Xcode project, and Windows Steam (IL2CPP when installed, else Mono).
7. **Store assets:** 18 screenshots (1290×2796, 1284×2778, 1920×1080 × 6 screens), the Play feature graphic, Steam capsules and every icon size, all in `docs/store/assets/`.
8. **Builds:** AAB 1.0.29 is **119,156,986 bytes (≤ 120 MB)**. Windows 1.0.28 launches from `Builds/Windows` and logs `app_open … platform=WindowsPlayer`.
9. **Tests:** Core 282, EditMode 62, PlayMode 13 (+1 explicit store capture), proxy 12/12, validator 18 files green, console clean.
10. **Next:** M5 (LiveOps).

## Exit criteria

| Criterion | Evidence | Status |
|---|---|---|
| Mock purchase → pack download → case playable | `M4FlowTests.Should_PlayPackCase_When_PackBoughtAndDownloaded`: the locked door leads to the shop, buying `pack1_lamplighter` grants `pack1` and Addressables installs it, and `c04_sample` then solves with chips to a correct accusation. Screens: `docs/reports/M4/CaseSelect_pack_locked_portrait_390x844.jpg`, `Shop_portrait_390x844.jpg`, `Shop_landscape_1920x1080.jpg` | ✅ |
| Windows build runs from `Builds/` | `BuildScripts.BuildWindows` → `[build] StandaloneWindows64 1.0.28: Succeeded — 0 errors`. `Builds/Windows/Fogbound.exe` launched and Player log shows `[analytics] app_open version=1.0.28 platform=WindowsPlayer lang=en`. `steam_api64.dll` and `steam_appid.txt` are present. The backend is Mono because the Windows IL2CPP module isn't installed | ✅ (Mono) |
| AAB size ≤ 120 MB | `Builds/Android/fogbound.aab` 119,156,986 bytes (1.0.29). The pack bundle is remote (`ServerData/Android/pack_pack1_*.bundle`), not in the AAB | ✅ (tight — see risks) |
| All store docs written | `docs/store/privacy-policy.md`, `disclosure.md`, `age-rating.md`, `consent-copy.md`, `listing.md`, `tools/publish_pack.md`, `docs/store/assets/` | ✅ |
| BLOCKED list = exactly the owner steps | `docs/STATUS.md` | ✅ |

## Steps

| # | Step | Where | Status |
|---|---|---|---|
| 1 | IAP + receipt verification + restore + shop + mock | `Core/Commerce/Store.cs`, `Services/Ugs/UgsPurchases.cs`, `Runtime/Commerce/Shop.cs`, `Runtime/Screens/ShopScreen.cs`, `proxy/src/store.ts` | ✅ (store credentials TODO) |
| 2 | Addressables remote packs, cdn_base, PackInstaller, progress, cache | `Editor/PackBuilder.cs`, `Runtime/Commerce/PackInstaller.cs`, `tools/publish_pack.md` | ✅ (CDN = owner) |
| 3 | Compliance: reports export, privacy, disclosure, age rating, consent copy | `proxy` `/v1/reports`, `/v1/delete`; `docs/store/*.md`; Settings privacy controls | ✅ |
| 4 | Store assets | `Tests/PlayMode/StoreShots.cs` (menu Fogbound → Store → Capture Store Screenshots), `tools/make_store_assets.py` | ✅ |
| 5 | Steam: Steamworks, achievements, floating keyboard, landscape, Interrogation budget | `Services/Steam/SteamServices.cs`, `Core/Commerce/InterrogationBudget.cs`, Settings budget line | ✅ (Steam app = owner) |
| 6 | Build scripts: AAB with env keystore, Xcode, Windows; git versioning | `Editor/BuildScripts.cs` | ✅ |

## Decisions (`// DECISION:` in code)
- **Placeholder pack content:** Pack 1 needs art before its cases can be written. `c04_sample` (a reprise of mini m01) proves the purchase → download → play pipeline, and must be replaced before Pack 1 is sold.
- **CDN path in a static:** `PackPaths.CdnBase` is static because Addressables evaluates `{…}` paths through a static member.
- **Grants only on confirmed orders:** entitlements are applied only on verified, confirmed orders (`Granted`). An unverified order stays pending and the store re-delivers it, so nothing is lost and nothing is granted without a check.
- **Steam pricing:** Steam is premium (Chapter 1 + Pack 1 in the base game, Design Bible §6), so Pack 1 is owned on Steam. Later packs are DLC; "buying" one opens the Steam overlay.
- **Steam ids:** AppID 480 (Valve's public test app) until the owner creates the real app.
- **Windows backend:** Mono until the owner installs the Windows IL2CPP module.
- **Pack string tables:** these ship inside the app (they're small). New packs therefore release alongside an app update (see `publish_pack.md`).
- **Cloud voice:** asks for AI consent before recording; Android prefers on-device recognition; Deepgram is called with `mip_opt_out=true`.
- **Analytics consent:** on by default, can be switched off in Settings; turning it off revokes Unity Analytics consent. The regional EU prompt is listed under risks.

## Compliance findings from the store-docs review (and what was done)
- Cloud voice was sent before consent → **fixed** (the consent sheet is shown first).
- "Nothing stored with your identity" overstated what we keep → **fixed** (the consent text names the 30-day hashed-device log and Anthropic Claude).
- There was no in-game way to delete data → **fixed** (Settings → Delete my data, plus the proxy `/v1/delete`, Cloud Save, account deletion and analytics deletion).
- Deepgram's model-improvement programme → **opted out** with `mip_opt_out=true`.
- Android recognition could go online → **prefers offline** now.
- **Still open (owner/legal):** Cloudflare AI Gateway logging settings if the gateway is enabled; the Durable Object rate-limit timestamps don't expire; an EU analytics consent prompt; choosing disclosure option A or B (`docs/store/disclosure.md`) given that writing and translation were AI-assisted; confirming the Anthropic/OpenAI data-retention terms; and removing the "rewarded ad" line from Design Bible §6 (no ads ship).

## Known gaps & risks
- **AAB size:** 119.2 MB leaves almost no headroom. Scene textures still report ~8 MB each in the build report, so audit what format actually ships before Pack 1 art lands (possible saving of 40–60 MB).
- **Live paths unrun:** receipt verification for Apple and Google is TODO until credentials exist. UGS, Steam and CDN paths compile and degrade gracefully, but none has run against the live services.
- **Running tests after rebuilds:** PlayMode must run in its own command after a screen rebuild or localization import. Running in the same editor tick made boots time out once (a flake, not a code bug; it passed when re-run alone).
