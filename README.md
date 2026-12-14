# Genshin-like Shader

Godot 4.7 **.NET** project that explores a **Genshin Impact–inspired** character look: cel shading, rim light, and textured outlines.

The shader stack is **opt-in** and **data-driven**. Character shading lives in `CharacterLook` / `ToonPreset` resources. Nodes that use `ApplyCharacterLook.cs` bind albedo from the imported mesh and apply the first matching slot. Models without that script keep their original materials.

## Current state

| Piece | Status |
| --- | --- |
| Main scene | `scenes/main.tscn` — day sky, grass ground, glow, camera, character lineup |
| Demo characters | Raiden, Ayaka, Ganyu under `assets/` (lineup in `Characters`) |
| Look data | `looks/{raiden_shogun,ayaka,ganyu}.tres` + shared presets under `materials/presets/` |
| Toon shading | Applied via look tables on each character scene |
| Shadow ramp | Per-character ramp (`looks/ramps/`) + per-pixel material IDs (`looks/material_id/`) |
| Outline | Inverted hull (albedo-tinted, smoothed normals in CUSTOM0, distance thinning; face via negative Z offset) + character-masked compositor depth Sobel |
| Shadows | Orthogonal directional map, 8192 atlas, Ultra PCF |
| Anti-aliasing | MSAA 4x + FXAA |
| Window | 1280×720, stretch `expand`, camera reframes on resize |

Engine: **Godot 4.7 .NET** (Forward Plus). Main scene is set in `project.godot`.

The demo characters slow-spin via `SpinY.cs` so lighting and outlines can be judged from every angle.

## Raiden reference studio

Open [raiden_studio.tscn](scenes/raiden_studio.tscn) and press **F6**. F5 keeps the original lineup. The studio starts with a blue-grey backdrop and a cool key light at −53° yaw, 24° elevation and energy 0.45. Rotation starts paused.

| Control | Effect |
| --- | --- |
| 1 / 2 / 3 | [Portrait](screenshots/lookdev/raiden_studio_ramp.png) / [face](screenshots/lookdev/raiden_studio_face_ramp.png) / [full body](screenshots/lookdev/raiden_studio_full_ramp.png) |
| 4 | [Backlit face](screenshots/lookdev/raiden_studio_back_ramp.png) with the sun at 126° yaw and 18° elevation |
| Arrow keys | Move the light horizontally or vertically |
| Left mouse drag | Orbit the camera |
| Space | Toggle turntable |
| E | Switch between the cool studio and [sunset](screenshots/lookdev/raiden_studio_face_sunset.png) without moving the sun |
| L | Compare P2 with [P1](screenshots/lookdev/raiden_studio_face_p1.png) at the same camera and light |
| D | Compare P2 with [P0](screenshots/lookdev/raiden_studio_face_p0.png) |
| R | Reset camera, lighting, palette and pose, and restore P2 |

The same four views run through `LookdevSweep`. Build the C# project and import assets before running from the CLI.

```bash
"$GODOT" --path . res://scenes/raiden_studio.tscn -- --lookdev --lookdev-variants=ramp,p0,p1,nofill,nosunrim,sunset,sunset_p1,dbg_detail,dbg_fill,dbg_sunrim,nocomp,nometal,dbg_slot,rampid,metalmask,shade
python3 tools/check_raiden_studio.py
```

The test samples fixed regions at 1280×720 for both irises, bangs, sleeve, skin and the gold clasp. It verifies that the rim follows the light across the head, the iris stays stable, and sunset fill changes the shaded cheek more than the lit one. Use `raiden_studio`, `raiden_studio_face`, `raiden_studio_full` and `raiden_studio_back` to select views. Run `legacy` and `stone` in the main scene, which owns the procedural sky and ground.

Regenerate diagnostics made before the compositor toggle fix. Neutral captures and `nocomp` now switch off the depth compositor while the material hull remains active. `check_band_separation.py` requires the matching `shade` capture to identify lit and shadowed samples independently of their final brightness.

