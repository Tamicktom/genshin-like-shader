# Agent notes — genshin-like-shader

## Keep the project records current

Read the relevant entries in [references](docs/references.md) and [decisions](docs/decisions.md) before researching or changing the shader, lookdev tools, assets or rendering pipeline. Review both records before finishing each stage. Write entries in Brazilian Portuguese and update them in the same change as the work they describe.

- **Sources.** When a new or revisited source informs the work, update `docs/references.md` with its author or origin, direct link, relevant section, what it establishes, its limits and the related decision. Distinguish game captures, third-party reconstructions and local tests. Preserve the useful finding even if a URL later disappears.
- **Decisions.** When a technical or artistic choice is made, revised or reversed, update `docs/decisions.md` with the stage or date, scope, problem, choice, reasons, alternatives considered, evidence and remaining limits. Link to the source, implementation and reproducible check where available. Mark unverified assumptions explicitly. Keep superseded choices and link them to their replacements.
- **Before handoff.** Check the links between records and update the README when controls, workflows or reproduction steps change. Report any missing validation. Skip entries that would only repeat existing records.

## Godot (this Linux)

Engine binary for F5 / CLI runs on this machine:

```
/home/tamicktom/Downloads/Godot_v4.7-stable_mono_linux_x86_64/Godot_v4.7-stable_mono_linux.x86_64
```

