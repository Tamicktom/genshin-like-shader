//* Libraries imports
using System.Collections.Generic;
using Godot;

//* Local imports
//* ...

/// <summary>
/// Applies a CharacterLook table to every MeshInstance3D under this node.
/// Binding albedo + first matching slot only — no character-specific ifs.
/// </summary>
public partial class ApplyCharacterLook : Node3D
{
	[Export]
	public CharacterLook Look { get; set; }

	[Export]
	public bool ApplyOnReady { get; set; } = true;

	/// <summary>
	/// Multiplies each slot's OutlineWidth (demo uses 1.8 for a thicker silhouette).
	/// </summary>
	[Export]
	public float OutlineWidthScale { get; set; } = 1.0f;

	/// <summary>
	/// Node whose world +Z / +X drive face-shadow head axes.
	/// Empty = this node (character root). Prefer a child Marker3D named HeadAxes,
	/// or a Skeleton3D when <see cref="HeadBoneName"/> is set.
	/// </summary>
	[Export]
	public NodePath HeadNodePath { get; set; } = new NodePath("HeadAxes");

	/// <summary>
	/// Optional bone name when <see cref="HeadNodePath"/> points at a Skeleton3D.
	/// Empty = use the node transform directly.
	/// </summary>
	[Export]
	public string HeadBoneName { get; set; } = "";

	/// <summary>
	/// When true, print mesh surface → slot / preset / extra maps during ApplyToTree.
	/// </summary>
	[Export]
	public bool LogSlotResolution { get; set; }

	/// <summary>
	/// Case-insensitive wildcards; matching meshes are hidden (e.g. MMD <c>*spa*</c> shells).
	/// </summary>
	[Export]
	public string[] SkipNamePatterns { get; set; } = System.Array.Empty<string>();

	/// <summary>
	/// Visual layer bit used when <see cref="LookSlot.IncludeInOutlineMask"/> is true.
	/// Default layer 2 (bit 1). CharacterMaskPass culls to this layer.
	/// </summary>
	[Export(PropertyHint.Layers3DRender)]
	public uint CharacterMaskLayer { get; set; } = 2;

	[ExportGroup("Scene Lighting")]
	/// <summary>Optional sky above the character. Leave empty for a studio backdrop.</summary>
	[Export]
	public ProceduralSkyMaterial FillSky { get; set; }

	/// <summary>Ground albedo, or the upper and lower colours of the studio paper.</summary>
	[Export]
	public ShaderMaterial FillSurface { get; set; }

	[Export(PropertyHint.Range, "0,1,0.01")]
	public float FillStrength { get; set; } = 1.0f;

	[Export(PropertyHint.Range, "0,0.5,0.005")]
	public float SunRimStrength { get; set; } = 0.14f;

	[Export]
	public NodePath OutlineLightPath { get; set; } = new("../../Sun");

	private readonly List<ShaderMaterial> _styledHulls = new();
	private DirectionalLight3D _outlineLight;
	private Vector3 _lastLightDirection;
	private readonly List<ShaderMaterial> _litMaterials = new();
	private (Color Sky, Color Ground) _lastFill;
	private readonly List<ShaderMaterial> _headAxisMaterials = new();
	private Node3D _headNode;
	private Skeleton3D _headSkeleton;
	private int _headBoneIndex = -1;
	private Vector3 _faceCenterLocal;
	private HeadSunProbe _headSun;
	private Vector3 _probeCenterLocal;
	internal Vector3 ProbeCenter => ToGlobal(_probeCenterLocal);
	private float _probeRadiusLocal;
	private float _lastCoverage = -1f;

	public override void _ExitTree() => _headSun?.Detach();

	internal void UpdateHeadShadow(double delta)
	{
		if (_headSun == null) return;
		float coverage = _headSun.Update(_outlineLight, ProbeCenter,
			_probeRadiusLocal * GlobalBasis.X.Length(), delta);
		if (_lastCoverage == coverage) return;
		_lastCoverage = coverage;
		foreach (ShaderMaterial material in _headAxisMaterials)
			material.SetShaderParameter(ShaderParams.HeadShadowCoverage, coverage);
	}