### Scene lighting (P2)

Raiden opts in through the **Scene Lighting** fields on her `ApplyCharacterLook` instance. In the lineup, `FillSky` references the procedural sky and `FillSurface` references the ground material. In the studio, the paper material supplies both colours. Other characters keep the preset lighting when `FillSurface` is empty.

The shader blends skylight and ground bounce according to the world-space normal. It uses a fixed blend for skin to preserve the face drawing and jaw transition. The iris keeps its P1 material. The directional rim follows the projected light vector and fades on occluded surfaces and front-facing areas. This is a stylised two-colour approximation of indirect light. Nearby objects do not contribute bounce.

| Control | A/B variant | Diagnostic |
| --- | --- | --- |
| `FillStrength` | `nofill` | `dbg_fill` (14) shows the ambient floor before albedo |
| `SunRimStrength` | `nosunrim` | `dbg_sunrim` (15) shows the directional mask |

`ramp` uses P2. `p1` disables both lighting changes. Studio-only `sunset` and `sunset_p1` compare them under the same warm key and violet sky. The `albedo` views disable scene lighting and detail controls.

### Raiden lighting details (P1)

`p0` disables both scene lighting and the optional `LookSlot.Detail` controls. The [dbg_detail capture](screenshots/lookdev/raiden_studio_dbg_detail.png) shows the raw RGB masks in debug view 13.

| Map in `looks/details` | Slot mode | Channels |
| --- | --- | --- |
| `raiden_face.png` | Face | R sets the directional shadow threshold across the cheek and nose. G blends it into the original bake and falls to zero before the jaw. B defines the nose highlight. All three follow the light-side mirror. |
| `raiden_head.png` | Iris | B darkens the upper iris, lifts the lower crescent and isolates the catchlights. The pupil has its own neutral UV island. |
| `raiden_head.png` | Surface | R adds segmented highlights on the hair. The strokes stay on their UV islands and their brightness follows the light and view. G controls the polish on metal fittings. |
| `raiden_body.png` | Surface | G controls polish on the armour and settings. Only metal ID 4 receives the effect, so the broad weights can use a 256×256 map. |

Edit the cross sections and shapes in [generate_raiden_details.py](tools/generate_raiden_details.py) using 1024×1024 atlas coordinates. These controls are independent of the albedo and the face bake. The existing material IDs still use local colour tests. Recheck the UV layout if replacing the model.

```bash
python3 tools/generate_raiden_details.py
"$GODOT" --path . --headless --import
```

## Project layout

```text
assets/raiden-shogun/     Raiden model + textures
assets/ayaka/             Ayaka model + textures
assets/ganyu/             Ganyu model + textures
looks/                    Per-character CharacterLook tables
  ramps/                  Shadow ramps (8 material-ID rows per character)
  material_id/            Per-pixel material-ID maps for mixed atlases
  face/                   Baked face shadow maps
  emission/               Vision glow masks (Raiden / Ayaka)
materials/presets/        Shared ToonPreset resources (face, hair, …)
materials/textures/       Shared metal matcap
materials/compositor/     ToonOutlineCompositorEffect resource
scenes/
  main.tscn               Playable demo scene (character lineup)
  raiden_studio.tscn      Isolated Raiden reference scene
  raiden-shogun.tscn      Character + look applicator + spin
  ayaka.tscn              Character + look applicator + spin
  ganyu.tscn              Character + look applicator + spin
scripts/
  ApplyCharacterLook.cs   Opt-in look applicator
  CharacterMaskPass.cs    Half-res character coverage for outline compositor
  ToonOutlineCompositorEffect.cs  Post-process outline / edge highlight
  SpinY.cs                Demo turntable (rotates parent)
  FrameCharacterCamera.cs Auto-frames target on load/resize
  CaptureSceneScreenshot.cs One auto screenshot after load (scene_loaded.png)
  LookdevSweep.cs         All A/B captures: framing × variant grid (`-- --lookdev`)
  OutlineNormalBaker.cs   Smoothed outline normals → CUSTOM0 at apply time
  ShaderParams.cs         snake_case shader uniform names
  resources/
    ToonPreset.cs         Shading knobs only
    LookSlot.cs           Match patterns + outline flags
    CharacterLook.cs      Ordered slots + shaders
shaders/
  genshin_toon.gdshader   Cel shading / rim / specular
  genshin_outline.gdshader Inverted-hull outline
  toon_outline.glsl       Compositor compute (depth Sobel + character mask)
tools/
  generate_shadow_ramps.py / generate_material_id.py / generate_emission_mask.py /
  generate_metal_matcap.py / generate_raiden_hair_highlight.py   Texture generators
  godot/bake_face_map.gd  Face shadow map bake (headless)
  check_*.py              Numeric checks on lookdev captures
```

