# Asset delivery

How the game's content reaches a phone: a small base install now, with maps as add-on packs later (research/07 section 3.9, research/27 Day 30).

## Now (Phase 3)

- The base install contains:
  - the code
  - the sim data (`Resources/HollowLawsData`)
  - shaders
  - the **Boot** scene (`Assets/Game/Maps/Boot.unity`)
- The **Boot** scene is the only entry in the build's scene list.
- **Every map is an Addressables scene in its own group, so it gets its own bundle.** `MapContent.cs` holds the list:

  | Map | Address | Group / bundle |
  |---|---|---|
  | Touch corridor (playable sandbox) | `map.touch_corridor` | `Map_TouchCorridor` |
  | Dark corridor (benchmark) | `map.dark_corridor` | `Map_DarkCorridor` |

- `Boot.cs` loads `map.touch_corridor`, or `map.dark_corridor` with `-benchmark`, through `Addressables.LoadSceneAsync`.
- Bundles use LZ4 and pack together, one bundle per map.
- The bundles currently use the *local* build and load paths, so they still ship inside the APK under `assets/aa/`.
- `scripts/build_android.sh` records three sizes in `reports/builds.md`:
  - the APK size
  - the base size (APK minus map bundles)
  - the map bundle size
- Every player build runs `MapContent.BuildContent()` first (`BuildScript.cs`). A stale bundle can never ship.
- **Adding a map:** add one row to `MapContent.Maps` and a key to `MapKeys`, then run *Hollow Laws → Content → Register Map Bundles*. The EditMode test `ContentDeliveryTests` fails if two maps share a bundle or a map scene is left in the build list.

## Textures

`TextureImportRules.cs` applies ASTC presets to every texture under `Assets/Art/`, on Android and iOS, at import time. The asset class comes from the folder. Normal maps (`_N`) use one block size finer than their class. Masks (`_ORM`, `_Mask`) are imported as linear.

| Class | Folder | ASTC | Max size |
|---|---|---|---|
| UI | `Art/UI` | 4×4, no mipmaps | 2048 |
| Faces | `Art/Characters/*_Face*` | 4×4 | 1024 |
| Characters | `Art/Characters` | 6×6 | 1024 |
| Monsters | `Art/Monsters` | 6×6 | 2048 |
| Environment | `Art/Environment` | 6×6 | 1024 |
| Props | `Art/Props` | 6×6 | 512 |
| VFX / fog | `Art/VFX` | 8×8 | 512 |

- All of these use bilinear filtering with 2× anisotropic filtering, and mipmap streaming wherever mipmaps are on.
- ETC2 fallback for the few devices without ASTC comes later, through Play's Texture Compression Format Targeting (see below).

## Later: Android (Play Asset Delivery)

1. Switch store builds to an **AAB** (`EditorUserBuildSettings.buildAppBundle = true`). Sideloaded test builds stay APKs.
2. Install `com.unity.addressables.android`, which ships with the editor (1.1.0). Assign each map group to an **asset pack**:
   - The first map uses **install-time** delivery, so the first match never waits.
   - Each other map uses **fast-follow** delivery, downloading right after install.
   - Rare or seasonal maps use **on-demand** delivery.
3. Turn on **Texture Compression Format Targeting**. Play then serves ASTC packs to ASTC devices and ETC2 packs to the rest. Each device downloads one set.
4. The base AAB download must stay small. Play caps the base module's compressed download; check the current limit in Play Console, as it has changed before. Our own soft budget: **base ≤ 60 MB** until the vertical slice.
5. The lobby must show *"Downloading map… n %"* and block the ready button until the map pack is present. Joining a friend's room can never fail because a map is missing.

## Later: iOS (Background Assets)

1. Ship the first map in the app bundle.
2. Deliver the other map bundles with Apple's **Background Assets** framework, which downloads before first launch and in the background.
3. Use a remote Addressables catalog on a CDN as the fallback when Background Assets has not finished.
4. Remote bundles need **content hashes** and the catalog must be versioned. A client with an old catalog must refuse to join a room on a newer map version, rather than desync.

## What must hold before store builds

- The map bundles' remote load path points to a CDN, which needs a hosting account (the owner's call).
- The bundle hash is included in the room's match settings, so all players in a room run identical map content.
- A size gate runs in CI and fails the build when the base size grows more than 10 % without sign-off. This is the same pattern as the shader-variant gate.
