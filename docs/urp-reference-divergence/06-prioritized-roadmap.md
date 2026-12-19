# Prioritized improvement roadmap

## Goal

Move the Godot result toward a Genshin-like character image while preserving useful Godot-native architecture. This is not a request to clone every implementation detail of the minimal URP shader.

Each stage should produce an isolated capture before the next stage changes the look.

## P0 — correctness

### P0.1 Restore a valid signed lighting domain — **done**

Signed `N·L` is preserved; presets use Half-Lambert `LightWrap = 0.5`. Validate with `--debug-ab` and `tools/check_shade_coverage.py`.

### P0.2 Repair and verify the face-map contract — **done**

Adopted URP-compatible mirrored-UV single-channel sampling with `face_mirror_axis`. Validate with `--face-yaw` and `tools/check_face_map.py`.

### P0.3 Add diagnostic shader views — **done**

Permanent `debug_view` / `debug_slot_id` uniforms; `--debug-ab` and `--face-yaw` harness sweeps.

## P1 — high visual impact

### P1.1 Rebalance indirect and direct lighting — **done**

`ambient_max_blend` approximates URP `max(indirect, direct)` under Godot’s additive `light()`. Validate with `--ambient-ab` and `tools/check_band_separation.py`.

### P1.2 Separate outline ownership — **done**

`--outline-ab` captures hull / compositor-masked / unmasked / combined / highlight (full body + close-up). Default: hull for colored silhouettes, masked compositor for depth edges + far-side highlight.

### P1.3 Add a character mask to the compositor — **done**

`CharacterMaskPass` + `LookSlot.IncludeInOutlineMask` + GLSL mask gate. Face excluded from the mask. Environment strength default `0`.

### P1.4 Isolate and enable metallic ramp — **superseded by P1.11 (matcap)**

Slot isolation and `--metal-ab` (Phong vs ramp × light yaw) are in place. Raiden’s metal preset keeps `UseMetallicGradient = false` after lookdev; weapon remains Phong. Re-enable when the band look is preferred.

### P1.5 Improve face orientation controls — **done**

`FaceYawOffsetDegrees`, `FaceForwardFlip`, `FaceSwapSides`, optional `HeadBoneName`. Dead `head_position` uniform removed. Validate with `--face-yaw`.

### P1.6 Resolve mixed mesh slot matching — **done**

`HairAccessory` slot before Metal; `LogSlotResolution` + `debug_view 7`. Body also matches `*2_4*` atlas.

### P1.7 Shadow ramp + material IDs — **done**

`CharacterLook.ShadowRampTex` (8 rows, per character) replaces the flat `ShadowColor`; rows come from `ToonPreset.RampRow` / `LookSlot.RampRow` or per-pixel `LookSlot.MaterialIdTex`. Sun energy raised to `0.45` (lit band ≈ albedo) and the grade switched to Linear. Validate with `--lookdev` (`legacy` vs `ramp`, `*_back` framings) and debug views 8–10. The ID maps are heuristic; P2.1 should replace them with painted data.

### P1.8 Baked face maps + head frame — **done**

`tools/godot/bake_face_map.gd` bakes face maps for all three characters from the mesh (UV-aligned, mirror axis from UV symmetry, head frame from UV gradients). Raiden `HeadAxes` now follows her turned head. The old Raiden map was misaligned with the face UVs. Face preset `CastShadowStrength = 0`; Ayaka iris split into its own slot (it uses the hair texture). Shader: face front term fades just past 90° and the threshold is capped so the near half stays fully lit under a pure side light.

### P1.9 Emission + glow + day backdrop — **done**