## How to run

1. Open the folder in **Godot 4.7 .NET** (Mono build) with the .NET SDK installed.
2. Press **F5** (runs `scenes/main.tscn`).

## Applying the look to another model (opt-in)

The shader does **not** auto-apply to every mesh in the scene.

1. Duplicate or create a `CharacterLook` resource (see `looks/raiden_shogun.tres`).
2. Fill ordered `LookSlot`s: name/texture wildcards, which `ToonPreset`, outline / double-sided flags.
3. Instance your model (GLB/glTF, etc.).
4. On the model root, attach `scripts/ApplyCharacterLook.cs` and assign the look.
5. Optionally tune `OutlineWidthScale` on the applicator (demo uses `1.8`).
6. Run the scene. On `_Ready()`, the script walks all child `MeshInstance3D` nodes and replaces surface materials.

To **exclude** a model, simply do not attach the script (or set `ApplyOnReady = false`).

Requirements for a good result:

- Meshes with UV0 and an albedo texture (or solid albedo color).
- Prefer opaque materials. Writing `ALPHA` in the toon shader is avoided on purpose so depth sorting stays correct.

### Adding a slot

Edit the character’s `.tres` (or the Inspector):

1. Append a `LookSlot` to `Slots` (order matters — first match wins).
2. Set `NamePatterns` / `TexturePatterns` with case-insensitive wildcards (`*hair*`, `*gltf_embedded_1*`).
3. Point `Preset` at a shared `materials/presets/*.tres` (or a new one).
4. Set `EnableOutline`, `DoubleSided`, and optional `OutlineDepthBias`.

Anything that matches no slot uses `FallbackPreset` / fallback outline flags.

## How the shaders work

### 1. `genshin_toon.gdshader` (base pass)

Spatial shader, opaque depth write. Rasterizer is `cull_disabled`; solid parts still drop backfaces in the fragment shader via `double_sided = false`.

**Fragment**

- Samples albedo texture × color.
- Optional alpha cutout via `discard` (off by default).
- Soft ambient fill through `EMISSION`. With `ambient_max_blend = 1` (default),
  the light path subtracts that floor from direct so a single key approximates
  `albedo * max(indirect, direct)` instead of washing both bands.
- If `double_sided` is false, non-front faces are discarded so thin volumes (hands, feet) do not read as hollow.

**Light**

- Wrap factor (`light_wrap`: `0` = raw NdotL, `0.5` = Half-Lambert) then a soft step (`shadow_threshold` / `shadow_smoothness`) for a two-tone cel band.
- Both bands tint via `mix(shadow_color, lit_color, shade)`; optional outer shadow band inside the main terminator.
- Optional ordered Bayer dither on `shade` across the terminator only (`dither_strength`; hair/cloth on, face/metal/weapon off).
- Cast shadows from the light’s shadow map are remapped through `cast_shadow_softness` into the same cel tint (not multiplied to black).
- Hair can use a painted highlight mask (`HairHighlightTex`) gated by shade with Fresnel suppress; Kajiya-Kay remains the fallback when no mask is bound.
- Light-side Fresnel rim gated by cel shade. The optional P2 directional rim works independently of this preset effect and of the compositor edge highlight.