- Version: **Godot 4.7 stable mono** (C# / Forward+)
- Project root: this repo (`project.godot` features `4.7`, `C#`, `Forward Plus`)
- Main scene: `res://scenes/main.tscn`

Example:

```bash
GODOT=/home/tamicktom/Downloads/Godot_v4.7-stable_mono_linux_x86_64/Godot_v4.7-stable_mono_linux.x86_64
$GODOT --path .
$GODOT --path . --headless --quit-after 60
```

Prefer this path when a Godot binary is needed; it is not on `PATH`.

## Auto screenshot on run

`CaptureSceneScreenshot` on `scenes/main.tscn` waits until `Characters` has meshes, settles a few frames, then writes `screenshots/scene_loaded.png`. It stays idle during `--lookdev`. Disable via the node’s `Enabled` export.

## Lookdev sweeps

All A/B captures go through `scripts/LookdevSweep.cs` (windowed; Forward+ needs a real GPU). It renders framings × variants to `screenshots/lookdev/{framing}_{variant}.png`, then quits:

```bash
$GODOT --path . -- --lookdev    # default framings × all variants (long)
$GODOT --path . -- --lookdev --lookdev-framings=raiden_back,ganyu_back --lookdev-variants=legacy,ramp
$GODOT --path . -- --lookdev "--lookdev-framings=raiden_face_*" --lookdev-variants=ramp,shade   # face light sweep (opt-in, prefix*)
```

**Framings:** `lineup`, `lineup_tight`, `{raiden,ayaka,ganyu}_full`, `raiden_bust`, `ganyu_bust`, `*_side` / `*_back` (camera on the shadow side), `*_rear` (behind the character), `raiden_obi` / `ayaka_chest` (gold close-ups), `ganyu_hip_r` (her Vision), `{raiden,ayaka,ganyu}_face_{p0,p30,p60,p90,p120,m60}` (face close-up, sun yaw sweep; opt-in by name or prefix).

Neck seam checks are also opt-in: `{raiden,ganyu,ayaka}_face_neck_{r,l}` and suffixes `_m120`, `_m60`, `_p90` sweep both rear-quarter views; `_high` checks a high sun. `raiden_face_neck_front_low_{m47,m51}` exposes the under-chin symmetry plane near the side-light transition. Ganyu/Ayaka use `r_low,l_low` for both low three-quarter views. Select groups with `--lookdev-framings=raiden_face_neck_*,ganyu_face_neck_*,ayaka_face_neck_*`. Face close-ups isolate the target character so other characters cannot contaminate whole-image measurements.

**Variant keys:** shader params go to every toon material; `outline:` targets the hull NextPass; scene keys `sun:` / `env:` / `sky:` / `ground:` (`ground:shader_parameter/...`) / `comp:` (outline compositor — C# exports keep PascalCase, the built-in toggle is `comp:enabled`). Add new A/Bs there.

**Variants:**

| Group | Variants |
| --- | --- |
| Production / baseline | `ramp` (production), `legacy` (before this lookdev pass: flat shadow, face self-shadow, no glow, sun 0.3, Filmic, lavender sky, grey ground) |
| Shading | `flat` (ramp off), `facemap_old`, `noface`, `nohairmask`, `dither`, `ambient_zero`, `ambient_add` |
| Face / neck | `noneckblend` (pre-fix seam), `neckblend` (transition-weight debug), `albedo` / `albedo_noneckblend` (unlit texture color A/B) |
| Metal / glow | `nometal`, `metal_strong`, `noglow`, `emis_locate` (×12 emission) |
| Outline | `hardnormals`, `nooutline_falloff`, `outline_thick`, `nohull`, `nocomp`, `comp_unmasked`, `comp_mask`, `nohighlight` |
| Grade / scene | `grade_filmic`, `grade_aces`, `grade_agx`, `grade_reinhard`, `fog_off`, `fog_dense`, `stone` |
| Debug (neutral grade, no glow/compositor) | `dbg_ndl` (1), `dbg_wrap` (2), `shade` (3), `dbg_cast` (4), `dbg_facemap` (5), `faceangle` (6), `dbg_slot` (7), `rampu` (8), `dbg_rampcolor` (9), `rampid` (10), `metalmask` (11) |

The old per-feature flags (`--grade-ab`, `--debug-ab`, `--face-yaw`, …) were folded into these variants; their outputs under `screenshots/{ambient,debug,face_yaw,metal,outline}/` and the loose `screenshots/*.png` are stale.

Debug view indices (`debug_view` uniform):

| View | Signal |
| ---: | --- |
| 0 | production final color |
| 1 | signed N·L as `0.5*raw+0.5` |
| 2 | wrapped N·L |
| 3 | final shade |
| 4 | cast-shadow term |
| 5 | face map sample |
| 6 | face angular threshold |
| 7 | slot ID palette |
| 8 | shadow-ramp U |
| 9 | shadow-ramp colour |
| 10 | material-ID palette (ramp row) |
| 11 | metal mask × matcap value |
| 12 | face / neck transition weight |

Numeric checks (defaults read lookdev outputs: `raiden_full_shade`, `raiden_back_ramp`, `looks/face/raiden_face_shadow.png`):

```bash
$GODOT --path . -- --lookdev --lookdev-framings=raiden_full,raiden_back --lookdev-variants=shade,ramp
python3 tools/check_shade_coverage.py
python3 tools/check_face_map.py
python3 tools/check_band_separation.py
```

For face/neck changes, render `{raiden,ganyu,ayaka}_face_neck_*` with variants `ramp,noneckblend,neckblend,rampid`, then run `python3 tools/check_face_neck_seam.py` (34 cases; `--characters ganyu ayaka` filters). It checks whole-image boundaries against the disabled baseline, mask gaps, high sun, and Ganyu/Ayaka low views. Raiden's `front_low_*` remain additional visual checks. Run `timeout -s INT 60 "$GODOT" --path . --headless -s res://tools/godot/check_face_neck_plane.gd` for all three symmetry planes and remote-UV projection checks. For preservation, render `raiden_full,ganyu_full,ayaka_full` with `ramp,noneckblend,neckblend,albedo,albedo_noneckblend`, then run `python3 tools/check_face_neck_preservation.py`. See README's “Face / neck continuity” for bake commands, scale/pose contracts and [docs/face-neck-validation.md](docs/face-neck-validation.md) for evidence. Ganyu currently imports rigid; Ayaka needs skin inverse binds/current pose for geometry measurements. Only the static demonstrated pose is validated.

Regenerating shadow-ramp data (then run `$GODOT --path . --headless --import`; keep `.import` at lossless, no mipmaps, `detect_3d/compress_to=0`):

```bash
python3 tools/generate_shadow_ramps.py          # looks/ramps/*_ramp.png
python3 tools/generate_material_id.py --preview # looks/material_id/*.png (+ /tmp previews)
python3 tools/generate_emission_mask.py --preview # looks/emission/*.png (Vision gems)
python3 tools/generate_metal_matcap.py          # materials/textures/metal_matcap.png
```

Face shadow maps are baked from the mesh (prints mirror axis + HeadAxes basis; same import settings):

```bash
$GODOT --path . --headless -s res://tools/godot/bake_face_map.gd -- "model=res://assets/raiden-shogun/source/raiden_shogun 2.glb" tex=2_0 out=res://looks/face/raiden_face_shadow.png blend=0.75
$GODOT --path . --headless -s res://tools/godot/bake_face_map.gd -- model=res://assets/ganyu/source/ganyu.fbx tex=Face_Diffuse out=res://looks/face/ganyu_face_shadow.png blend=0.75
$GODOT --path . --headless -s res://tools/godot/bake_face_map.gd -- model=res://assets/ayaka/source/Ayaka.fbx tex=面 out=res://looks/face/ayaka_face_shadow.png blend=0.75
```

Ayaka is baked from `Ayaka.fbx` on purpose: the scene uses `Ayaka.glb`, whose armature root is Z-up and flips the estimated head frame (the bake warns). Geometry and UVs match, so the FBX map is valid for the GLB.

Face close-up light sweeps are opt-in: `--lookdev "--lookdev-framings=raiden_face_*"` (also `ganyu_face_*`, `ayaka_face_*`); variants `facemap_old` / `noface` compare against the old map / mesh N·L.

Headless `-s` scripts hang on a GDScript error (the debugger waits); run them with `timeout -s INT`.
