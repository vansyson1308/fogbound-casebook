# M4 — Stores: IAP, remote packs, disclosure, Steam build

Prereq: M3 exit criteria met. Read Design Bible v2 §2.9, §6, and docs/research/03-platform-policy-llm-backend.md §1–2.

1. **IAP** (`UgsPurchases : IPurchases`, Unity IAP 5.4): products `pack1_lamplighter` (non-consumable), `hints_10` (consumable, story only), `decor_*`, `outfit_*`. Receipt validation server-side via `/v1/iap/verify` in the proxy (stub that accepts in dev, real Apple/Google verification code paths with TODO markers for credentials). Restore purchases. Shop screen with prices from the store catalog, never hard-coded. Mock purchases in Editor.
2. **Addressables remote packs**: group per pack (`Pack Together`, LZ4), remote load path from Remote Config `cdn_base`; build the content catalog; `PackInstaller` downloads on purchase with progress UI and offline cache. Chapter 1 stays local. Document the publish step (`tools/publish_pack.md`).
3. **Store compliance**: in-app "Report this reply" already exists — add a "Reported replies" review export in the proxy (`/v1/reports?since=`); privacy policy page (`docs/store/privacy-policy.md`) listing the LLM/STT providers; AI disclosure text (Design Bible §2.9) in `docs/store/disclosure.md` for Steam/App Store/Play; age-rating questionnaire answers drafted in `docs/store/age-rating.md`; consent screen copy in EN/VI.
4. **Store assets**: generate screenshots (portrait 1290×2796 and 1284×2778; landscape 1920×1080) from the Game view via an Editor script; feature graphic 1024×500 from `key_art_landscape`; icons from `app_icon_*`. Put under `docs/store/assets/`.
5. **Steam build**: Windows IL2CPP build script; Steamworks.NET init guarded by `#if STEAM`; achievements mapping from the achievements list; floating gamepad keyboard for the question input (`ShowFloatingGamepadTextInput`); landscape-only layout verified; call-cap per session read from Remote Config and shown in Settings ("Interrogation budget").
6. **Build scripts**: `BuildScripts.BuildAndroid` (AAB, release keystore from env vars), `BuildIOS` (Xcode project), `BuildWindows`; versioning from `ProjectSettings` + git describe; outputs under `Builds/`.

Exit criteria: mock purchase → pack download → case playable; Windows build runs from `Builds/`; AAB size ≤ 120 MB; all store docs written; BLOCKED list contains exactly the owner steps (developer accounts, keystore, store listings).
