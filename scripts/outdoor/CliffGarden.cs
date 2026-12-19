using Godot;
using static Godot.Mathf;
using static GardenMesh.Paint;

/// <summary>Garden-local +X is camera right, -Z points out to sea.</summary>
internal sealed partial class CliffGarden
{
	// Mean paint of the three slabs beneath the turntable, in linear RGB.
	internal Color PathReflectance { get; private set; }
	private readonly GardenMesh _mesh = new();
	private readonly RandomNumberGenerator _rng = new() { Seed = 8327 };
	private static readonly Vector3 Up = Vector3.Up;
	private static readonly Vector3 X = Vector3.Right;
	private static readonly Vector3 Z = Vector3.Back;
	private static readonly Color Granite = new("a6a0aa"), Ink = new("343044");
	private static readonly Color Red = new("e55236"), Gold = new("fac66d");
	private float R(float min, float max) => _rng.RandfRange(min, max);
	private Vector3 Disk(float radius)
	{
		float a = R(0, Tau);
		return (X * Cos(a) + Z * Sin(a)) * (radius * Sqrt(_rng.Randf()));
	}

	public void Build(Node3D root)
	{
		var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/outdoor_land.gdshader") };
		Path();
		_mesh.Flush(root, "Flagstones", material);
		Gate(Vector3.Zero);
		_mesh.Flush(root, "Torii", material);
		var gate = root.GetNode<MeshInstance3D>("Torii");
		gate.Position = new Vector3(3.34f, 0, -6.02f);
		gate.Scale = Vector3.One * 0.83f;
		Lantern(root, new Vector3(-1.91f, 0, -1.69f), 0.83f);
		Lantern(root, new Vector3(1.93f, 0, -1.94f), 0.74f);
		Lantern(root, new Vector3(5.98f, 0, -4.1f), 0.95f);
		_mesh.Flush(root, "ShrineApproach", material);
		// Keep the closed stone housings out of their own omni shadow maps.
		// The directional sun still sees layer 3. Layer 2 is the character mask.
		root.GetNode<MeshInstance3D>("ShrineApproach").Layers = LightingPreview.HousingLayer;
		Trees();
		_mesh.Flush(root, "BlossomGrove", material);
		Meadow();
		_mesh.Flush(root, "Wildflowers", material, false);
		Islands();
		_mesh.Flush(root, "Islands", material, false);
	}

	private static float Trail(float z) => z < 0f ? 3.34f * SmoothStep(0.3f, 6f, -z) : -0.24f * z;

	private void Path()
	{
		// Stagger the joints, with a central slab beneath the feet.
		const float depth = 0.61f;
		for (int row = -13; row < 22; row++)
		{
			float z = row * depth;
			float front = z + depth / 2, back = z - depth / 2;
			float w = 1.00f + 0.28f * SmoothStep(0f, 3f, -z);
			float a = -w + R(-0.08f, 0.08f);
			int count = row % 2 == 0 ? 3 : 2;
			for (int i = 1; i <= count; i++)
			{
				float b = Lerp(-w, w, (float)i / count) + R(-0.11f, 0.11f);
				float h = row == 0 ? 0 : R(-0.012f, 0.004f);
				Color stone = new Color("c6bdaf").Lerp(new Color("9594a2"), R(0.03f, 0.62f));
				if (row == 0) PathReflectance += stone.SrgbToLinear() / count;
				Vector3 p = new(Trail(back) + a, h, back + 0.006f);
				Vector3 q = new(Trail(back) + b - 0.009f, h, back + 0.006f);
				Vector3 r = new(Trail(front) + b - 0.009f, h, front - 0.006f);
				Vector3 s = new(Trail(front) + a, h, front - 0.006f);
				_mesh.Quad(p, q, r, s, stone, Stone);
				Vector3 drop = Up * 0.065f;
				_mesh.Quad(p - drop, q - drop, q, p, stone, Stone);
				_mesh.Quad(q - drop, r - drop, r, q, stone, Stone);
				_mesh.Quad(r - drop, s - drop, s, r, stone, Stone);
				_mesh.Quad(s - drop, p - drop, p, s, stone, Stone);
				a = b;
			}
		}
	}