	public override void _Ready()
	{
		if (ApplyOnReady)
		{
			ApplyToTree(this);
		}
		else
		{
			SetProcess(false);
		}
	}

	public override void _Process(double delta)
	{
		UpdateFill();
		UpdateOutlineLight();
		UpdateHeadShadow(delta);
		if (_headAxisMaterials.Count == 0)
		{
			return;
		}

		if (!TryGetHeadBasis(out Basis basis))
		{
			ResolveHeadNode();
			if (!TryGetHeadBasis(out basis))
			{
				return;
			}
		}

		// Unity-style forward/right: Godot +Z faces the camera when the character does.
		Vector3 forward = basis.Z.Normalized();
		Vector3 right = basis.X.Normalized();

		foreach (ShaderMaterial material in _headAxisMaterials)
		{
			if (material == null || !GodotObject.IsInstanceValid(material))
			{
				continue;
			}

			material.SetShaderParameter(ShaderParams.HeadForward, forward);
			material.SetShaderParameter(ShaderParams.HeadRight, right);
			material.SetShaderParameter(ShaderParams.FaceNeckCenter, ToGlobal(_faceCenterLocal));
		}
	}

	// Lookdev can swap the sky and ground while the model is on screen.
	// Only upload colours when the scene palette actually changes.
	private void UpdateFill()
	{
		if (_litMaterials.Count == 0) return;
		Color sky = FillSky != null
			? FillSky.SkyHorizonColor.Lerp(FillSky.SkyTopColor, 0.45f)
			: FillSurface.GetShaderParameter("upper").AsColor();
		Color ground = FillSurface.GetShaderParameter(FillSky != null ? ShaderParams.AlbedoColor : "lower").AsColor();
		if (_lastFill == (sky, ground)) return;
		_lastFill = (sky, ground);
		foreach (ShaderMaterial material in _litMaterials)
		{
			material.SetShaderParameter(ShaderParams.SkyFill, sky);
			material.SetShaderParameter(ShaderParams.GroundFill, ground);
		}
	}

	private void UpdateOutlineLight()
	{
		if (_styledHulls.Count == 0 || !IsInstanceValid(_outlineLight)) return;
		Vector3 direction = _outlineLight.GlobalBasis.Z.Normalized();
		if (direction.IsEqualApprox(_lastLightDirection)) return;
		_lastLightDirection = direction;
		foreach (ShaderMaterial hull in _styledHulls)
			hull.SetShaderParameter(ShaderParams.LineLightDirection, direction);
	}

