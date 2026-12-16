using Godot;
using static Godot.Mathf;
using static GardenMesh.Paint;

internal sealed partial class CliffGarden
{
	private static readonly Color Bark = new("593749"), Leaves = new("357973");
	private static readonly Color Pink = new("f78fb8"), Blush = new("ffd8dc");

	private void Mound(Vector3 pos, Vector3 scale, Color color, GardenMesh.Paint paint, int sides = 8)
	{
		// Asymmetric rings keep repeated crowns and cliff faces distinct.
		float phase = R(0, Tau);
		Vector3 apex = pos + Up * scale.Y + Disk(0.17f) * scale;
		Vector3 bottom = pos - Up * scale.Y;
		var middle = new Vector3[sides];
		var rim = new Vector3[sides];
		for (int i = 0; i < sides; i++)
		{
			float a = phase + Tau * i / sides;
			Vector3 v = (X * Cos(a) + Z * Sin(a)) * R(0.80f, 1.16f);
			middle[i] = pos + (v + Up * R(-0.39f, 0.05f)) * scale;
			rim[i] = pos + (v * R(0.52f, 0.88f) + Up * R(0.40f, 0.77f)) * scale;
		}
		for (int i = 0; i < sides; i++)
		{
			int j = (i + 1) % sides;
			_mesh.Tri(middle[j], middle[i], bottom, color.Darkened(0.17f), paint);
			_mesh.Quad(middle[i], middle[j], rim[j], rim[i], color, paint);
			_mesh.Tri(rim[i], rim[j], apex, color.Lightened(0.07f), paint);
		}
	}

	private void Crown(Vector3 center, float s)
	{
		Color color = Pink.Lerp(Blush, R(0.08f, 0.65f));
		Mound(center, new Vector3(1, 0.50f, 0.87f) * s, color, Blossom);
		// Looser blossom sprays at the canopy silhouette.
		for (int i = 0; i < 18; i++)
		{
			Vector3 pos = center + (Disk(0.96f) + Up * R(-0.31f, 0.35f)) * s;
			float r = R(0.19f, 0.47f) * s;
			Color petal = color.Lerp(pos.Y < center.Y ? new Color("c45a95") : Blush, R(0.1f, 0.68f));
			Mound(pos, new Vector3(1, 0.61f, 1) * r, petal, Blossom, 6);
			for (int j = 0; j < 18; j++)
			{
				Vector3 a = pos + (Disk(1.34f) + Up * R(-0.49f, 0.60f)) * r;
				Vector3 b = a + (Disk(1f) + Up * R(-0.8f, 0.8f)) * (s * 0.135f);
				Vector3 w = (X + Up * R(-0.6f, 0.6f) + Z * R(-1f, 1f)) * s * 0.038f;
				_mesh.Quad(a - w, b, b + w * 0.42f, a + w, petal, Grass);
			}
		}
	}

