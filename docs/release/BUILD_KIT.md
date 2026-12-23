# Build kit

Run every command in PowerShell from the repository root, with the Unity Editor closed.

```powershell
$U = "C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe"
```

**This release is free.** Leave `FOGBOUND_COMMERCE_URL` empty: Internal and Release builds refuse it while `com.unity.purchasing` is not in `Packages/manifest.json`. Selling: `SELLING_PACK1.md`.

## Configurations

| | Dev | Internal | Release |
|---|---|---|---|
| For | your own phone | Play internal testing, TestFlight | store submission |
| Unity development build | yes | no | no |
| Commerce URL, free release | must be empty; the shop is scripted | must be empty; no shop | must be empty; no shop |
| Commerce URL, release that sells | optional; without one the shop is scripted | required, https | required, https |
| Paid cases | inside | only in a release that sells | only in a release that sells |
| Privacy and support pages | optional; the game hides an empty one | same as Dev | required, https |
| Voice, Game Center | only if asked for in `FOGBOUND_FEATURES` | refused | refused |
| Signing (Android) | debug key if no keystore is set | upload key | upload key |
| Uncommitted changes | allowed | warning | refused |
| Shallow clone | warning | refused | refused |
| Highest store build unknown | ignored | warning | refused |
| Native symbols | no | no | required |

All checks run before the build and are reported together. Settings the build changes, and the generated
`Assets/StreamingAssets/build_profile.json`, are put back when it ends, also after a failure.

## Environment variables

| Variable | Needed for |
|---|---|
| `FOGBOUND_COMMERCE_URL` | Only a release that sells: Internal, Release. The production Worker, no path at the end |
| `FOGBOUND_AI_URL` | optional. Empty means live AI is off and suspects answer from the script. A release with an address needs `live_ai_approved` in `release_manifest.json` |
| `FOGBOUND_PRIVACY_URL`, `FOGBOUND_SUPPORT_URL` | Release. The public pages behind the Privacy and Support buttons. The first must be the `privacy_policy_url` in `release_manifest.json` |
| `FOGBOUND_FEATURES` | optional, Dev only: `voice`, `gamecenter` or `voice,gamecenter` |
| `FOGBOUND_BUILD_NUMBER` | optional. Default: number of git commits |
| `FOGBOUND_KEYSTORE`, `FOGBOUND_KEYSTORE_PASS`, `FOGBOUND_KEY_ALIAS`, `FOGBOUND_KEY_PASS` | Internal, Release on Android. The file must be outside the repository |

Voice (`FOGBOUND_VOICE`: microphone, speech) and Game Center (`FOGBOUND_GAMECENTER`) are off in the first release. Do not add
these defines to Player Settings: Internal and Release builds then stop, and `release_check.py` fails. It also fails when the
microphone permission, a microphone text or either plug-in is found in a finished build.

Version = major.minor from Player Settings + build number, for example `1.0.57`. The build number must be above
`store_highest_build_android` / `store_highest_build_ios` in `release_manifest.json`. After each upload, update that entry.

## Before the first Internal or Release build

1. Open the project in Unity once. Run **Fogbound > Content > Build Pack Groups**, assign the icons in **Player Settings > Icon**, and commit what changed.
2. `git fetch --unshallow` if the clone is shallow; commit everything.
3. `python tools/release_check.py offline`

## Android

```powershell
$env:FOGBOUND_PRIVACY_URL = "https://<privacy page>"          # Release; for iOS too
$env:FOGBOUND_SUPPORT_URL = "https://<support page>"          # Release; for iOS too
$env:FOGBOUND_KEYSTORE = "D:\keys\fogbound-upload.keystore"   # and the three other key variables

& $U -batchmode -nographics -projectPath UnityProject -buildTarget Android -executeMethod Fogbound.EditorTools.BuildScripts.BuildAndroid         -quit -logFile Logs\android-dev.log
& $U -batchmode -nographics -projectPath UnityProject -buildTarget Android -executeMethod Fogbound.EditorTools.BuildScripts.BuildAndroidInternal -quit -logFile Logs\android-internal.log
& $U -batchmode -nographics -projectPath UnityProject -buildTarget Android -executeMethod Fogbound.EditorTools.BuildScripts.BuildAndroidRelease  -quit -logFile Logs\android-release.log
```

