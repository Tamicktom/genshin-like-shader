# Genshin-like Shader

Godot 4.7 **.NET** project that explores a **Genshin Impact–inspired** character look: cel shading, rim light, and textured outlines.

The shader stack is **opt-in** and **data-driven**. Character shading lives in `CharacterLook` / `ToonPreset` resources. Nodes that use `ApplyCharacterLook.cs` bind albedo from the imported mesh and apply the first matching slot. Models without that script keep their original materials.

The [reference guide](docs/references.md) lists the sources and their limits. The [decision log](docs/decisions.md) explains the choices behind the current shader and which earlier approaches remain available for comparison. Both documents are in Brazilian Portuguese.

## Current state

| Piece | Status |
| --- | --- |
| Main scene | `scenes/main.tscn` — day sky, grass ground, glow, camera, character lineup |
| Outdoor reference | [Coastal garden](scenes/raiden_outdoor.tscn) — Raiden with a day/night cycle, local lights and a tea room |
| Indirect light | Sky, floor and lantern color on shaded surfaces. Press **Q** for the P4.2 comparison. |
| Color grade | Adaptive HDR finishing in the garden and studio. Press **G** to isolate its effect. |
| Demo characters | Raiden, Ayaka, Ganyu under `assets/` (lineup in `Characters`) |
| Look data | `looks/{raiden_shogun,ayaka,ganyu}.tres` + shared presets under `materials/presets/` |
| Toon shading | Applied via look tables on each character scene |
| Shadow ramp | Per-character ramp (`looks/ramps/`) + per-pixel material IDs (`looks/material_id/`) |
| Outline | Smoothed inverted hull with distance falloff and masked depth edges. Raiden also uses light-sensitive widths and one-sided contact lines. |
| Shadows | 8192 directional atlas, filtered local shadow maps and sole contact in both Raiden previews |
| Anti-aliasing | MSAA 4x + FXAA |
| Window | 1280×720, stretch `expand`, camera reframes on resize |

Engine: **Godot 4.7 .NET** (Forward Plus). Main scene is set in `project.godot`.

The demo characters slow-spin via `SpinY.cs` so lighting and outlines can be judged from every angle.

## Raiden outdoors

Build the .NET project, open [raiden_outdoor.tscn](scenes/raiden_outdoor.tscn) and press **F6**. The path, gate, lanterns, trees, flowers and distant islands are generated from a fixed seed in [scripts/outdoor](scripts/outdoor). The editor preview uses the same generator. The character shader, masking pass and outline compositor are shared with the studio. F5 still opens the lineup.

| Key | View | Daylight | Sunset |
| --- | --- | --- | --- |
| 1 | Full body and contact shadow | [Day](screenshots/lookdev/raiden_outdoor_ramp.png) | [Sunset](screenshots/lookdev/raiden_outdoor_sunset.png) |
| 2 | Face, hair and gold fittings | [Day](screenshots/lookdev/raiden_outdoor_bust_ramp.png) | [Sunset](screenshots/lookdev/raiden_outdoor_bust_sunset.png) |
| 3 | Wide view across the garden | [Day](screenshots/lookdev/raiden_outdoor_wide_ramp.png) | [Sunset](screenshots/lookdev/raiden_outdoor_wide_sunset.png) |
| 4 | Backlight from the right | [Day](screenshots/lookdev/raiden_outdoor_back_ramp.png) | [Sunset](screenshots/lookdev/raiden_outdoor_back_sunset.png) |

In both the garden and studio, **5** frames the [palm and grip](screenshots/lookdev/raiden_outdoor_palm_ramp.png), **6** the [whole sword](screenshots/lookdev/raiden_outdoor_sword_ramp.png) and **7** the [guard](screenshots/lookdev/raiden_outdoor_guard_ramp.png). Each pauses rotation and restores the starting pose while retaining the light. These views are opt-in for captures. Use the same suffixes with `raiden_studio` for the studio.

Press **K** for night, **X** to inspect the feet and **S** and **A** to toggle local shadows and ground contact. **G** toggles color grading. Press **E** to switch the sky, sea, fog and key light together. Press **T** to cycle through partial cover, full cover and open sky. Compare P4.0 with P3.9 using **P**, P3.8 using **J**, P3.7 using **M**, P3.6 using **N**, P3.5 using **V**, P3.4 using **B**, P3.3 using **C**, P3.2 using **O**, P3.1 using **H**, P2 using **F**, P1 using **L** or P0 using **D**. Press the same key again to return to P4.0. Drag with the left mouse button to orbit, use the arrows to move the sun and press **Space** to rotate Raiden. Keys 1–3 keep the current light direction. **R** restores the starting pose, camera and daylight.

The P2 fill samples the procedural sky and grass colour. The water, blossoms and grass stay still so each comparison has the same background. The garden is a visual reference with no gameplay collision.

```bash
"$GODOT" --path . res://scenes/raiden_outdoor.tscn -- --lookdev --lookdev-variants=ramp,sunset
"$GODOT" --path . res://scenes/raiden_outdoor.tscn -- --lookdev --lookdev-framings=raiden_outdoor_bust,raiden_outdoor_back --lookdev-variants=ramp,p1,sunset,sunset_p1,dbg_fill,dbg_sunrim
"$GODOT" --path . res://scenes/raiden_outdoor.tscn -- --lookdev --lookdev-framings=raiden_outdoor_palm,raiden_outdoor_sword,raiden_outdoor_guard --lookdev-variants=ramp,sunset,rampid,metalmask,comp_mask
timeout -s INT 30 "$GODOT" --path . -s res://tools/godot/check_character_mask.gd
```

## Raiden reference studio

Open [raiden_studio.tscn](scenes/raiden_studio.tscn) and press **F6**. F5 keeps the original lineup. The studio starts with a blue-grey backdrop and a cool key light at −53° yaw, 24° elevation and energy 0.45. Rotation starts paused.