	public void ApplyToTree(Node root)
	{
		_styledHulls.Clear();
		_outlineLight = GetNodeOrNull<DirectionalLight3D>(OutlineLightPath);
		_lastLightDirection = default;
		_litMaterials.Clear();
		_lastFill = default;
		_headAxisMaterials.Clear();
		_headSun?.Detach();
		_headSun = null;
		_lastCoverage = -1f;

		if (Look == null)
		{
			GD.PushWarning($"apply_character_look: no CharacterLook assigned on {Name}");
			return;
		}

		if (Look.ToonShader == null)
		{
			Look.ToonShader = GD.Load<Shader>("res://shaders/genshin_toon.gdshader");
		}

		if (Look.OutlineShader == null)
		{
			Look.OutlineShader = GD.Load<Shader>("res://shaders/genshin_outline.gdshader");
		}

		ApplyRecursive(root);
		UpdateFill();
		ResolveHeadNode();
		// Measure the largest facial surface along head-right. A world-axis AABB
		// of the face/eyes/teeth shifts the symmetry plane on a posed head.
		Vector3 right = TryGetHeadBasis(out Basis headBasis) ? headBasis.X.Normalized() : GlobalBasis.X.Normalized();
		int largestFace = 0;
		_faceCenterLocal = Vector3.Zero;
		foreach (Node node in root.FindChildren("*", nameof(MeshInstance3D), true, false))
		{
			var mesh = (MeshInstance3D)node;
			if (mesh.Mesh == null || !mesh.IsVisibleInTree())
			{
				continue;
			}
			for (int i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
			{
				if (mesh.GetActiveMaterial(i) is ShaderMaterial material
					&& material.GetShaderParameter(ShaderParams.UseFaceShadow).AsBool())
				{
					Vector3[] vertices = PosedWorldVertices(mesh, i);
					if (vertices.Length <= largestFace)
					{
						continue;
					}
					largestFace = vertices.Length;
					Transform3D toLocal = GlobalTransform.AffineInverse();
					Aabb bounds = new(toLocal * vertices[0], Vector3.Zero);
					float minimum = float.PositiveInfinity;
					float maximum = float.NegativeInfinity;
					Vector3 left = Vector3.Zero;
					Vector3 rightmost = Vector3.Zero;
					foreach (Vector3 vertex in vertices)
					{
						bounds = bounds.Expand(toLocal * vertex);
						Vector3 world = vertex;
						float side = world.Dot(right);
						if (side < minimum)
						{
							minimum = side;
							left = world;
						}
						if (side > maximum)
						{
							maximum = side;
							rightmost = world;
						}
					}
					_faceCenterLocal = ToLocal((left + rightmost) * 0.5f);
					_probeCenterLocal = bounds.GetCenter();
					_probeRadiusLocal = 0.5f * (maximum - minimum) / GlobalBasis.X.Length();
				}
			}
		}
		if (largestFace > 0 && Look.HeadShadowStrength > 0f && _outlineLight != null)
		{
			_headSun = new HeadSunProbe(GetTree());
			foreach (ShaderMaterial material in _headAxisMaterials)
				material.SetShaderParameter(ShaderParams.HeadShadowStrength, Look.HeadShadowStrength);
		}
		UpdateOutlineLight();
		SetProcess(_headAxisMaterials.Count > 0 || _litMaterials.Count > 0 || _styledHulls.Count > 0);
	}

	/// <summary>Current skeletal pose in world space; raw surface arrays are bind-space.
	/// Evaluated once when binding the look, without GPU readback. Blend shapes
	/// and subsequent bone animation require separate validation.</summary>
	private static Vector3[] PosedWorldVertices(MeshInstance3D mesh, int surface)
	{
		Godot.Collections.Array arrays = mesh.Mesh.SurfaceGetArrays(surface);
		Vector3[] vertices = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
		Skeleton3D skeleton = mesh.GetNodeOrNull<Skeleton3D>(mesh.Skeleton);
		Skin skin = mesh.Skin;
		if (skeleton == null || skin == null || arrays[(int)Mesh.ArrayType.Bones].VariantType == Variant.Type.Nil)
		{
			for (int i = 0; i < vertices.Length; i++)
				vertices[i] = mesh.GlobalTransform * vertices[i];
			return vertices;
		}
		int[] bones = arrays[(int)Mesh.ArrayType.Bones].AsInt32Array();
		float[] weights = arrays[(int)Mesh.ArrayType.Weights].AsFloat32Array();
		Transform3D[] transforms = new Transform3D[skin.GetBindCount()];
		for (int bind = 0; bind < transforms.Length; bind++)
		{
			StringName name = skin.GetBindName(bind);
			int bone = name.IsEmpty ? skin.GetBindBone(bind) : skeleton.FindBone(name);
			transforms[bind] = skeleton.GlobalTransform * skeleton.GetBoneGlobalPose(bone) * skin.GetBindPose(bind);
		}
		int influences = bones.Length / vertices.Length;
		for (int i = 0; i < vertices.Length; i++)
		{
			Vector3 position = Vector3.Zero;
			for (int k = 0; k < influences; k++)
			{
				int j = i * influences + k;
				if (weights[j] > 0.0f)
					position += transforms[bones[j]] * vertices[i] * weights[j];
			}
			vertices[i] = position;
		}
		return vertices;
	}

	private void ResolveHeadNode()
	{
		_headNode = null;
		_headSkeleton = null;
		_headBoneIndex = -1;

		if (HeadNodePath != null && !HeadNodePath.IsEmpty)
		{
			_headNode = GetNodeOrNull<Node3D>(HeadNodePath);
		}

		if (_headNode == null)
		{
			_headNode = this;
		}

		if (!string.IsNullOrEmpty(HeadBoneName) && _headNode is Skeleton3D skeleton)
		{
			int boneIndex = skeleton.FindBone(HeadBoneName);
			if (boneIndex >= 0)
			{
				_headSkeleton = skeleton;
				_headBoneIndex = boneIndex;
			}
			else
			{
				GD.PushWarning(
					$"apply_character_look: HeadBoneName '{HeadBoneName}' not found on {_headNode.Name}");
			}
		}
	}

	private bool TryGetHeadBasis(out Basis basis)
	{
		basis = default;
		if (_headSkeleton != null
			&& GodotObject.IsInstanceValid(_headSkeleton)
			&& _headBoneIndex >= 0)
		{
			basis = (_headSkeleton.GlobalTransform * _headSkeleton.GetBoneGlobalPose(_headBoneIndex)).Basis;
			return true;
		}

		if (_headNode == null || !GodotObject.IsInstanceValid(_headNode))
		{
			return false;
		}

		basis = _headNode.GlobalTransform.Basis;
		return true;
	}

	private void ApplyRecursive(Node node)
	{
		if (node is MeshInstance3D meshInstance)
		{
			ApplyToMeshInstance(meshInstance);
		}

		foreach (Node child in node.GetChildren())
		{
			ApplyRecursive(child);
		}
	}

	private static bool MatchesAnyPattern(string[] patterns, string haystack)
	{
		if (patterns == null || string.IsNullOrEmpty(haystack))
		{
			return false;
		}

		foreach (string pattern in patterns)
		{
			if (string.IsNullOrEmpty(pattern))
			{
				continue;
			}

			if (haystack.MatchN(pattern))
			{
				return true;
			}
		}

		return false;
	}

	private void ApplyToMeshInstance(MeshInstance3D meshInstance)
	{
		if (meshInstance.Mesh == null)
		{
			return;
		}

		if (MatchesAnyPattern(SkipNamePatterns, meshInstance.Name))
		{
			meshInstance.Visible = false;
			return;
		}

		// Prefer the full-resolution mesh as long as possible for cel shading.
		meshInstance.LodBias = Look.MeshLodBias;
		// Inflated hull must stay inside the AABB used for frustum culling.
		meshInstance.ExtraCullMargin = Mathf.Max(meshInstance.ExtraCullMargin, 0.25f);

		int surfaceCount = meshInstance.Mesh.GetSurfaceCount();
		bool anyMask = false;
		var toonMaterials = new ShaderMaterial[surfaceCount];
		for (int surfaceIndex = 0; surfaceIndex < surfaceCount; surfaceIndex++)
		{
			Material sourceMaterial = meshInstance.GetActiveMaterial(surfaceIndex);
			toonMaterials[surfaceIndex] = CreateToonMaterial(
				sourceMaterial,
				meshInstance.Name,
				out bool includeInMask);
			anyMask |= includeInMask;
		}

		// Swap in a copy with smoothed outline normals (CUSTOM0) when any surface
		// draws the hull. Overrides are set afterwards so they bind to the new mesh.
		bool anyOutline = false;
		foreach (ShaderMaterial material in toonMaterials)
		{
			anyOutline |= material.NextPass != null;
		}

		if (anyOutline && Look.SmoothOutlineNormals)
		{
			meshInstance.Mesh = OutlineNormalBaker.Bake(meshInstance.Mesh);
		}

		for (int surfaceIndex = 0; surfaceIndex < surfaceCount; surfaceIndex++)
		{
			ShaderMaterial toonMaterial = toonMaterials[surfaceIndex];
			if (toonMaterial.NextPass is ShaderMaterial outline)
			{
				outline.SetShaderParameter(ShaderParams.UseSmoothNormals, anyOutline && Look.SmoothOutlineNormals);
			}

			meshInstance.SetSurfaceOverrideMaterial(surfaceIndex, toonMaterial);
		}

		// Per-mesh layer (not per-surface): include if any surface opts into the mask.
		if (anyMask && CharacterMaskLayer != 0)
		{
			meshInstance.Layers |= CharacterMaskLayer;
		}
		else if (CharacterMaskLayer != 0)
		{
			meshInstance.Layers &= ~CharacterMaskLayer;
		}
	}

	private ShaderMaterial CreateToonMaterial(
		Material sourceMaterial,
		string meshName,
		out bool includeInMask)
	{
		Texture2D albedoTexture = null;
		Color albedoColor = Colors.White;

		if (sourceMaterial is BaseMaterial3D baseMaterial)
		{
			albedoTexture = baseMaterial.AlbedoTexture;
			albedoColor = baseMaterial.AlbedoColor;
		}
		else if (sourceMaterial is ShaderMaterial shaderMaterial)
		{
			Variant texParam = shaderMaterial.GetShaderParameter(ShaderParams.AlbedoTexture);
			if (texParam.VariantType == Variant.Type.Object && texParam.AsGodotObject() is Texture2D texture)
			{
				albedoTexture = texture;
			}

			Variant colorParam = shaderMaterial.GetShaderParameter(ShaderParams.AlbedoColor);
			if (colorParam.VariantType == Variant.Type.Color)
			{
				albedoColor = colorParam.AsColor();
			}
		}

		string texturePath = "";
		if (albedoTexture != null)
		{
			texturePath = albedoTexture.ResourcePath;
		}

		string materialName = sourceMaterial?.ResourceName ?? "";
		ResolvedLookSlot resolved = Look.ResolveSlot(meshName, texturePath, materialName);
		ToonPreset preset = resolved.Preset;
		includeInMask = resolved.IncludeInOutlineMask;

		if (LogSlotResolution)
		{
			string presetName = preset?.ResourcePath;
			if (string.IsNullOrEmpty(presetName))
			{
				presetName = preset != null ? preset.GetType().Name : "null";
			}

			string extras = "";
			if (resolved.FaceShadowTex != null)
			{
				extras += " face_shadow";
			}

			if (resolved.HairHighlightTex != null)
			{
				extras += " hair_hl";
			}

			if (resolved.MaterialIdTex != null)
			{
				extras += " material_id";
			}

			if (string.IsNullOrEmpty(extras))
			{
				extras = " (none)";
			}

			GD.Print(
				$"apply_character_look: {meshName} -> slot[{resolved.SlotIndex}]={resolved.SlotName}"
					+ $" preset={presetName} outline={resolved.EnableOutline}"
					+ $" mask={resolved.IncludeInOutlineMask} extras={extras.Trim()}"
					+ $" source={materialName} tex={texturePath}");
		}

		var material = new ShaderMaterial
		{
			ResourceName = materialName,
			Shader = Look.ToonShader,
		};

		material.SetShaderParameter(ShaderParams.AlbedoTexture, albedoTexture);
		material.SetShaderParameter(ShaderParams.UseAlbedoTexture, albedoTexture != null);
		material.SetShaderParameter(ShaderParams.AlbedoColor, albedoColor);
		material.SetShaderParameter(ShaderParams.TextureLodBias, Look.TextureLodBias);
		// Keep everything opaque for correct depth. Original GLB materials are opaque.
		material.SetShaderParameter(ShaderParams.UseAlphaScissor, false);
		material.SetShaderParameter(ShaderParams.AlphaScissorThreshold, 0.5f);
		material.SetShaderParameter(ShaderParams.DoubleSided, resolved.DoubleSided);

		BindExtraMap(material, ShaderParams.FaceShadowTex, ShaderParams.UseFaceShadow, resolved.FaceShadowTex);
		bool neckBlend = resolved.FaceNeckBlendTex != null && resolved.FaceShadowTex != null;
		material.SetShaderParameter(ShaderParams.UseFaceNeckBlend, neckBlend);
		if (neckBlend)
		{
			material.SetShaderParameter(ShaderParams.FaceNeckBlendTex, resolved.FaceNeckBlendTex);
			material.SetShaderParameter(ShaderParams.UseFaceShadow, false);
		}
		BindExtraMap(material, ShaderParams.HairLightTex, ShaderParams.UseHairLight, resolved.HairLightTex);
		BindExtraMap(material, ShaderParams.OutfitAoTex, ShaderParams.UseOutfitAo, resolved.OutfitAoTex);
		BindExtraMap(material, ShaderParams.ClothShadowTex, ShaderParams.UseClothShadow, resolved.ClothShadowTex);
		BindExtraMap(material, ShaderParams.HairHighlightTex, ShaderParams.UseHairHighlight, resolved.HairHighlightTex);

		DetailMode detail = resolved.DetailTex == null ? DetailMode.Off : resolved.Detail;
		bool eyeParallax = detail == DetailMode.Iris && resolved.EyeParallax;
		material.SetShaderParameter(ShaderParams.EyeParallax, eyeParallax);
		bool faceLight = Look.FaceLightTex != null && (detail is DetailMode.Face or DetailMode.Iris || neckBlend);
		material.SetShaderParameter(ShaderParams.UseFaceLight, faceLight);
		if (faceLight && detail != DetailMode.Iris)
		{
			material.SetShaderParameter(ShaderParams.FaceLightTex, Look.FaceLightTex);
			BindExtraMap(material, ShaderParams.FaceReliefTex, ShaderParams.UseFaceRelief, Look.FaceReliefTex);
			material.SetShaderParameter(ShaderParams.FaceBands, Look.FaceBands);
			material.SetShaderParameter(ShaderParams.AngularFaceShadow, Look.AngularFaceShadow);
		}
		material.SetShaderParameter(ShaderParams.DetailMode, (int)detail);
		material.SetShaderParameter(ShaderParams.RefinedReflections,
			detail == DetailMode.Surface && resolved.RefinedReflections);
		material.SetShaderParameter(ShaderParams.SurfaceFinish,
			detail == DetailMode.Surface ? (int)resolved.Finish : (int)SurfaceFinish.Off);
		if (detail != DetailMode.Off)
		{
			material.SetShaderParameter(ShaderParams.DetailTex, resolved.DetailTex);
		}

		material.SetShaderParameter(ShaderParams.FaceMirrorAxis, resolved.FaceMirrorAxis);
		material.SetShaderParameter(
			ShaderParams.FaceYawOffset,
			Mathf.DegToRad(resolved.FaceYawOffsetDegrees));
		material.SetShaderParameter(
			ShaderParams.FaceForwardSign,
			resolved.FaceForwardFlip ? -1.0f : 1.0f);
		material.SetShaderParameter(
			ShaderParams.FaceSideSign,
			resolved.FaceSwapSides ? -1.0f : 1.0f);
		material.SetShaderParameter(ShaderParams.DebugSlotId, (float)resolved.SlotIndex);
		material.SetShaderParameter(ShaderParams.DebugView, 0);


		preset?.ApplyToMaterial(material);
		if (FillSurface != null && detail != DetailMode.Iris)
		{
			material.SetShaderParameter(ShaderParams.UseSceneLighting, true);
			material.SetShaderParameter(ShaderParams.FillStrength, FillStrength);
			material.SetShaderParameter(ShaderParams.SunRimStrength, SunRimStrength);
			_litMaterials.Add(material);
		}

		EmissionSourceKind emission = resolved.EmissionSource;
		if (emission == EmissionSourceKind.MaskTexture && resolved.EmissionMaskTex == null)
		{
			emission = EmissionSourceKind.Off;
		}

		material.SetShaderParameter(ShaderParams.EmissionSource, (int)emission);
		material.SetShaderParameter(ShaderParams.EmissionColor, resolved.EmissionColor);
		material.SetShaderParameter(ShaderParams.EmissionStrength, resolved.EmissionStrength);
		if (resolved.EmissionMaskTex != null)
		{
			material.SetShaderParameter(ShaderParams.EmissionMaskTex, resolved.EmissionMaskTex);
		}

		Look.ApplyMetal(material);

		// Ramp binding runs after the preset so slot overrides win.
		bool useRamp = Look.ShadowRampTex != null;
		material.SetShaderParameter(ShaderParams.UseShadowRamp, useRamp);
		if (useRamp)
		{
			material.SetShaderParameter(ShaderParams.ShadowRampTex, Look.ShadowRampTex);
			material.SetShaderParameter(ShaderParams.RampRowCount, (float)Mathf.Max(Look.RampRowCount, 1));
			if (resolved.RampRow >= 0)
			{
				material.SetShaderParameter(ShaderParams.RampRow, (float)resolved.RampRow);
			}

			BindExtraMap(material, ShaderParams.MaterialIdTex, ShaderParams.UseMaterialIdTex, resolved.MaterialIdTex);
		}
		else
		{
			material.SetShaderParameter(ShaderParams.UseMaterialIdTex, false);
		}

		if (resolved.FaceShadowTex != null || eyeParallax)
		{
			_headAxisMaterials.Add(material);
		}

		// The mask pass uses red to identify surfaces with a styled hull.
		material.SetShaderParameter(ShaderParams.OutlineMaskLayer, CharacterMaskLayer);
		material.SetShaderParameter(ShaderParams.UseLineStyle, Look.UseLineStyle && resolved.EnableOutline);
		if (!resolved.EnableOutline)
		{
			return material;
		}

		var outlineMaterial = new ShaderMaterial
		{
			Shader = Look.OutlineShader,
		};
		outlineMaterial.SetShaderParameter(ShaderParams.AlbedoTexture, albedoTexture);
		outlineMaterial.SetShaderParameter(ShaderParams.UseAlbedoTexture, albedoTexture != null);
		outlineMaterial.SetShaderParameter(ShaderParams.AlbedoColor, albedoColor);
		outlineMaterial.SetShaderParameter(ShaderParams.TextureLodBias, Look.TextureLodBias);
		outlineMaterial.SetShaderParameter(ShaderParams.OutlineTint, Look.OutlineTint);
		outlineMaterial.SetShaderParameter(ShaderParams.OutlineDarken, Look.OutlineDarken);
		outlineMaterial.SetShaderParameter(ShaderParams.OutlineSaturation, Look.OutlineSaturation);
		outlineMaterial.SetShaderParameter(
			ShaderParams.OutlineWidth,
			resolved.OutlineWidth * OutlineWidthScale
		);
		outlineMaterial.SetShaderParameter(ShaderParams.OutlineDepthBias, resolved.OutlineDepthBias);
		outlineMaterial.SetShaderParameter(ShaderParams.OutlineReferenceDistance, Look.OutlineReferenceDistance);
		outlineMaterial.SetShaderParameter(ShaderParams.OutlineMinScale, Look.OutlineMinScale);
		outlineMaterial.SetShaderParameter(ShaderParams.OutlineMaskLayer, CharacterMaskLayer);
		outlineMaterial.SetShaderParameter(ShaderParams.UseLineStyle, Look.UseLineStyle);
		if (Look.UseLineStyle)
		{
			outlineMaterial.SetShaderParameter(ShaderParams.LineWeight, resolved.LineWeight);
			outlineMaterial.SetShaderParameter(ShaderParams.DoubleSided, resolved.DoubleSided);
			outlineMaterial.SetShaderParameter(ShaderParams.RampRow, material.GetShaderParameter(ShaderParams.RampRow));
			BindExtraMap(outlineMaterial, ShaderParams.MaterialIdTex, ShaderParams.UseMaterialIdTex, resolved.MaterialIdTex);
			_styledHulls.Add(outlineMaterial);
		}
		material.NextPass = outlineMaterial;

		return material;
	}

	private static void BindExtraMap(
		ShaderMaterial material,
		string texParam,
		string useParam,
		Texture2D texture)
	{
		if (texture == null)
		{
			material.SetShaderParameter(useParam, false);
			return;
		}

		material.SetShaderParameter(texParam, texture);
		material.SetShaderParameter(useParam, true);
	}
}