	private void Cherry(Vector3 foot, float size, float lean)
	{
		Vector3 trunk = foot;
		for (int root = 0; root < 7; root++)
		{
			Vector3 offset = X.Rotated(Up, root * Tau / 7f);
			_mesh.Tube(foot + Up * 0.37f * size, foot + offset * 0.67f * size, 0.15f * size, 0.045f * size, Bark, 7, GardenMesh.Paint.Bark);
		}
		for (int i = 0; i < 5; i++)
		{
			Vector3 next = trunk + new Vector3(lean * 0.18f + R(-0.29f, 0.29f), 0.6f, R(-0.12f, 0.12f)) * size;
			_mesh.Tube(trunk - Up * (0.08f * size), next, (0.27f - 0.04f * i) * size, (0.23f - 0.04f * i) * size, Bark, 10, GardenMesh.Paint.Bark);
			trunk = next;
			if (i < 1) continue;
			for (int k = 0; k < 2; k++)
			{
				float angle = i * 2.26f + k * Pi + lean;
				Vector3 dir = X * Cos(angle) + Z * Sin(angle);
				Vector3 elbow = trunk + (dir * 0.73f + Up * R(0.23f, 0.77f)) * size;
				Vector3 tip = elbow + (dir * R(0.55f, 1.19f) + Up * R(0.48f, 0.94f)) * size;
				_mesh.Tube(trunk, elbow, 0.14f * size, 0.085f * size, Bark, 10, GardenMesh.Paint.Bark);
				_mesh.Tube(elbow, tip, 0.089f * size, 0.029f * size, Bark, 10, GardenMesh.Paint.Bark);
				Crown(tip, size * R(0.78f, 1.32f));
				for (int twig = 0; twig < 5; twig++)
				{
					float f = 0.31f + twig * 0.14f;
					Vector3 start = elbow.Lerp(tip, f);
					Vector3 end = start + (dir.Rotated(Up, twig * 1.89f) * 0.65f + Up * (0.40f + f * 0.27f)) * size;
					_mesh.Tube(start, end, 0.035f * size, 0.008f * size, Bark, 6);
				}
				for (int j = -1; j <= 1; j += 2)
				{
					Vector3 off = elbow + (dir.Rotated(Up, j * 0.95f) * 0.85f + Up * R(0.25f, 1.1f)) * size;
					_mesh.Tube(elbow, off, 0.063f * size, 0.014f * size, Bark, 6, GardenMesh.Paint.Bark);
					Crown(off, 0.62f * size);
				}
			}
		}
	}

	private void Trees()
	{
		Cherry(new(-3.91f, -0.08f, -3.78f), 1.04f, -0.15f);
		Cherry(new(7.7f, -0.08f, -6.4f), 0.96f, -0.6f);
		Cherry(new(5.7f, -0.08f, 2.26f), 1.3f, 0.54f);
		Cherry(new(-7.8f, -0.08f, 3.35f), 1.05f, -0.26f);
		Cherry(new(2.35f, -0.08f, 12.6f), 1.24f, 0.6f);
		for (int i = 0; i < 112; i++)
		{
			Vector3 p = new(R(-12, 12), -0.17f, R(-7.8f, 12f));
			if (Abs(p.X) < 3.7f || Abs(p.X - Trail(p.Z)) < 2.0f) continue;
			float r = R(0.5f, 1.7f);
			Mound(p, new Vector3(r, 0.65f * r, r), Leaves.Lerp(new Color("70af56"), R(0, 1)), Blossom);
		}
	}

	private void Meadow()
	{
		Color dark = new("337664"), sun = new("bdd952");
		for (int i = 0; i < 25600; i++)
		{
			Vector3 p = new(R(-8, 8), -0.053f, R(-7.99f, 8f));
			float edge = Abs(p.X - Trail(p.Z));
			if (edge < R(0.89f, 1.17f)) continue;
			float patch = Sin(3 * p.X + p.Z) * Cos(2 * p.Z);
			float height = R(0.05f, 0.22f) * (1.0f + 0.38f * patch);
			Color tip = sun.Lerp(new Color("60be7a"), 0.49f + 0.38f * patch).Lightened(R(0, 0.13f));
			for (int j = 0; j < 4; j++)
			{
				Vector3 basePos = p + Disk(0.11f);
				Vector3 w = X * R(0.009f, 0.029f) + Z * R(-0.025f, 0.025f);
				Vector3 blade = (Up * R(0.58f, 1.14f) + Disk(0.72f) + X * 0.35f) * height;
				_mesh.Tri(basePos - w, basePos + w, basePos + blade, dark, Grass, tip);
			}
		}
		for (int i = 0; i < 185; i++)
		{
			Vector3 center = new(R(-6.2f, 6.2f), -0.03f, R(-7.51f, 6f));
			if (Abs(center.X - Trail(center.Z)) < 1.42f) continue;
			Color col = i % 3 == 0 ? new Color("fff6cd") : new Color("a985fa");
			for (int j = 0; j < 13; j++)
			{
				Vector3 p = center + Disk(0.47f);
				float h = R(0.18f, 0.42f);
				Vector3 top = p + Up * h + Disk(0.12f);
				_mesh.Tri(p - X * 0.008f, p + X * 0.008f, top, dark, Grass);
				for (int n = 0; n < 5; n++)
				{
					float a = n * Tau / 5.0f;
					Vector3 v = X * Cos(a) + (Up * 0.72f + Z * 0.68f) * Sin(a);
					Vector3 side = v.Cross(Up - Z) * 0.012f;
					Vector3 petal = top + v * R(0.032f, 0.055f);
					_mesh.Tri(petal - side, petal + side, top, col, Grass, col.Darkened(0.23f));
				}
				_mesh.Tri(top - X * 0.012f, top + X * 0.012f, top + Up * 0.015f, Gold, Grass);
			}
		}
		// Fallen petals on the path and loose blossom caught in the air.
		for (int i = 0; i < 500; i++)
		{
			Vector3 p = new(R(-4.5f, 4.5f), R(0.15f, 3.6f), R(-6f, 0.42f));
			if (i < 290) p = new(Trail(p.Z) + R(-1, 1), 0.008f, p.Z);
			else if (Abs(p.X) < 0.66f) continue;
			Vector3 v = (X + Z * R(-1, 1)) * R(0.009f, 0.036f);
			Vector3 w = i < 290 ? Z * 0.012f : (Up + X * R(-1, 1)) * 0.016f;
			_mesh.Quad(p - v, p - w, p + v, p + w, Pink.Lerp(Blush, R(0.2f, 1)), Grass);
		}
	}