| Control | Effect |
| --- | --- |
| 1 / 2 / 3 | [Portrait](screenshots/lookdev/raiden_studio_ramp.png) / [face](screenshots/lookdev/raiden_studio_face_ramp.png) / [full body](screenshots/lookdev/raiden_studio_full_ramp.png) |
| 4 | [Backlit face](screenshots/lookdev/raiden_studio_back_ramp.png) with the sun at 126° yaw and 18° elevation |
| 8 / 9 | [Braid](screenshots/lookdev/raiden_studio_braid_ramp.png) / [profile](screenshots/lookdev/raiden_studio_profile_ramp.png) in the starting pose |
| Arrow keys | Move the light horizontally or vertically |
| Left mouse drag | Orbit the camera |
| Space | Toggle turntable |
| E | Switch between the cool studio and [sunset](screenshots/lookdev/raiden_studio_face_sunset.png) without moving the sun |
| 0 | [Obi and gold loops](screenshots/lookdev/raiden_studio_obi_ramp.png) in the starting pose |
| T | Cycle through partial cover, full cover and open sky |
| Y | Start or pause the 48-second day/night cycle |
| K | Switch between midnight and noon |
| I | Enter or leave the open-front tea room |
| U | Toggle the nearby paper lantern manually until reset |
| X | Frame both shoes and pause the turntable |
| / | Frame the eyes and pause the turntable |
| . | Toggle P4.4 eye parallax at the current camera angle |
| S | Toggle local shadow maps |
| A | Toggle ground contact under both shoes |
| Q | Toggle P4.3 indirect light without changing the time or camera |
| , | Toggle P4.3.3 angular facial shading to compare with P4.3.2 |
| W | Switch back to P4.3.1 cheeks and nose, keeping the angular setting for when W is pressed again |
| Z | Toggle the side-light contour and return to P4.3 when off |
| G | Toggle P4.1 color grading at the current hour and camera angle |
| P | Compare the character against P3.9 under the same key and scenery |
| J | Compare P4.0 with [P3.8](screenshots/lookdev/raiden_studio_face_p38.png) at the same camera, light and cover |
| M | Compare P4.0 with [P3.7](screenshots/lookdev/raiden_studio_p37.png) at the same camera, light and cover |
| N | Compare P4.0 with [P3.6](screenshots/lookdev/raiden_studio_face_p36.png) at the same camera, light and cover |
| V | Compare P4.0 with P3.5 under the same cover |
| B | Compare P4.0 with [P3.4](screenshots/lookdev/raiden_studio_obi_p34.png) at the same camera and light |
| C | Compare P4.0 with [P3.3](screenshots/lookdev/raiden_studio_face_p33.png) at the same camera and light |
| O | Compare P4.0 with [P3.2](screenshots/lookdev/raiden_studio_obi_p32.png) at the same camera and light |
| H | Compare P4.0 with [P3.1](screenshots/lookdev/raiden_studio_face_p31.png) at the same camera and light |
| F | Compare P4.0 with [P2](screenshots/lookdev/raiden_studio_face_p2.png) at the same camera and light |
| L | Compare P4.0 with [P1](screenshots/lookdev/raiden_studio_face_p1.png) at the same camera and light |
| D | Compare P4.0 with [P0](screenshots/lookdev/raiden_studio_face_p0.png) |
| R | Restore the initial camera, lighting, pose and P4.4 with eye parallax, facial shading, indirect light, shadows, contact, full grading and automatic lighting |

The first four views run by default in `LookdevSweep`. Choose the other views by name. Build the C# project and import assets before running from the CLI.

```bash
"$GODOT" --path . res://scenes/raiden_studio.tscn -- --lookdev --lookdev-variants=ramp,p0,p1,p2,p31,p32,p33,p34,p34_nocomp,dbg_finish,nosilk,p33_nocomp,dbg_hull,dbg_lines,nofill,nosunrim,sunset,sunset_p1,sunset_p2,dbg_detail,dbg_fill,dbg_sunrim,nocomp,nometal,dbg_slot,rampid,metalmask,shade,nofringe,dbg_face_light,nosheen,dbg_hair_light
"$GODOT" --path . res://scenes/raiden_studio.tscn -- --lookdev --lookdev-framings=raiden_studio_braid --lookdev-variants=ramp,nohairao,dbg_hair_light
"$GODOT" --path . res://scenes/raiden_studio.tscn -- --lookdev --lookdev-framings=raiden_studio_obi --lookdev-variants=ramp,p32,p33,p34,p35,sunset,sunset_p32,sunset_p33,sunset_p34,sunset_p35,dbg_outfit_ao,dbg_finish,dbg_specular
"$GODOT" --path . res://scenes/raiden_studio.tscn -- --lookdev --lookdev-framings=raiden_studio_obi_side,raiden_studio_obi_backlight --lookdev-variants=dbg_specular
"$GODOT" --path . res://scenes/raiden_studio.tscn -- --lookdev --lookdev-framings=raiden_studio_palm --lookdev-variants=dbg_finish
python3 tools/check_raiden_studio.py
```

The test samples fixed regions at 1280×720 for both irises, bangs, sleeve, skin and the gold clasp. It verifies that the rim follows the light across the head, the iris stays stable, and sunset fill changes the shaded cheek more than the lit one. Use `raiden_studio`, `raiden_studio_face`, `raiden_studio_full` and `raiden_studio_back` to select views. Run `legacy` and `stone` in the main scene, which owns the procedural sky and ground.

Regenerate diagnostics made before the compositor toggle fix. Neutral captures bypass the entire depth compositor. The `nocomp` variants disable its lines while retaining the grade. Both keep the material hull active. `check_band_separation.py` requires the matching `shade` capture to identify lit and shadowed samples independently of their final brightness.

### Raiden's eye parallax (P4.4)