	private void Gate(Vector3 origin)
	{
		Color lacquer = new("aa2632");
		foreach (float side in new[] { -1f, 1f })
		{
			Vector3 Foot(float y) => origin + X * (side * (1.39f - 0.042f * y)) + Up * y;
			_mesh.Block(Foot(0.10f), new(0.62f, 0.24f, 0.62f), Granite, 0.81f, Stone);
			_mesh.Tube(Foot(0.19f), Foot(0.73f), 0.215f, 0.185f, Ink, 16);
			_mesh.Tube(Foot(0.7f), Foot(3.58f), 0.171f, 0.151f, Red, 24, Lacquer);
			foreach (float y in new[] { 0.24f, 0.65f, 0.73f, 2.87f, 3.39f })
				_mesh.Tube(Foot(y), Foot(y + 0.038f), 0.202f, 0.202f, Gold, 16);
			foreach (float y in new[] { 0.82f, 2.75f, 3.16f })
				_mesh.Tube(Foot(y) + Z * 0.15f, Foot(y) + Z * 0.19f, 0.046f, 0.033f, Gold, 8);
			_mesh.Block(Foot(3.49f), new(0.51f, 0.17f, 0.54f), lacquer, 1.16f);
		}
		_mesh.Block(origin + Up * 2.99f, new(3.78f, 0.18f, 0.18f), Red);
		_mesh.Block(origin + Up * 3.02f, new(3.82f, 0.037f, 0.19f), Gold);
		foreach (float end in new[] { -1.87f, 1.87f })
			_mesh.Block(origin + Up * 2.99f + X * end, new(0.088f, 0.195f, 0.225f), Ink);
		_mesh.Block(origin + Up * 3.36f, new(0.24f, 0.60f, 0.20f), lacquer);
		_mesh.Block(origin + Up * 3.27f + Z * 0.145f, new(0.46f, 0.72f, 0.12f), Gold);
		_mesh.Block(origin + Up * 3.27f + Z * 0.21f, new(0.386f, 0.65f, 0.025f), Ink);
		foreach (float y in new[] { 3.15f, 3.38f })
			_mesh.Tube(origin + Up * y + Z * 0.22f, origin + Up * y + Z * 0.24f, 0.078f, 0.078f, Gold, 4);
		// Swept eaves, stepped lower rail, rope and folded paper streamers.
		Vector3 Eave(float t) => origin + X * (t * 2.25f) + Up * (3.59f + 0.28f * Pow(Abs(t), 3f));
		Vector3 Rope(float t) => origin + X * (t * 1.3f) + Up * (2.56f + 0.26f * t * t) + Z * 0.125f;
		for (int i = -16; i < 16; i++)
		{
			float t = i / 16f, u = (i + 1) / 16f;
			Vector3 a = Eave(t), b = Eave(u);
			_mesh.Tube(a, b, 0.16f, 0.16f, Red, 4);
			_mesh.Tube(a + Up * 0.12f, b + Up * 0.12f, 0.194f, 0.194f, Ink, 6);
			_mesh.Tube(a + Up * 0.09f + Z * 0.178f, b + Up * 0.09f + Z * 0.178f, 0.018f, 0.018f, Gold, 5);
			_mesh.Tube(Rope(t), Rope(u), 0.026f, 0.026f, i % 2 == 0 ? Gold : new Color("bd743d"), 7);
			if (i % 6 != 0) continue;
			Vector3 ribbon = Rope(t);
			for (int j = 0; j < 4; j++)
			{
				Vector3 next = ribbon - Up * 0.083f + X * (j % 2 == 0 ? 0.074f : -0.056f);
				_mesh.Quad(ribbon, ribbon + X * 0.083f, next + X * 0.083f, next, Colors.FloralWhite, Grass);
				ribbon = next;
			}
		}
	}

	private void Lantern(Node3D root, Vector3 pos, float s)
	{
		root.AddChild(new OmniLight3D
		{
			Position = pos + Up * (1.073f * s), LightColor = new Color("ffad58"),
			OmniRange = 2.3f * s, Visible = false,
			ShadowCasterMask = 1 | LightingPreview.CharacterLightLayer,
			ShadowBias = 0.025f, ShadowNormalBias = 0.65f, ShadowBlur = 1.15f,
		});
		void Slab(float y, float h, float w, float top, Color c)
			=> _mesh.Block(pos + Up * (y * s), new Vector3(w, h, w) * s, c, top, Stone);
		Slab(0.06f, 0.17f, 0.56f, 0.8f, Granite);
		Slab(0.2f, 0.14f, 0.40f, 0.62f, Granite);
		Slab(0.282f, 0.04f, 0.265f, 1f, Ink);
		Slab(0.5f, 0.50f, 0.205f, 0.82f, Granite);
		Slab(0.68f, 0.055f, 0.23f, 1f, Ink);
		Slab(0.722f, 0.045f, 0.29f, 1f, Granite);
		Slab(0.84f, 0.07f, 0.50f, 1f, Ink);
		Slab(0.78f, 0.14f, 0.25f, 1.9f, Granite);
		Slab(0.87f, 0.08f, 0.54f, 1f, Granite);
		_mesh.Block(pos + Up * (1.073f * s), new Vector3(0.32f, 0.34f, 0.32f) * s, new Color("ffb04f"), 1f, Light);
		for (int i = -1; i <= 1; i++)
			for (int j = -1; j <= 1; j++)
				if (i != 0 || j != 0)
					_mesh.Block(pos + new Vector3(0.17f * i, 1.07f, 0.17f * j) * s, new Vector3(0.04f, 0.35f, 0.04f) * s, Ink);
		Slab(1.24f, 0.05f, 0.47f, 1f, Ink);
		Slab(1.26f, 0.075f, 0.65f, 1f, Ink);
		Slab(1.31f, 0.042f, 0.67f, 0.95f, new Color("677770"));
		for (int j = 0; j < 2; j++)
			_mesh.Block(pos + Up * ((0.99f + 0.16f * j) * s), new Vector3(0.385f, 0.018f, 0.385f) * s, Ink);
		Slab(1.38f, 0.18f, 0.65f, 0.32f, Granite);
		Slab(1.48f, 0.04f, 0.23f, 0.9f, Ink);
		_mesh.Tube(pos + Up * (1.50f * s), pos + Up * (1.565f * s), 0.098f * s, 0.111f * s, Granite, 8);
		_mesh.Tube(pos + Up * (1.565f * s), pos + Up * (1.69f * s), 0.111f * s, 0.015f * s, Granite, 8);
	}
}