Important: the material stays in the **opaque** pipeline. Assigning `ALPHA` would push meshes into transparency sorting and can make the character look “see-through”.

### 2. `genshin_outline.gdshader` (next pass)

Inverted-hull outline:

- `cull_front` so only back faces of an extruded shell are drawn.
- `depth_draw_never` so one mesh’s hull does not erase another’s silhouette.
- Vertex stage expands in **clip XY** (screen pixels). The view-space normal’s Z is flattened first so pointed vertices (fingertips) do not grow claw spikes.
- `outline_depth_bias` is a signed view-space offset in meters. Positive pulls the hull toward the camera (body uses a few millimeters; must stay thinner than a finger). Negative pushes it behind nearby surfaces so only the silhouette survives — the face uses `-0.012`, which hides the hull behind the fringe and inside the eye sockets (Genshin's `_OutlineZOffset`).
- Smoothed normals: `OutlineNormalBaker` copies each outlined mesh at apply time and writes CUSTOM0 = smoothed normal in the vertex tangent frame (survives skinning) + width mask in w. Only same-side normals are averaged, so double-sided hair cards do not collapse into the card plane. Lighting keeps the original split normals. Toggle with `CharacterLook.SmoothOutlineNormals`.
- Width is authored in pixels at 720p and scales with the viewport height. It also thins with distance as `OutlineReferenceDistance / depth`, clamped to `OutlineMinScale` (2 m / 0.45), so lineup shots get clean thin lines and close-ups keep full width.
- Fragment samples the **same albedo UV** as the mesh, then darkens / slightly boosts saturation so the line follows local color (purple cloth → purple line).

Wired as `material.NextPass` when the resolved slot has `EnableOutline = true`.

### 3. Look resources + `ApplyCharacterLook.cs`

For each surface:

1. Reads the active material’s albedo texture/color.
2. Resolves the first matching `LookSlot` by node name or texture path. When set, `SourceMaterialName` must also match the imported material name exactly.
3. Builds a `ShaderMaterial` with the look’s toon shader, stamps albedo, applies the slot’s `ToonPreset`.
4. Optionally builds an outline `ShaderMaterial` and sets it as `NextPass`.
5. Assigns the stack as a surface override (original mesh materials stay untouched on disk).

**Raiden slots** (`looks/raiden_shogun.tres`):

| Slot | Typical match | Notes |
| --- | --- | --- |
| Face | `*face*`, `*eye*`, `*teeth*`, `*2_0.png`, `*gltf_embedded_0*` | Warm terminator, face shadow map, double-sided, thin hull, excluded from outline mask |
| Weapon | `*katana*`, `*2_5.png`, `*gltf_embedded_5*` | Blinn-Phong metal, double-sided, **no outline** |
| HairAccessory | `*hair_accs*` (before Metal) | Hair preset + highlight mask (was incorrectly metal) |
| Metal | `*accs*` / `*acc*` | Metal preset; hair-atlas ID map so only gold pixels get the matcap; outline on |
| Iris | `material_4` on the hair atlas, before Hair | Face ramp, minimum ambient fill 0.79, no hair mask, hull or specular. Verify this binding if the GLB is re-exported. |
| Hair | `*hair*`, `*2_1.png`, `*gltf_embedded_1*` | Cool shadow, highlight mask (Kajiya-Kay fallback), double-sided |
| Dress | `*dress*` | Cloth preset, double-sided |
| Body | `*body*`, `*2_2*` | Cloth preset with body ID map and neck projection |
| Legs | `*2_4*` | Cloth preset with separate ID map and neck projection |
| Fallback | everything else | Cloth preset, outline on |

The face draws a thin hull (`OutlineWidth = 0.9`, `OutlineDepthBias = -0.012`): the negative offset keeps it to the jaw/cheek silhouette (the old positive-bias hull turned into a dark oval over the forehead). The weapon still skips the hull (a hull on the thin blade reads as a hollow sword).

Shared presets live under `materials/presets/` (`face`, `iris`, `hair`, `cloth`, `metal`, `weapon`).

## Useful knobs

**On the apply script (inspector)**

- `Look` — `CharacterLook` resource
- `OutlineWidthScale` — multiplies each slot’s outline width (demo uses `1.8`)
- `ApplyOnReady` — auto-apply when the node enters the tree
- `LogSlotResolution` — print mesh → slot / preset / maps during apply
- `CharacterMaskLayer` — render layer bit for outline compositor masking
- `HeadNodePath` / `HeadBoneName` — face-map head axes (Marker3D or Skeleton3D bone)

**On the CharacterLook / LookSlot**

- Slot wildcards, preset reference, `EnableOutline`, `DoubleSided`, `OutlineDepthBias`
- `IncludeInOutlineMask` — place matching meshes on the character mask layer (face off)
- Face orientation: `FaceYawOffsetDegrees`, `FaceForwardFlip`, `FaceSwapSides`, `FaceMirrorAxis`
- Optional maps: `FaceShadowTex`, `HairHighlightTex`, `MaterialIdTex`, `EmissionMaskTex`
- Global `OutlineTint` / `OutlineDarken` / `OutlineSaturation`
- `MeshLodBias` / `TextureLodBias`

**On ToonPreset / toon shader**

- `ShadowThreshold` / `ShadowSmoothness` / `ShadowColor` / `LitColor` (shader uniforms stay snake_case)
- `LightWrap` — `0` raw NdotL, `0.5` Half-Lambert
- `OuterShadowStrength` / offset / smoothness / color — second terminator band
- `DitherStrength` / `DitherScale` — ordered Bayer on the terminator only
- `CastShadowSoftness` — how the shadow map blends into the cel band
- `LightIntensity` / `AmbientStrength` / `AmbientMaxBlend` — 0 additive ambient, 1 URP-like max floor
- `RimStrength` / `SpecularStrength`
- `HairHighlightBlend` / `HairHighlightFresnel` — mask vs Kajiya-Kay mix and silhouette suppress

**On the outline shader**

- `outline_darken` — how dark the sampled texture becomes as ink
- `outline_saturation` — local color punch on the line
- `outline_depth_bias` — camera pull in meters (keep below thin-part thickness)

**Scene lighting** (`main.tscn`)

- One directional sun, Orthogonal shadows, max distance `24`, atlas `8192`, Ultra filter.
- Clear day backdrop: saturated blue procedural sky with a pale horizon, 1200 m grass-green toon ground (cool blue `shadow_color` for cast shadows), fog tinted to the horizon with `fog_sky_affect = 0.15` so the sky stays blue. The `stone` lookdev variant swaps in a light stone ground.
- Glow on, HDR threshold `1.0`, Screen blend, intensity `0.9`: with Linear tonemap the toon surfaces stay ≤ 1, so only emissive parts (Visions) and hot speculars bloom.
- PCSS (`light_angular_distance`) stays at `0` so the contact shadow does not crawl while the model rotates.
- Sun energy `0.45`: Godot's `LIGHT_COLOR` is `color × energy × π`, so with preset `LightIntensity = 0.7` the lit band lands at ≈ albedo (`0.45 × π × 0.7 ≈ 1`). The old `0.3` left the lit band at ~66 % albedo.
- Linear tonemap (`tonemap_mode = 0`) + `adjustment_saturation` (`1.1`). With the lit band at ≈ albedo, Filmic washed the painted colors and AgX desaturated them (`--lookdev` `legacy` variant keeps the old Filmic/0.3 look for A/B). Fog stays at density `0.0012` (denser wraps milk the dress terminator).

### Shadow ramp (Genshin-style)

Genshin tints the shadow side through a ramp texture with one row per material ID instead of a single shadow color. This project does the same:

- `CharacterLook.ShadowRampTex` — 256 × 32 PNG, 8 rows × 4 px. U = 0 is deep shadow, U = 1 is the terminator; the last ~15 % is lighter and more saturated (the warm band where light meets shadow). Null = presets keep their flat `ShadowColor`.
- Row (material ID) per surface: `ToonPreset.RampRow` (face 7, hair 1, cloth 2, metal 4, weapon 6), overridable by `LookSlot.RampRow`.
- Row per pixel: `LookSlot.MaterialIdTex` (R = id × 32, nearest, lossless, no mipmaps) for atlases that mix skin, cloth, gold and red.
- Shaping knobs on `ToonPreset`: `RampShadowWidth` (wrapped N·L span mapped across the ramp), `RampCastPosition` (U inside cast shadows / back-lit face), `RampStrength` (0 = flat color).

| ID | Row |
| ---: | --- |
| 0 | skin |
| 1 | hair |
| 2 | cloth light |
| 3 | cloth dark |
| 4 | metal / gold |
| 5 | accent (red) |
| 6 | neutral |
| 7 | face |

The ramps are authored in `tools/generate_shadow_ramps.py` (shared base rows + per-character overrides). The ID maps come from `tools/generate_material_id.py`. Raiden uses reviewed UV regions with local colour tests on the 1024×1024 atlases. Body and Dress have identical diffuse textures but different UV islands, so their ID maps differ. Edit the generator when changing these regions. Ganyu and Ayaka still use colour heuristics. Debug views `8` (ramp U), `9` (ramp colour) and `10` (material-ID palette) show the inputs.

### Metal matcap (Genshin MetalMap)

Pixels whose material ID (ramp row) equals `CharacterLook.MetalMaterialId` (4 = metal/gold) sample `MetalMatcapTex` with the view-space normal (`uv = n.xy·0.5+0.5`, v flipped) and multiply both cel bands by `mix(MetalDarkColor, MetalLightColor × MetalLightBoost, matcap)`, plus a tight stepped Blinn highlight in the lit band. Because the mask comes from the per-pixel ID maps, gold trims inside cloth atlases get it too. The matcap (`materials/textures/metal_matcap.png`, from `tools/generate_metal_matcap.py`) is a stylised sphere: soft core, a crisp reflection band, a darker lower band and a dark rim. Requires `ShadowRampTex` (the IDs come from the ramp setup). Debug view `11` shows mask × matcap; `--lookdev` framings `raiden_obi` / `ayaka_chest`, variants `nometal` / `metal_strong` / `metalmask`.

### Emission / glow parts

`LookSlot.EmissionSource`: `AlbedoAlpha` reads the diffuse alpha (Genshin stores the glow mask there — Ganyu's body alpha is 255 only on her Vision gem), `MaskTexture` reads R of `EmissionMaskTex`. `EmissionColor` × `EmissionStrength` (HDR, default `2.5`; slots use `3`) multiplies the albedo; a soft gate drops the low-value noise Genshin masks carry. Raiden and Ayaka have no such alpha, so `tools/generate_emission_mask.py` marks their Vision gems by colour inside UV circles (`looks/emission/`). Ganyu's diffuse imports keep `fix_alpha_border = false` so the alpha mask does not rewrite neighbouring RGB.

### Face shadow maps (baked)

`looks/face/{raiden,ganyu,ayaka}_face_shadow.png` are baked from the face mesh by `tools/godot/bake_face_map.gd` (contract: lit while `map > face_angle`, `face_angle = 2θ/π` for a light θ from head-forward toward head-right; the left side samples UV mirrored around `FaceMirrorAxis`). Per texel the bake stores the last light angle at which the (ellipsoid-blended) normal still faces the light, so a side light splits the face on the nose line and a front light leaves it lit.

The bake also estimates the **head frame** from the face UVs (posed heads are turned/tilted) and prints it as a `HeadAxes` basis. Raiden's head is turned ~31°, so `scenes/raiden-shogun.tscn` `HeadAxes` carries that basis. Ganyu/Ayaka heads are straight (root frame is fine).

```bash
$GODOT --path . --headless -s res://tools/godot/bake_face_map.gd -- \
    model=res://assets/ganyu/source/ganyu.fbx tex=Face_Diffuse \
    out=res://looks/face/ganyu_face_shadow.png blend=0.75
```

The previous hand-made `looks/raiden_face_shadow.png` did not line up with the face UVs (its nose sat between the eyes); it stays only for the `--lookdev` `facemap_old` A/B. The face preset ignores cast shadows (`CastShadowStrength = 0`): the shadow map cannot tell hair/nose self-shadow from the world, and on a face it reads as jagged noise.

### Face / neck continuity

Raiden's Body and Legs, Ganyu's Body, and Ayaka's Body slots bind the face map
through `FaceNeckBlendTex` (Raiden has neck geometry in both atlases). This data
texture projects the actual shared jaw boundary into the body atlas: R is the
blend weight, GB is the nearest facial UV folded to the right half. Head-space
position restores the correct side for the body's overlapping mirrored UVs.
The top of the neck uses facial lighting and face ramp row 7, then smoothly
returns to body shading and cast shadows below. The mask is restricted to skin
ID 0. Ganyu keeps its Body material-ID map and alpha emission; Ayaka keeps
Body row 0, separate Iris, and Cloth/metal emission. No source albedo, face map,
light, grade, or shader ramp contract is changed by these projections.

```bash
timeout -s INT 60 "$GODOT" --path . --headless -s res://tools/godot/bake_face_neck_blend.gd -- \
    "model=res://assets/raiden-shogun/source/raiden_shogun 2.glb" face=2_0.png body=2_2.png \
    out=res://looks/face/raiden_neck_blend.png width=0.6
timeout -s INT 60 "$GODOT" --path . --headless -s res://tools/godot/bake_face_neck_blend.gd -- \
    "model=res://assets/raiden-shogun/source/raiden_shogun 2.glb" face=2_0.png body=2_4.png \
    out=res://looks/face/raiden_neck_blend_legs.png width=0.6
timeout -s INT 60 "$GODOT" --path . --headless -s res://tools/godot/bake_face_neck_blend.gd -- \
    model=res://assets/ganyu/source/ganyu.fbx face=Face_Diffuse body=Body_Diffuse \
    out=res://looks/face/ganyu_neck_blend.png width=0.048 tolerance=0.00016
timeout -s INT 60 "$GODOT" --path . --headless -s res://tools/godot/bake_face_neck_blend.gd -- \
    model=res://assets/ayaka/source/Ayaka.glb face=Ayaka_面 body=Ayaka_肌 \
    out=res://looks/face/ayaka_neck_blend.png width=0.005714 tolerance=0.000019
timeout -s INT 60 "$GODOT" --path . --headless --editor --import
"$GODOT" --path . -- --lookdev "--lookdev-framings=raiden_face_neck_*,ganyu_face_neck_*,ayaka_face_neck_*" --lookdev-variants=ramp,noneckblend,neckblend,rampid
python3 tools/check_face_neck_seam.py
timeout -s INT 60 "$GODOT" --path . --headless -s res://tools/godot/check_face_neck_plane.gd
"$GODOT" --path . -- --lookdev --lookdev-framings=raiden_full,ganyu_full,ayaka_full --lookdev-variants=ramp,noneckblend,neckblend,albedo,albedo_noneckblend
python3 tools/check_face_neck_preservation.py
```

The seam checker excludes samples beside unrelated geometry where the depth compositor draws ink in final colour. It still checks the entire skin mask for transition gaps. The preservation check compares four historical Ganyu/Ayaka captures pixel for pixel. When the GPU or driver differs, use `--baseline-dir /path/to/pre-change/screenshots/lookdev` with an independent pre-change sweep from the same machine.

`width` and `tolerance` are in the imported model root's units. The three
widths above correspond to about 6 cm after the scales in `main.tscn` (Raiden
0.1, Ganyu 1.25, Ayaka 10.5). Keep the projection lossless, without mipmaps,
`source_color`, or automatic 3D compression. `noneckblend` reproduces the seam;
`neckblend` (debug 12) displays the weight. Below the band, normal body shading
and cast shadows return.

The neck bake and runtime center evaluate skin inverse binds and current bone
poses before measuring geometry. In this checkout Ganyu imports as rigid meshes;
Ayaka's GLB is skinned with a scaled, rotated armature, so raw surface arrays are
not world positions. The largest facial surface is selected by vertex count,
matching the binder (Ganyu's eye mesh has more triangles than the face).
The center is the midpoint of its head-right extremes, independent of world AABB.
Ayaka's **neck** projection uses the posed GLB used in the scene; its existing
**face-shadow** map remains baked from the UV-compatible FBX as explained above.

The numeric image check locates the face/skin boundary over the whole isolated
character, tests both sides × four light yaws for all three characters, high sun
for all three, and both low-camera views for Ganyu/Ayaka (34 cases). It requires
improvement against `noneckblend` without loosening the original colour limits.
Only a two-pixel silhouette/hull fringe is excluded from the internal mask-gap
check, because its coloured outlines are not data. `--characters ganyu ayaka`
limits the group; an image argument checks one framing. Raiden's existing low
views remain visual checks: their four-pixel colour pairs include painted
albedo variation and do not satisfy the relative-improvement metric.

`check_face_neck_plane.gd` exercises the binder on all three characters, checks
the facial UV symmetry plane, and samples vertices, edge midpoints and triangle
centers across every opted-in body surface to detect remote UV overlap outside
the 6 cm band. `check_face_neck_preservation.py` requires identical unlit A/B
images, no changes outside the mask plus eight pixels of MSAA/FXAA/glow fringe,
and exact agreement of the disabled path with preserved pre-fix captures.

See [validation evidence](docs/face-neck-validation.md) for before/after images,
measurements, logs and commands. Validation covers the demonstrated static pose
and directional sunlight in Forward+ on the real GPU. Head animation, blend
shapes, omni and spot lights have not been validated; the center is measured
when applying the look and stored in character-root space.

## Display / AA

Configured in `project.godot`:

- Stretch mode `canvas_items`, aspect `expand` (window resize friendly)
- MSAA 3D = 4x
- Screen-space AA = FXAA
- Directional shadow size `8192`, soft filter quality Ultra

The demo camera listens to viewport `SizeChanged` and reframes the character.

## Notes / limits

- Not a 1:1 Genshin recreation (painted face SDF + hair highlight mask are lookdev extracts, not official lightmaps; compositor outline is depth Sobel without `NeedsNormalRoughness`, which blacks out custom `light()`; the models carry no vertex colors, so the CUSTOM0 width mask is 1 everywhere for now).
- Opt-in by design: you choose which roots get the applicator + which look resource.
- Matching is still name/path based in the look table — the heuristics moved out of code into data.
- Very thin lace/alpha hair may need a dedicated cutout pass later; cutout is currently disabled globally to protect depth.
- Hull outline is per-mesh; the compositor (default on) adds character-masked screen-space depth edges. Hair/cloth/metal keep the hull for purple-tinted lines; face is excluded from the outline mask so internal face edges stay quiet.
- The weapon skips the hull. Do not write `DEPTH` from `genshin_toon.gdshader` — a fragment depth write disables MSAA coverage and stipples the whole character.
- Terminator dither is ordered Bayer on `shade` only (hair/cloth). It does not touch albedo. Face/metal/weapon stay at strength `0`.