In the studio or garden press **/** to frame the eyes. Drag horizontally or vertically with the left mouse button, then press **period** to compare with P4.3.3 at the same angle. The sidebar has **Olhos** and **P4.4 · Paralaxe dos olhos**. Press **R** to reset.

| Camera | P4.3.3 | P4.4 | Layer diagnostic |
| --- | --- | --- | --- |
| Frontal | [Before](screenshots/lookdev/raiden_studio_eyes_p433.png) | [After](screenshots/lookdev/raiden_studio_eyes_ramp.png) | [View 28](screenshots/lookdev/raiden_studio_eyes_dbg_eyes.png) |
| +45° | [Before](screenshots/lookdev/raiden_studio_eyes_45_p433.png) | [After](screenshots/lookdev/raiden_studio_eyes_45_ramp.png) | [View 28](screenshots/lookdev/raiden_studio_eyes_45_dbg_eyes.png) |

Only Raiden's Iris slot enables `EyeParallax`. The [shader](shaders/genshin_toon.gdshader) shifts the existing pupil and two reflections along each iris plane as the camera turns. The effect fades near profile. The UV regions, disk normals and close-up framing assume the supplied mesh and static pose. See the [decision and limitations](docs/decisions.md#p44).

View 28 shows the iris in red, pupil in green and reflections in blue. The `eyes*` sweep varies camera yaw and pitch. The `side_sun` shot keeps the +25° camera and changes the sun. The test expects 1280 × 720.

```bash
"$GODOT" --path . res://scenes/raiden_studio.tscn -- --lookdev '--lookdev-framings=raiden_studio_eyes*' --lookdev-variants=ramp,p433,dbg_eyes,dbg_eyes_p433
python3 tools/check_eye_parallax.py
```

### Raiden's angular facial shadow (P4.3.3)

Press **2** in the studio. Set **Sol — Elevação** to 35° and **Sol relativo ao rosto** to 67°, 90° or 115°. The second slider follows the turntable. Zero lights the face from the front and positive angles light the right side of the frontal image. Press **comma** or toggle **P4.3.3 · Sombra angular** to compare with P4.3.2 in either preview. **W** and **Z** still select the earlier shapes. **R** restores production.

| Head-relative azimuth | P4.3.2 | P4.3.3 |
| --- | --- | --- |
| 67° | [Previous cheek](screenshots/lookdev/raiden_studio_angle_67_p432.png) | [Nose shadow and open cheek](screenshots/lookdev/raiden_studio_angle_67_ramp.png) |
| 90° | [Central cut](screenshots/lookdev/raiden_studio_angle_90_p432.png) | [Light below the eye](screenshots/lookdev/raiden_studio_angle_90_ramp.png) |
| 115° | [Lit cheek](screenshots/lookdev/raiden_studio_angle_115_p432.png) | [Backlit face](screenshots/lookdev/raiden_studio_angle_115_ramp.png) |

Only Raiden enables `AngularFaceShadow`. The alpha channel of `raiden_face_light.png` stores a full turn from front to back in her UV layout. The shader mirrors it by light side and compares against `clamp((1 - dot_f) / 2, 0.03, 0.97)` with a logistic slope of 100. The projected neck shares the lookup. The fixed albedo highlight and height-dependent underside remain. Run `python3 tools/generate_raiden_details.py` and reimport to rebuild the map.

The [Butteruni viewer](https://butteruni.github.io/2026/09/27/genshin-rendering-analysis/) and its [WebGL shader](https://butteruni.github.io/peanut/shaders.js) informed the angular response. The four targets approximate landmarks on a different face. They are not measurements of Raiden in the game. On the 35° frontal sweep, 7×7 patches first fell below half light at 78° on the lower cheek, 86° beside the nose, 98° below the eye and 106° on the opposite cheek. The test allows 3° around the respective estimates of 77°, 84°, 100° and 105°.

### Raiden's cheeks and nose (P4.3.2)

Turn off **P4.3.3** first, then press **W** to compare P4.3.2 with P4.3.1. **P4.3.2 · Bochechas e nariz** in the sidebar works in the studio and garden when the P4.3.1 face contour is enabled. **R** restores production.

The cheek threshold follows a gentle arc. The nose affects the central contour in side light, so its shape no longer repeats across the cheek. The painted highlight in the original albedo remains visible. The shader keeps the moving shadow below the tip and omits the extra specular spot.

| Angle | P4.3.1 | P4.3.2 |
| --- | --- | --- |
| 60° | [Before](screenshots/lookdev/raiden_studio_turn_60_p431.png) | [Open cheek](screenshots/lookdev/raiden_studio_turn_60_p432.png) |
| 65° | ![Previous cut](screenshots/lookdev/raiden_studio_turn_65_p431.png) | ![Smooth cheek](screenshots/lookdev/raiden_studio_turn_65_p432.png) |
| 115° | ![Previous rear sweep](screenshots/lookdev/raiden_studio_turn_115_p431.png) | ![Revised rear sweep](screenshots/lookdev/raiden_studio_turn_115_p432.png) |
| 120° | [Before](screenshots/lookdev/raiden_studio_turn_120_p431.png) | [Narrower lit edge](screenshots/lookdev/raiden_studio_turn_120_p432.png) |

### Raiden's facial shadow (P4.3.1)

In the studio press **2** for the face, then rotate the sun with the arrow keys. Press **Z** or use **P4.3.1 · Sombra facial** to compare with P4.3 under the same light. The garden shares this control. **R** restores the new shape. The option requires the face relief map introduced in P3.7.

| Light relative to the head | P4.3 | P4.3.1 |
| --- | --- | --- |
| 60° | ![Early cheek shadow](screenshots/lookdev/raiden_studio_turn_60_p43.png) | ![Open cheek](screenshots/lookdev/raiden_studio_turn_60_p431.png) |
| 90° | ![Previous nose outline](screenshots/lookdev/raiden_studio_turn_90_p43.png) | ![Central cut](screenshots/lookdev/raiden_studio_turn_90_p431.png) |
| 95° | ![Previous cutoff](screenshots/lookdev/raiden_studio_turn_95_p43.png) | ![Held side light](screenshots/lookdev/raiden_studio_turn_95_p431.png) |

In P4.3.1 and P4.3.2 the shader reads the painted cheek threshold as the sun approaches the side, holds a central contour from 80° to 100°, then reads the opposite cheek in reverse as the sun moves behind the head. The ramp follows the same boundary. Sun elevation still shapes the nose tip and the area under the jaw. The projected neck uses the same face UVs. These angles and the nose profile are artistic choices for Raiden's supplied pose and UVs. Only her look enables `FaceBands`, including in the lineup. The older lookdev variants retain their individual feature switches.

The older `turn_*` sweep holds elevation at 24° with positive angles lighting screen left. The frontal `angle_*` sweep uses the viewer convention and covers 55° through 125° in 1° increments at 35° elevation. The test measures cheek brightness in view 3, the motion of the nose boundary and both irises in the final color.

```bash
"$GODOT" --path . res://scenes/raiden_studio.tscn -- --lookdev '--lookdev-framings=raiden_studio_turn_*' --lookdev-variants=ramp,p432,p431,p43,shade,shade_p432,shade_p431,shade_p43,dbg_face_relief
"$GODOT" --path . res://scenes/raiden_studio.tscn -- --lookdev '--lookdev-framings=raiden_studio_angle_*' --lookdev-variants=shade
python3 tools/check_face_bands.py
```

### Indirect light (P4.3)

Press **Q** in either Raiden preview to compare with P4.2. Try **I** for the tea room or **K** for midnight, then move the lantern with **Distância lateral**. In **Shader & Lookdev**, **P4.3 · Luz indireta** remembers the chosen strength (0–200%) across toggles. **R** restores 100%. View **27** shows the added diffuse light at 4× before albedo and grading. The background remains visible.

| View | P4.2 | P4.3 | Indirect ×4 |
| --- | --- | --- | --- |
| Garden | ![Before](screenshots/lookdev/raiden_outdoor_bust_p42.png) | ![Daylight](screenshots/lookdev/raiden_outdoor_bust_ramp.png) | ![Sky and ground](screenshots/lookdev/raiden_outdoor_bust_dbg_bounce.png) |
| Tea room | ![Before](screenshots/lookdev/raiden_studio_face_interior_p42.png) | ![Warm fill](screenshots/lookdev/raiden_studio_face_interior.png) | ![Wood and paper](screenshots/lookdev/raiden_studio_face_interior_bounce.png) |
| Midnight | ![Before](screenshots/lookdev/raiden_outdoor_bust_night_p42.png) | ![Near lantern](screenshots/lookdev/raiden_outdoor_bust_night.png) | ![Lantern spill](screenshots/lookdev/raiden_outdoor_bust_night_bounce.png) |

The shader estimates reflected light from world-space normals and height. The studio uses its backdrop. The garden mixes the three central flagstones with 28% lawn in linear RGB. Entering the tea room gradually replaces the outdoor colors with paper and wooden boards. The lantern contribution falls off with distance to the floor below the surface. Cloth receives a broad transition independent of painted folds. Face and neck share an orientation weight to keep their seam stable.

This approximation assumes the preview turntable and a floor at Y = 0. It traces no secondary rays and does not sample arbitrary nearby geometry. The lineup defaults to zero strength. Older material comparisons share the scene's indirect light where scene lighting is enabled. Use the `*_p42` variants below to isolate this stage.

```bash
"$GODOT" --path . res://scenes/raiden_studio.tscn -- --lookdev --lookdev-framings=raiden_studio_face --lookdev-variants=ramp,p42,bounce_half,sunset,sunset_p42,interior,interior_p42,night,night_p42,dbg_bounce,interior_bounce,night_bounce,night_bounce_far,shade,shade_p42
"$GODOT" --path . res://scenes/raiden_outdoor.tscn -- --lookdev --lookdev-framings=raiden_outdoor_bust --lookdev-variants=ramp,p42,night,night_p42,dbg_bounce,interior_bounce,night_bounce,night_bounce_far,shade,shade_p42
python3 tools/check_indirect_light.py
timeout -s INT 60 "$GODOT" --path . --fixed-fps 60 -s res://tools/godot/check_lighting_cycle.gd
```

### Local shadows and ground contact (P4.2)

In the studio or garden, press **X** to inspect the feet, then **K** for night or **I** for the tea room. **S** controls the lantern shadows. **A** controls the contact under the soles. Turn both off to compare with P4.1 at the same hour. **R** restores both. Move the paper lantern with **Distância lateral** to change the shadow direction and reach.

| Scene | P4.1 | P4.2 |
| --- | --- | --- |
| Garden at night | ![Old path](screenshots/lookdev/raiden_outdoor_feet_night_p41.png) | ![Shadow on stone](screenshots/lookdev/raiden_outdoor_feet_night.png) |
| Tea room | ![Old floor](screenshots/lookdev/raiden_studio_feet_interior_p41.png) | ![Shadow on wood](screenshots/lookdev/raiden_studio_feet_interior.png) |

The movable lantern casts a shadow from the character onto the scene. A matching unshadowed fill illuminates the character separately to keep the painted fringe, face and neck stable. Both follow the same position, energy and range. The three stone lanterns exclude their closed housings from their shadow maps. The preview reserves visual layer 3 for those housings and 4 for character lighting. Layer 2 still supplies the outline mask.

[Ground contact](shaders/ground_contact.gdshaderinc) uses distances to the two soles measured in the supplied static pose. The rear heel gets a softer contact than the toe. The floor materials use the inverse character transform so the contact follows the turntable and disappears when the model is hidden. Animated foot bones and other poses would need updated anchors.

```bash
"$GODOT" --path . res://scenes/raiden_outdoor.tscn -- --lookdev --lookdev-framings=raiden_outdoor_feet --lookdev-variants=ramp,p41,night,night_p41,night_noshadows,night_nocontact,night_far,night_far_noshadows,interior,interior_p41,interior_noshadows
"$GODOT" --path . res://scenes/raiden_studio.tscn -- --lookdev --lookdev-framings=raiden_studio_feet,raiden_studio_face --lookdev-variants=ramp,p41,night,night_p41,night_noshadows,night_nocontact,interior,interior_p41,interior_noshadows
python3 tools/check_ground_shadows.py
timeout -s INT 60 "$GODOT" --path . --fixed-fps 60 -s res://tools/godot/check_lighting_cycle.gd
```

### Scene color grade (P4.1)

Press **G** to switch the grade on and off in the studio or garden. The **P4.1 · Cor da cena** control in **Shader & Lookdev** preserves the selected strength across toggles. **R** restores 100%. The material buttons through P4.0 keep the same grade on both sides of each comparison. Choose P4.0 and turn off grading, local shadows, contact and indirect light to see the original P4.0 output. The lineup and diagnostic views bypass grading.

| View | P4.0 | P4.1 |
| --- | --- | --- |
| Garden | ![Original garden](screenshots/lookdev/raiden_outdoor_bust_p40.png) | ![Graded garden](screenshots/lookdev/raiden_outdoor_bust_ramp.png) |
| Sunset | ![Original face](screenshots/lookdev/raiden_studio_face_sunset_p40.png) | ![Graded face](screenshots/lookdev/raiden_studio_face_sunset.png) |
| Night | ![Original night](screenshots/lookdev/raiden_outdoor_wide_night_p40.png) | ![Graded night](screenshots/lookdev/raiden_outdoor_wide_night.png) |

[The compositor](shaders/toon_outline.glsl) works in linear HDR after the outlines and before glow. It uses the current light palette for warm highlights and cool shadows, compresses bright colors with a shared RGB scale and preserves strong emissions. The center sample of the character mask protects Raiden from the background vignette and the extra aerial perspective on distant scenery. The latter runs only in the garden.

Render matched 1280×720 frames with the same light direction. The test measures red clipping in a fixed cheek patch, skin and iris response, the paper screens, the lantern core and the distant gate. The clock test also checks the grade toggle and reset.

```bash
"$GODOT" --path . res://scenes/raiden_studio.tscn -- --lookdev --lookdev-framings=raiden_studio_face --lookdev-variants=ramp,p40,grade_half,sunset,sunset_p40,night,night_p40,interior,interior_p40
"$GODOT" --path . res://scenes/raiden_outdoor.tscn -- --lookdev --lookdev-framings=raiden_outdoor_wide,raiden_outdoor_bust --lookdev-variants=ramp,p40,sunset,sunset_p40,twilight,twilight_p40,night,night_p40,interior,interior_p40
python3 tools/check_color_grade.py
timeout -s INT 60 "$GODOT" --path . --fixed-fps 60 -s res://tools/godot/check_lighting_cycle.gd
```

### Raiden environment lighting (P4.0)

In either scene, press **Y** to animate the key and the palette. Drag **Hora do dia** to pause at a specific hour. The slider and the **E** and **K** presets preserve the current light direction for comparisons. Both dawn and dusk pass through the sunset palette. The garden updates sky, fog, sea, plants and three stone lanterns together.

| Sunset | Twilight | Night | Tea room |
| --- | --- | --- | --- |
| ![Sunset](screenshots/lookdev/raiden_outdoor_wide_sunset.png) | ![Twilight](screenshots/lookdev/raiden_outdoor_wide_twilight.png) | ![Night](screenshots/lookdev/raiden_outdoor_wide_night.png) | ![Interior](screenshots/lookdev/raiden_outdoor_wide_interior.png) |

The nearby lantern comes on automatically at night and indoors. **U** overrides it until **R** restores automatic lighting. Move the lamp sideways with **Distância lateral**. The garden lanterns have their own schedule. All four lanterns use range attenuation and support local shadows. The room replaces the garden for inspection, and its roof casts a directional shadow sampled by the head probe.

The character gets one ambient contribution with a cooler night tint or warmer interior fill. Local diffuse light uses continuous attenuation with a soft peak, a common skin response across the face and neck, and no extra contribution on the iris. The directional light retains control of the shadow bands, rim and highlights. **P** disables the new character fill adjustment and local response while keeping the same environment. Debug 26 isolates the local contribution before albedo.

| Lantern off | 2.25 m | 1.15 m | Local diffuse |
| --- | --- | --- | --- |
| ![Off](screenshots/lookdev/raiden_studio_face_night_nolamp.png) | ![Far](screenshots/lookdev/raiden_studio_face_night_far.png) | ![Near](screenshots/lookdev/raiden_studio_face_night.png) | ![Debug 26](screenshots/lookdev/raiden_studio_face_dbg_local.png) |

Run these windowed at 1280×720. The clock check uses a fixed frame rate to verify the light direction and lamp state after one complete cycle in each scene.

```bash
"$GODOT" --path . res://scenes/raiden_studio.tscn -- --lookdev --lookdev-framings=raiden_studio_face --lookdev-variants=ramp,p39,night,night_shade,shade,night_p39,night_nolamp,night_far,night_outside,dbg_local,interior,interior_nolamp,interior_cover,interior_night
"$GODOT" --path . res://scenes/raiden_outdoor.tscn -- --lookdev --lookdev-framings=raiden_outdoor_wide --lookdev-variants=ramp,sunset,twilight,night,night_nolamp,interior,interior_night
python3 tools/check_environment.py
timeout -s INT 60 "$GODOT" --path . --fixed-fps 60 -s res://tools/godot/check_lighting_cycle.gd
```

### Raiden hair and gold reflections (P3.9)

In the studio, press **2** for the fringe, **4** for backlight, **8** for the braid and **0** for the clasp. Select P3.8 and P3.9 in the sidebar to compare the two versions. **E** changes the palette. The `_fringe_side` capture moves the camera around the head while keeping the light fixed.

| Region | P3.8 | P3.9 | Debug 25 |
| --- | --- | --- | --- |
| Fringe | [Before](screenshots/lookdev/raiden_studio_face_p38.png) | [After](screenshots/lookdev/raiden_studio_face_ramp.png) | [Strokes](screenshots/lookdev/raiden_studio_face_dbg_reflections.png) |
| Clasp | [Before](screenshots/lookdev/raiden_studio_obi_p38.png) | [After](screenshots/lookdev/raiden_studio_obi_ramp.png) | [Band and glint](screenshots/lookdev/raiden_studio_obi_dbg_reflections.png) |

Raiden enables `LookSlot.RefinedReflections` on Hair, HairAccessory and Metal. The [head map](looks/details/raiden_head.png) stores the second hair pattern in the blue channel on UV islands separate from the eyes. Broad strokes alternate with fine catches. The moving strand highlight is concentrated around these strokes on the crown. The braid retains its existing occlusion. Regenerate the map with `python3 tools/generate_raiden_details.py` and reimport it in Godot.

On polished accessory gold, a wider reflection lifts the dark facets while a tighter highlight follows the half-vector. The original painted seams remain visible. The material ID and finish mask exclude the emblem and fabric. Debug 25 shows the hair pattern in red, the broad reflection in green and the sharp glint in blue. Debug 21 still shows the combined gold reflection. These controls are calibrated to the supplied Raiden atlas and static pose.

```bash
"$GODOT" --path . res://scenes/raiden_studio.tscn -- --lookdev --lookdev-framings=raiden_studio_face,raiden_studio_obi --lookdev-variants=ramp,p38,sunset,sunset_p38,dbg_reflections,dbg_finish
"$GODOT" --path . res://scenes/raiden_studio.tscn -- --lookdev --lookdev-framings=raiden_studio_back,raiden_studio_fringe_side --lookdev-variants=ramp,p38,dbg_reflections
python3 tools/check_reflections.py
```

### Raiden cloth shadow control (P3.8)

Press **1** in the studio for the hanging sleeve or **0** for the sash. In the garden use **2** or **0**. Choose P3.7 and P3.8 in the sidebar to compare them with the same lighting. Move the sun with the arrow keys and use **E** for sunset. The **Sombra da roupa** slider scales the painted offset from 0× to 2×. **R** restores 1×.

| Region | P3.7 | P3.8 | Applied bias |
| --- | --- | --- | --- |
| Sleeve | [Before](screenshots/lookdev/raiden_studio_p37.png) | [After](screenshots/lookdev/raiden_studio_p38.png) | [Debug 24](screenshots/lookdev/raiden_studio_dbg_cloth_shadow.png) |
| Sash | [Before](screenshots/lookdev/raiden_studio_obi_p37.png) | [After](screenshots/lookdev/raiden_studio_obi_p38.png) | [Debug 24](screenshots/lookdev/raiden_studio_obi_dbg_cloth_shadow.png) |

The [linear control map](looks/details/raiden_cloth_shadow.png) is bound through `LookSlot.ClothShadowTex` on Raiden’s Body slot. Red extends the shadow under the arm, along the hem and under the overlapping sash. Green extends the light across the embroidered panel and the raised fold. Equal channels cancel. Unbound slots keep the original cut.

The directional light shifts the threshold by `0.12 × (R − G) × cloth_shadow_strength × cast_shade` on cloth rows 2, 3 and 5. The diffuse cut, shadow ramp and optional outer band share this threshold. Fully cast shadows receive zero bias. The contact, finish and emission masks remain independent. Debug 24 shows the applied bias after masking. The painted regions follow the supplied UV layout and have been checked in the static pose.

Edit `cloth_shadow()` in [the generator](tools/generate_raiden_details.py) to reshape the folds. Run `python3 tools/generate_raiden_details.py` and reimport in Godot. Use lossless compression and disable mipmaps for this control map.

```bash
"$GODOT" --path . res://scenes/raiden_studio.tscn -- --lookdev --lookdev-framings=raiden_studio,raiden_studio_obi --lookdev-variants=p38,p37,sunset_p38,sunset_p37,shade,shade_p37,dbg_cloth_shadow
"$GODOT" --path . res://scenes/raiden_studio.tscn -- --lookdev --lookdev-framings=raiden_studio_cloth_side,raiden_studio_cloth_front --lookdev-variants=shade
"$GODOT" --path . res://scenes/raiden_studio.tscn -- --lookdev --lookdev-framings=raiden_studio_obi_cover --lookdev-variants=p38,p37
python3 tools/check_cloth_shadow.py
```

### Raiden facial lighting and sun elevation (P3.7)

Press **2** in the studio and move the sun with **↑** and **↓**. Compare the [low sun](screenshots/lookdev/raiden_studio_sun_12_ramp.png) and [high sun](screenshots/lookdev/raiden_studio_sun_72_ramp.png) at the same azimuth. The shadow below the nose deepens and the contact shadow climbs the chin. Press **4** and toggle **W** to inspect the previous glint in backlight.

[Raiden’s relief map](looks/details/raiden_face_relief.png) stores the P4.3.2 cheek threshold in red and the P4.3.1 threshold in alpha. [P4.3.3](docs/decisions.md#p433) reads its angular threshold from the alpha channel of [the face lighting map](looks/details/raiden_face_light.png). The relief map still stores the legacy nose highlight in green and the underside shadow in blue. These last two signals use unmirrored UVs. Keep the texture lossless with alpha border repair off because alpha contains lighting data. Only Raiden uses this map, which is tuned to the supplied UVs and static pose.

Regenerate the map with `python3 tools/generate_raiden_details.py` and reimport it in Godot. [Debug 23](screenshots/lookdev/raiden_studio_sun_72_dbg_face_relief.png) shows the resulting shadow in red, highlight in green and elevation weight in blue. The regression checks seven views at 1280×720.

```bash
"$GODOT" --path . res://scenes/raiden_studio.tscn -- --lookdev "--lookdev-framings=raiden_studio_face,raiden_studio_front,raiden_studio_back,raiden_studio_sun_*,raiden_studio_cover" --lookdev-variants=ramp,p431,p36,dbg_face_relief,dbg_face_relief_p431
python3 tools/check_face_relief.py
```

### Raiden in the shade (P3.6)

In the studio or garden press **2**, then **T** twice for full cover. Select **P3.5** and **P3.6** in the sidebar to compare them. The test uses `noheadshadow` and `sunset_noheadshadow` to isolate the probe with current facial lighting. A third **T** clears the roof. **R** also resets the pose and light. The roof casts shadows only. The partial setting places its edge at the head for the default daylight angles. Moving the sun then moves the shadow across the character.

| P3.5 under cover | P3.9 under cover | Partial cover | Open sky |
| --- | --- | --- | --- |
| [Day](screenshots/lookdev/raiden_studio_cover_p35.png) | [Day](screenshots/lookdev/raiden_studio_cover_ramp.png) | [Day](screenshots/lookdev/raiden_studio_partial_ramp.png) | [Day](screenshots/lookdev/raiden_studio_face_ramp.png) |
| [Sunset](screenshots/lookdev/raiden_studio_cover_sunset_p35.png) | [Sunset](screenshots/lookdev/raiden_studio_cover_sunset.png) | [Sunset](screenshots/lookdev/raiden_studio_partial_sunset.png) | [Sunset](screenshots/lookdev/raiden_studio_face_sunset.png) |

Raiden opts in with `CharacterLook.HeadShadowStrength = 1`. Zero skips the probe. [HeadSunProbe](scripts/HeadSunProbe.cs) measures how much of the directional light at `OutlineLightPath` reaches a disk centered on the largest face surface. It tests 21 segments against visible shadow casters, respecting their layers and excluding characters with `ApplyCharacterLook`. The segments extend to the sun's shadow distance. The probe caches results in mesh space, filters live motion with a 45 ms time constant and snaps on lookdev cuts.

The [shader](shaders/genshin_toon.gdshader) uses this coverage on the face and fades it through the existing neck weight into the body's shadow map. It retains a small amount of the cheek drawing and leaves the dedicated irises alone. [Debug 22](screenshots/lookdev/raiden_studio_cover_neck_r_dbg_head_shadow.png) shows the applied weight. White marks full cover. Use [the garden](screenshots/lookdev/raiden_outdoor_cover_ramp.png) for an outdoor check.

This is a single-sun approximation for the supplied rigid pose. It uses CPU triangles from opaque `MeshInstance3D` scenery, including shadow-only meshes without colliders. It does not evaluate alpha cutouts, shader displacement, skinned motion or MultiMesh instances. Thin occluders give a partial tint across the head. The ordinary shadow map still draws detailed shadows on clothing and hair.

```bash
"$GODOT" --path . res://scenes/raiden_studio.tscn -- --lookdev --lookdev-framings=raiden_studio_face,raiden_studio_back,raiden_studio_partial,raiden_studio_cover --lookdev-variants=ramp,p35,sunset,sunset_p35,noheadshadow,sunset_noheadshadow,dbg_head_shadow
python3 tools/check_head_shadow.py
timeout -s INT 30 "$GODOT" --path . --headless --fixed-fps 60 -s res://tools/godot/check_head_shadow.gd
"$GODOT" --path . res://scenes/raiden_studio.tscn -- --lookdev --lookdev-framings=raiden_studio_cover_neck_r,raiden_studio_cover_neck_l --lookdev-variants=ramp,noneckblend,neckblend,rampid,dbg_head_shadow
for side in r l; do python3 tools/check_face_neck_seam.py "screenshots/lookdev/raiden_studio_cover_neck_${side}_ramp.png"; done
```

### Raiden silk, matte cloth and gold (P3.5)

Select P3.4 and P3.5 in the studio or garden sidebar. Use **1** in the studio for the sleeve and **0** in either scene for the sash. Move the camera with the mouse and the key with the arrows. Compare [p34](screenshots/lookdev/raiden_studio_obi_p34.png) with [p35](screenshots/lookdev/raiden_studio_obi_p35.png) or [sunset_p34](screenshots/lookdev/raiden_studio_obi_sunset_p34.png) with [sunset_p35](screenshots/lookdev/raiden_studio_obi_sunset_p35.png).

- Body and Dress use `LookSlot.Finish = Fabric`. The woven highlight stretches along the mesh tangent, follows the light and view half-vector, and fades in occluded folds. The embroidery, dark bodice and red backing receive a weaker, broader reflection. The cloth controls apply to ramp rows 2, 3 and 5.
- Metal and HairAccessory use `Accessory`. Only the metal ID takes the new gold response. The matcap supplies a wide warm band, the direct light adds a tighter glint, and the existing polish map controls contrast. Skin, iris, hair and the glowing emblems keep their own shading.
- [Debug 20](screenshots/lookdev/raiden_studio_dbg_finish.png) (`dbg_finish`) maps gold to red, silk to green and matte cloth to blue. [Debug 21](screenshots/lookdev/raiden_studio_obi_dbg_specular.png) (`dbg_specular`) shows the active lobes in those channels before tint and intensity. Use `nosilk` to remove the silk lobe and `nogoldfinish` to restore the previous gold response.
- The optional [side view](screenshots/lookdev/raiden_studio_obi_side_dbg_specular.png) moves the camera only. The [backlit view](screenshots/lookdev/raiden_studio_obi_backlight_dbg_specular.png) moves the sun only. Their framing suffixes also work outdoors.

The studio regression checks the sleeve split, matte backing, camera and light response, gold contrast in daylight and sunset, and the protected palm and emblem. Rebuild the controls with the P1 generator below after changing the atlas layout.

### Raiden outlines (P3.4)

In the studio or garden, select [P3.3](screenshots/lookdev/raiden_outdoor_bust_p33.png) and [P3.4](screenshots/lookdev/raiden_outdoor_bust_p34.png) in the sidebar. The sweep pairs are `p33` / `p34` and `sunset_p33` / `sunset_p34`. Select **2** in the studio, then **4** to move the key across the same silhouette. Use **R** to restore daylight.

- The [hull](shaders/genshin_outline.gdshader) uses the sun direction, projected normal and per-slot `LineWeight`. Lit edges taper while shaded edges thicken. Skin, hair, gold and cloth take different ink colours from the ramp IDs and local albedo. A small depth setback keeps the shell behind two-sided panels.
- The [compositor](shaders/toon_outline.glsl) measures depth changes across opposite neighbours. It shades the nearer side of a fold and reduces the second stroke at large jumps. The mask camera writes coverage in alpha and marks styled surfaces in red. The red channel also suppresses the far-side white highlight there. Other characters keep their previous edge treatment. Reserve the dedicated mask layer for this camera.
- [Debug 19](screenshots/lookdev/raiden_studio_dbg_hull.png) (`dbg_hull`) shows the hull in white. [Depth comparison](screenshots/lookdev/raiden_studio_dbg_lines.png) (`dbg_lines`) shows the original Sobel response in red and the new contact response in green. Use `p33_nocomp` and `p34_nocomp` to compare the two hulls alone.
- Enable `CharacterLook.UseLineStyle` to opt in. The default `ApplyCharacterLook.OutlineLightPath` points to `../../Sun`. Without a directional light the hull keeps a neutral weight. The contact pass requires the character mask.

The studio regression checks the line widths on opposite locks, the change in edge coverage around the crown, contacts on the collar and bow, and clean interiors on the skirt, eyes and cheek.

### Raiden outfit contacts (P3.3)

In the studio or garden, press **0** to frame the obi. Select P3.3 and P3.2 in the sidebar to isolate the contact shading. Compare [p33](screenshots/lookdev/raiden_studio_obi_p33.png) with `p32` in daylight or [sunset_p33](screenshots/lookdev/raiden_studio_obi_sunset_p33.png) with [sunset_p32](screenshots/lookdev/raiden_studio_obi_sunset_p32.png). [Debug view 18](screenshots/lookdev/raiden_studio_obi_dbg_outfit_ao.png) (`dbg_outfit_ao`) shows the effective weight. The studio test checks the collar, cuff and bow, the falloff below the belt, and preservation of the embroidery, skin, hair flower, gold glints and glowing emblem.

Only Raiden's Body, Metal and Dress slots bind `OutfitAoTex`. The [outfit bake](tools/godot/bake_raiden_outfit.gd) uses the [same UV sampler](tools/godot/uv_occlusion.gd) as the hair. Each sample combines short and broad contacts from 28 rays reaching 4.6 cm at the reference scale. On the double-sided skirt, R covers the front and G the lining. The bake fades out below the belt and excludes the flower that shares the skirt atlas. The shader skips skin rows, applies two soft bands to diffuse colour and reduces the weight on gold. Specular highlights and emission have separate paths. Adjust `outfit_ao_strength` in the shader to tune the overall effect.

The maps follow the supplied rigid pose. Rebuild them after changing the pose, geometry or UVs. Keep the imports linear, lossless and free of mipmaps.

```bash
timeout -s INT 180 "$GODOT" --path . --headless -s res://tools/godot/bake_raiden_outfit.gd
"$GODOT" --path . --headless --import
```

### Raiden hair lighting (P3.2)

Compare `p32` with `p31` or `sunset_p32` with `sunset_p31` to isolate the hair shader. In the studio and garden press **8** for the braid or **9** for the profile.

Only the Hair slot binds `HairLightTex`. The shader uses the blue channel of the current albedo for violet streaks and the existing broken strokes for specular detail. This removes the [old rectangular reflection](screenshots/lookdev/raiden_outdoor_profile_p31.png) on the [temple](screenshots/lookdev/raiden_outdoor_profile_ramp.png). The secondary highlight responds to the light and camera through the strand direction and half-vector.

[Debug view 17](screenshots/lookdev/raiden_studio_face_dbg_hair_light.png) shows local occlusion in red, tint weight in green and the crown band in blue. `nohairao` isolates contact between locks and `nosheen` isolates the added reflection. Both leave the face and ornaments on their own materials.

The [hair bake](tools/godot/bake_raiden_hair.gd) casts 28 short rays per surface sample against the rigid hair, scalp and head ornaments. It derives the gradients from distance below the crown along the head's up axis. The map follows the UVs and assumes the supplied pose. It does not recompute contact for moving locks. Rebuild it after changes to the mesh or its UVs and import as linear lossless data with mipmaps disabled.

```bash
timeout -s INT 90 "$GODOT" --path . --headless -s res://tools/godot/bake_raiden_hair.gd
"$GODOT" --path . --headless --import
```

### Raiden face lighting (P3.1)

Compare `p31` with `p2` or `sunset_p31` with `sunset_p2` to isolate the face changes. In the studio or garden select **P3.1 Rosto** in the sidebar, press **2** for the close view and move the key with the arrows. Choose **P2 Cena** for the earlier facial shading. The [diagnostic view](screenshots/lookdev/raiden_studio_face_dbg_face_light.png) is available as `dbg_face_light` (16).

Raiden opts in via `CharacterLook.FaceLightTex`. Regenerate `looks/details/raiden_face_light.png` with the same script as the P1 maps below. Its layout is specific to the current hairstyle and face atlas. The fringe follows the head and light direction. Deforming the hair independently would require a new projection.

| Map channel | Function |
| --- | --- |
| R | The fringe silhouette stays in unmirrored face UVs. The shader offsets it toward the sun in head space and fades it in backlight. Compare against `nofringe`. |
| G | Fixed lid and jaw contact continues across the existing neck projection. |
| B | Mirrored angular threshold for the cheek, bridge and nose tip. P1's fade preserves the original jaw boundary. |

Debug view 16 shows the projected fringe in red, fixed contact in green and upper iris occlusion in blue. The iris uses the P1 eye mask, preserving the lower crescent and catchlights. The face keeps geometric self-shadow disabled.

### Scene lighting (P2)

Raiden opts in through the **Scene Lighting** fields on her `ApplyCharacterLook` instance. In the lineup, `FillSky` references the procedural sky and `FillSurface` references the ground material. In the studio, the paper material supplies both colours. Other characters keep the preset lighting when `FillSurface` is empty.

The shader blends skylight and ground bounce according to the world-space normal. It uses a fixed blend for skin to preserve the face drawing and jaw transition. Scene fill leaves the iris unchanged. The directional rim follows the projected light vector and fades on occluded surfaces and front-facing areas. This is a stylised two-colour approximation of indirect light. Nearby objects do not contribute bounce.

| Control | A/B variant | Diagnostic |
| --- | --- | --- |
| `FillStrength` | `nofill` | `dbg_fill` (14) shows the ambient floor before albedo |
| `SunRimStrength` | `nosunrim` | `dbg_sunrim` (15) shows the directional mask |

`p2` enables scene fill and directional rim. `p1` disables both lighting changes. In the studio and garden, `sunset_p2` and `sunset_p1` compare them under the same warm key and violet sky. The `albedo` views disable scene lighting and detail controls.

The character mask follows the current viewport camera immediately before drawing. When an editor camera override changes the rendered view without switching the active node, the compositor skips its screen-space pass until the views match again. The material hull remains active.

### Raiden lighting details (P1)

`p0` disables both scene lighting and the optional `LookSlot.Detail` controls. The [dbg_detail capture](screenshots/lookdev/raiden_studio_dbg_detail.png) shows the raw RGB masks in debug view 13.

| Map in `looks/details` | Slot mode | Channels |
| --- | --- | --- |
| `raiden_face.png` | Face | R sets the directional shadow threshold across the cheek and nose. G blends it into the original bake and falls to zero before the jaw. B defines the nose highlight. All three follow the light-side mirror. |
| `raiden_head.png` | Iris | B darkens the upper iris, lifts the lower crescent and isolates the catchlights. The pupil has its own neutral UV island. |
| `raiden_head.png` | Surface | R stores the original hair strokes and B stores P3.9 strokes outside the iris islands. G controls the polish on metal fittings. |
| `raiden_body.png` | Surface | R selects finish coverage. G controls polish on metal ID 4. B blends matte fabric into silk. Body and Dress share the 256×256 map. |
| `raiden_weapon.png` | Surface | G controls polish on the guard, gold lines and studs. The grip has no generic Fresnel or specular band. |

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

`LookSlot.EmissionSource`: `AlbedoAlpha` reads the diffuse alpha (Genshin stores the glow mask there — Ganyu's body alpha is 255 only on her Vision gem), `MaskTexture` reads R of `EmissionMaskTex`. `EmissionColor` × `EmissionStrength` (HDR, default `2.5`; slots use `3`) multiplies the albedo; a soft gate drops the low-value noise Genshin masks carry. Raiden and Ayaka have no such alpha, so `tools/generate_emission_mask.py` marks their Vision gems by colour inside UV circles (`looks/emission/`). The same generator writes `looks/emission/raiden_weapon.png` for the blade and violet inlays. The material ID map confines metallic reflection to the warm trim. Ganyu's diffuse imports keep `fix_alpha_border = false` so the alpha mask does not rewrite neighbouring RGB.

### Face shadow maps (baked)

`tools/godot/bake_face_map.gd` bakes `looks/face/{raiden,ganyu,ayaka}_face_shadow.png` from each face mesh. Each texel stores the last angle at which the ellipsoid-blended normal faces the light. The basic comparison lights a texel while `map > face_angle`, with `face_angle = 2θ/π` for a light θ from head-forward toward head-right. The left side mirrors UVs around `FaceMirrorAxis`. Raiden's P4.3.1 mode remaps this angle and uses a shared central contour near side light. Debug view 6 shows the remapped threshold. Use view 3 to inspect the resulting shadow.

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

- Not a 1:1 Genshin recreation (painted face SDF + hair highlight mask are lookdev extracts, not official lightmaps; compositor uses depth differences without `NeedsNormalRoughness`, which blacks out custom `light()`; the models carry no vertex colors, so the CUSTOM0 width mask is 1 everywhere for now).
- Opt-in by design: you choose which roots get the applicator + which look resource.
- Matching is still name/path based in the look table — the heuristics moved out of code into data.
- Very thin lace/alpha hair may need a dedicated cutout pass later; cutout is currently disabled globally to protect depth.
- Hull outline is per-mesh; the compositor (default on) adds character-masked screen-space depth edges. Hair/cloth/metal keep the hull for purple-tinted lines; face is excluded from the outline mask so internal face edges stay quiet.
- The weapon skips the hull. Do not write `DEPTH` from `genshin_toon.gdshader` — a fragment depth write disables MSAA coverage and stipples the whole character.
- Terminator dither is ordered Bayer on `shade` only (hair/cloth). It does not touch albedo. Face/metal/weapon stay at strength `0`.
