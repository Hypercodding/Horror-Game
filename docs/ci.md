# Continuous integration

Workflows live in `.github/workflows/`. The shell scripts they run live in `ci/`, so every CI step also runs on a dev machine.

## Every pull request: `.github/workflows/pr.yml`

| Job | What runs | Needs secrets |
|---|---|---|
| data, sim, tools, licences | `ci/checks.sh`: `tools/validate` → `tools/combos` → `dotnet test sim/` → `pytest tools/tests` → `tools/licences` → `tools/provenance check --strict` | no |
| Unity EditMode | `scripts/sync_sim.sh`, then every EditMode test through `game-ci/unity-test-runner` | Unity licence |

The Unity EditMode tests include these CI gates:

- `LightBudgetCheckTests`: every scene, at every tier, against the research/07 light budgets of 3/5/6 realtime lights and 0/1/3 shadowed lights.
- `ContentDeliveryTests`: each map is its own bundle, and texture presets apply on import.
- `DarkCorridorBudgetTests`, `GovernorTests` and `SimInUnityTests`. `SimInUnityTests` covers determinism against the .NET fingerprint.

Locally:

```bash
ci/checks.sh                 # the no-licence job
scripts/test_unity.sh        # EditMode + PlayMode
scripts/check_budgets.sh     # light counts (headless Unity) + shader variant gate
```

## Nightly: `.github/workflows/nightly.yml`

- The Android release build runs `BuildScript.BuildAndroid`. It also builds the map bundles.
- **Shader variant gate:** `ShaderVariantReport.cs` writes `reports/shader_variants.json` during the build.
  - `tools/shader_variants` fails the job if variants grew more than 10 % against `reports/shader_variants_baseline.json`.
  - To sign off on growth, run `tools/shader_variants --accept` and commit the new baseline.
- The APK and the reports are uploaded as artifacts and kept for 7 days.

## Secrets to add (repository → Settings → Secrets and variables → Actions)

| Secret | What | Where it comes from |
|---|---|---|
| `UNITY_LICENSE` | Contents of the `.ulf` licence file (Personal) | Activate once with game-ci's activation workflow, or copy `~/Library/Unity/Unity_lic.ulf` from the owner's Mac |
| `UNITY_EMAIL` | Unity ID email | Owner's Unity account |
| `UNITY_PASSWORD` | Unity ID password | Owner's Unity account |

`GITHUB_TOKEN` is provided automatically.

- Later, Photon app IDs and Firebase config will go in the same place. Builds will read them from environment variables. They must **never be committed** (CLAUDE.md).
- Pull requests from forks get no secrets, so the Unity job skips instead of failing.

## Acceptance checks (research/27 Day 39)

| Check | How it was verified |
|---|---|
| A deliberately broken Law file fails CI | Break a Law id in a copy of `data/`, then run `tools/validate <copy>`. It exits 1 with 2 errors: the id pattern, and the body's `law_pool` that now points at an unknown Law. `ci/checks.sh` runs `tools/validate` first under `set -e`. |
| A GPL dependency is blocked | `tools/tests/test_licences.py::test_a_gpl_dependency_fails_the_scan` injects a GPL-3.0 package, and the scan exits 1. Real dependencies: `reports/licences.md`. |
| A PR shows all checks running | **Not yet verified.** This repository has no GitHub remote. The owner needs to create the repository, push, and add the three secrets. |

## Known risks

- **game-ci and Unity 6.3:** game-ci publishes Docker editor images per Unity version. If `6000.3.26f1` has no image yet, the Unity jobs fail at "pull image". The fix is to pin `unityVersion` to the nearest 6000.3 image, or to run the jobs on a self-hosted Mac runner, which is the owner's Mac.
- **Android build time:** the first IL2CPP build takes about 10 minutes on an M1. On a free GitHub runner it may take 40 minutes or more. `unity/Library` is cached between runs.
- **Disk space:** the Android build image is large. `free-disk-space` clears room on the runner first.


## Provenance (CLAUDE.md rule 6)

`tools/provenance check --strict` fails CI when a shipped art file under `unity/Assets/Art` (models, textures, audio) has no line in `provenance/assets.jsonl`, when a line names a banned source (Hunyuan, free-tier AI, GPL/AGPL asset licence, SCP / Weeping Angel), when a required field is empty, or when a file changed after it was logged. Log a new asset with `tools/provenance add …`; after a deliberate re-export run `tools/provenance rehash`. `tools/validate` runs the same check without the hash part.