	private void Islands()
	{
		// A rocky spit with a dark fringe of pines marks the middle distance.
		for (int i = 0; i < 20; i++)
		{
			float x = 4.0f + i * 0.95f;
			float z = -33f + R(-2, 2);
			float h = R(0.75f, 1.7f) + 1.5f * Sin(i * 0.4f) + 0.15f * i;
			Vector3 rock = new(x, -1.85f, z);
			Mound(rock, new Vector3(3.4f, h, 3.3f), new Color("35547a"), Stone);
			for (int j = 0; j < 7; j++)
			{
				Vector3 pine = rock + Disk(1.7f) + Up * h * 0.57f;
				float size = R(0.39f, 1.27f);
				for (int tier = 0; tier < 3; tier++)
				{
					Vector3 b = pine + Up * (0.44f * tier * size);
					_mesh.Tube(b, b + Up * size * 0.72f, (0.54f - 0.089f * tier) * size, 0.012f, new Color("254e62"), 6);
				}
			}
		}
		for (int i = 0; i < 35; i++)
		{
			float x = R(4, 22);
			Vector3 rock = new(x, -1.69f, -28f + R(-1.8f, 2.8f));
			float r = R(0.33f, 1.8f);
			Mound(rock, new Vector3(r, r * 0.55f, r), new Color("46597b"), Stone, 7);
		}
		// Layer the coastline in depth so the atmospheric fog separates ridges.
		for (int i = 0; i < 53; i++)
		{
			float a = Tau * i / 53;
			float distance = R(54, 118);
			Vector3 p = new(Sin(a) * distance, -4f, -Cos(a) * distance);
			float size = R(6, 14);
			Color rock = new Color("233979").Lerp(new Color("6b6ca7"), R(0, 1));
			Mound(p, new Vector3(size * 1.3f, R(0.55f, 1.24f) * size, size), rock, Stone, 13);
		}
		for (int i = 0; i < 18; i++)
		{
			float a = i * Tau / 18 - 0.33f;
			if (Abs(Sin(a)) < 0.52f) continue;
			Vector3 p = new(Sin(a) * 34f, -2.1f, -Cos(a) * 34f);
			float size = R(2.9f, 6.7f);
			Mound(p, new Vector3(size * 1.45f, size * 0.78f, size), new Color("416887"), Stone, 10);
			for (int n = 0; n < 13; n++)
			{
				Vector3 tree = p + Disk(size * 0.83f) + Up * (size * 0.5f);
				_mesh.Tube(tree, tree + Up * R(1.28f, 3.15f), R(0.32f, 0.86f), 0.03f, Leaves, 6);
			}
		}
	}
}