| Output | Path under `UnityProject/Builds/Android/` |
|---|---|
| Dev | `fogbound.apk`: `adb install -r` |
| Internal | `internal/<version>/fogbound.aab` |
| Release | `release/<version>/fogbound.aab` and `*.symbols.zip` |

Unity leaves the target SDK on Automatic. Play needs API 36 since 31 August 2026, so install that platform in the SDK Unity
uses; `release_check.py` reads the number from the finished bundle.

## iOS

Unity exports an Xcode project; archiving needs a Mac.

```powershell
& $U -batchmode -nographics -projectPath UnityProject -buildTarget iOS -executeMethod Fogbound.EditorTools.BuildScripts.BuildIOS         -quit -logFile Logs\ios-dev.log
& $U -batchmode -nographics -projectPath UnityProject -buildTarget iOS -executeMethod Fogbound.EditorTools.BuildScripts.BuildIOSInternal -quit -logFile Logs\ios-internal.log
& $U -batchmode -nographics -projectPath UnityProject -buildTarget iOS -executeMethod Fogbound.EditorTools.BuildScripts.BuildIOSRelease  -quit -logFile Logs\ios-release.log
```

Output: `UnityProject/Builds/iOS/dev/xcode`, or `Builds/iOS/<internal|release>/<version>/xcode`.

On the Mac: open `Unity-iPhone.xcodeproj`, choose the team, keep the StoreKit Configuration of the scheme on **None**, then
Product > Archive > Distribute App. Leave "Upload your app's symbols" ticked.

## From the Editor menu

**Fogbound > Build** has the same commands. If the project is on another platform, the first click switches it and stops;
click again after the scripts have recompiled. Building right after a switch would leave out the iOS permission texts.

Windows (Steam) keeps its own command: `-buildTarget Win64 -executeMethod Fogbound.EditorTools.BuildScripts.BuildWindows`.

## Check the result

```powershell
python tools/release_check.py staging --platform android --aab UnityProject\Builds\Android\internal\1.0.57\fogbound.aab
python tools/release_check.py release --aab <aab> --xcode-project <xcode folder> --json Results\release.json
```

Exit code 1 means a gate blocks. `staging` is enough for a test track. `release` needs every entry of
`release_manifest.json`: value, evidence (https link or a file in the repository), date, and the person who checked.

Run the check on the Xcode project **before opening it in Xcode**: Xcode changes files, and the project then no longer matches its
record. Commit evidence after the build if you like, but nothing under `UnityProject/`, `content/` or `proxy/src/`: a release
must come from the tree that is checked.

`build_info.json` next to the artifact records commit, version, content hash, Unity version, the hash of
`packages-lock.json`, SHA-256, `sells` (false for a free release) and `packBytes`, the measured size of Pack 1 (null when it is left out).

## Symbols

- Android: the bundle carries the symbol table, so Play reads it on upload. Keep `*.symbols.zip` with the bundle. If Play
  reports missing symbols, upload the zip in Play Console > App bundle explorer > Downloads.
- iOS: Xcode uploads the dSYMs with the archive. Keep the `.xcarchive`.

## Packs

A free release holds no paid pack. In a release that sells, Pack 1 is inside the app; buyers download nothing. The Christmas pack is left out, and there is no remote catalog, while
`PackPaths.DefaultCdnBase` is a placeholder. To go back to remote packs: remove the pack from `PackBuilder.EmbeddedPacks`,
set a real `DefaultCdnBase`, run Build Pack Groups, and follow `tools/publish_pack.md`.

## Going back

- Stores never take a lower build number. To undo a release, check out the good commit and rebuild it with
  `FOGBOUND_BUILD_NUMBER` above the bad one. The version then ends in that number too.
- Live switches and halting a rollout: `ROLLBACK_RUNBOOK.md`.
- Every Internal and Release version keeps its folder under `Builds/`. Copy the released folder to safe storage; `Builds/` is
  not in git.
- If the Editor crashed during a build: **Fogbound > Build > Remove Leftover Build Profile**, then restore
  `UnityProject/ProjectSettings/ProjectSettings.asset` from git.