Per-slot emission (`AlbedoAlpha` for Ganyu's Genshin mask, colour-derived masks for Raiden/Ayaka Visions), Godot glow at HDR threshold 1.0, blue procedural sky, grass ground, tighter default framing. `--lookdev` `legacy` vs `ramp` shows the full before/after.

### P1.10 Outline normals, distance thinning, face hull — **done** (P2.2 partially)

`OutlineNormalBaker` writes tangent-space smoothed normals (same-side average) + width mask to CUSTOM0 at apply time; the hull uses them, lighting does not. Width scales with viewport height and thins with distance. Signed `outline_depth_bias`; the face hull is back with `-0.012`. Remaining from P2.2: real per-vertex width data (no vertex colors in these models).

### P1.11 Metal matcap — **done**

View-space-normal matcap on material ID 4 (per-pixel via the ID maps), multiplied into both cel bands, plus a stepped Blinn highlight. Validate with `raiden_obi` / `ayaka_chest` × `nometal` / `ramp`.

## P2 — polish and robustness

### P2.1 Author production-quality maps

Replace heuristic face and hair maps with authored or appropriately sourced data:

- directional face threshold map;
- hair highlight/lightmap;
- packed control map for specular and metallic isolation;
- optional outline-width/depth mask.

Record provenance, channel meaning, color space, and fallback behavior beside each asset.

### P2.2 Add outline normals or width data

For meshes with split normals or pointed geometry:

- bake smooth outline normals into vertex color, UV, or a custom attribute;
- use vertex color to vary width around face, fingers, accessories, and cloth;
- keep lighting normals unchanged.

This avoids the URP sample's compromise of globally smoothing normals.

### P2.3 Decide alpha and culling per slot

Copy source alpha mode or expose explicit slot controls:

- opaque single-sided;
- opaque double-sided;
- alpha scissor double-sided;
- specialized transparent pass only where unavoidable.

Prefer fixed-function culling variants over per-fragment backface discard for production.

### P2.4 Stabilize texture sampling

Evaluate motion at multiple distances:

- reduce negative albedo LOD bias if linework shimmers;
- consider controlled mips for face/hair data;
- retain anisotropic filtering where it helps oblique cloth;
- compare MSAA-only against MSAA+FXAA for line softness.

### P2.5 Refine tonemap and fog last

Filmic plus saturation is a reasonable baseline. A Gran Turismo-style compositor should only be added after:

- lighting bands are corrected;
- metal and hair highlights are active;
- outline ownership is stable;
- bright colors and whites can be evaluated meaningfully.

Fog should not be increased globally merely to imitate a character plate. Consider a character-specific grade if atmospheric wrap is desired.

### P2.6 Remove dead configuration and documentation drift — **done**

Removed `outline_depth_flatten` (+ `LookSlot.FlattenOutlineDepth` / `OutlineDepthFlatten`), `control_tex`, `detail_normal_tex`, `NormalThreshold`, the metallic N·H gradient (superseded by the matcap) and its `gold_metallic_gradient.tres`; `head_position` was already gone. `CaptureSceneScreenshot.cs` went from ~2000 lines of per-feature sweeps to the single auto-capture; every sweep is a `--lookdev` variant now. README / AGENTS synced with the serialized scene (sun 0.45, Linear, glow on, shadow distance 24).

Original list:

- `outline_depth_flatten`;
- `head_position`;
- `NormalThreshold`;
- `use_control_tex`;
- `use_detail_normal`.

Synchronize README claims with serialized values for outline scale, exposure, and glow.

## Suggested implementation slices

Each slice should leave the demo runnable and produce evidence:

1. Add debug views and capture current shade/face inputs.
2. Fix signed `N·L`; leave ambient and presets otherwise unchanged.
3. Retune hair, cloth, face fallback, metal, and weapon thresholds.
4. Rebalance ambient/direct composition.
5. Repair face map data contract and reimport it.
6. Add face orientation controls and close-up yaw sweep.
7. Add slot-ID diagnostics and resolve `Hair_Accs`.
8. Enable metallic ramp on isolated metal.
9. Add compositor character mask.
10. Split hull/compositor ownership and tune highlight.
11. Revalidate dither and outer shadow.
12. Author higher-quality maps and outline data.
13. Tune tonemap, fog, LOD, and AA.
14. Remove dead properties and update general project documentation.

## Dependencies

```mermaid
flowchart TD
  ShadeDebug[Shade debug views] --> SignedNdotL[Signed NdotL correction]
  SignedNdotL --> PresetRetune[Preset retune]
  PresetRetune --> AmbientBalance[Ambient and direct balance]
  PresetRetune --> DitherRetune[Dither and outer-band retune]
  FaceDebug[Face debug views] --> FaceContract[Face texture contract]
  FaceContract --> FaceOrientation[Face orientation controls]
  SlotDebug[Slot debug view] --> MixedMesh[Mixed mesh correction]
  MixedMesh --> MetalRamp[Enable metallic ramp]
  CharacterMask[Character compositor mask] --> OutlineOwnership[Outline ownership split]
  OutlineOwnership --> FinalGrade[Final tonemap and fog]
  AmbientBalance --> FinalGrade
  DitherRetune --> FinalGrade
  FaceOrientation --> FinalGrade
  MetalRamp --> FinalGrade
```

## Stop conditions

Do not proceed to final grading while any is true:

- standard back-facing surfaces cannot reach full shadow;
- face R/G selection is not measurable;
- material slot assignment is unknown;
- compositor outlines unrelated scene geometry in character-only mode;
- metallic ramp is being judged on a mixed hair/metal surface;
- captures are too wide to show the feature under review.
