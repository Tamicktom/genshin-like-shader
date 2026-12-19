using System.Collections.Generic;
using Godot;
using static Godot.Mathf;

/// <summary>Batch the static scenery into one draw per group, including its vertex paint.</summary>
internal sealed class GardenMesh
{
	// UV.x matches the treatments in outdoor_land.gdshader. Zero is reserved for the lawn.
	internal enum Paint { Wood = 1, Stone, Grass, Blossom, Light, Bark, Lacquer, Paper }
	private readonly List<Vector3> _points = new();
	private readonly List<Vector3> _normals = new();
	private readonly List<Color> _colors = new();
	private readonly List<Vector2> _uvs = new();
	private readonly List<int> _indices = new();

	private void Point(Vector3 p, Vector3 n, Color color, Paint paint)
	{
		_points.Add(p);
		_normals.Add(n);
		_colors.Add(color);
		_uvs.Add(new Vector2((float)paint, 0));
	}

	public void Tri(Vector3 a, Vector3 b, Vector3 c, Color color, Paint paint, Color? tip = null)
	{
		int i = _points.Count;
		Vector3 n = (c - a).Cross(b - a).Normalized();
		Point(a, n, color, paint);
		Point(b, n, color, paint);
		Point(c, n, tip ?? color, paint);
		_indices.Add(i); _indices.Add(i + 1); _indices.Add(i + 2);
	}

	public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color, Paint paint)
	{
		int i = _points.Count;
		Vector3 n = (c - a).Cross(b - a).Normalized();
		Point(a, n, color, paint);
		Point(b, n, color, paint);
		Point(c, n, color, paint);
		Point(d, n, color, paint);
		_indices.Add(i); _indices.Add(i + 1); _indices.Add(i + 2);
		_indices.Add(i); _indices.Add(i + 2); _indices.Add(i + 3);
	}

	public void Block(Vector3 center, Vector3 size, Color color, float top = 1f, Paint paint = Paint.Wood)
	{
		Vector3 x = Vector3.Right * (size.X * 0.5f), z = Vector3.Back * (size.Z * 0.5f);
		Vector3 a = center - Vector3.Up * (size.Y * 0.5f), b = center + Vector3.Up * (size.Y * 0.5f);
		Vector3 u = x * top, v = z * top;
		Quad(a - x - z, a + x - z, b + u - v, b - u - v, color, paint);
		Quad(a + x - z, a + x + z, b + u + v, b + u - v, color, paint);
		Quad(a + x + z, a - x + z, b - u + v, b + u + v, color, paint);
		Quad(a - x + z, a - x - z, b - u - v, b - u + v, color, paint);
		Quad(b - u - v, b + u - v, b + u + v, b - u + v, color, paint);
		Quad(a - x + z, a + x + z, a + x - z, a - x - z, color, paint);
	}

	public void Tube(Vector3 a, Vector3 b, float lower, float upper, Color color, int sides = 9, Paint paint = Paint.Wood)
	{
		Vector3 axis = (b - a).Normalized();
		Vector3 x = axis.Cross(Abs(axis.Y) > 0.9f ? Vector3.Back : Vector3.Up).Normalized();
		Vector3 z = x.Cross(axis);
		Vector3 prev = x;
		for (int i = 1; i <= sides; i++)
		{
			float angle = Tau * i / sides;
			Vector3 next = x * Cos(angle) + z * Sin(angle);
			Quad(a + prev * lower, a + next * lower, b + next * upper, b + prev * upper, color, paint);
			Tri(b, b + prev * upper, b + next * upper, color, paint);
			prev = next;
		}
	}

	public void Flush(Node3D parent, string name, ShaderMaterial material, bool shadows = true)
	{
		var data = new Godot.Collections.Array();
		data.Resize((int)Mesh.ArrayType.Max);
		data[(int)Mesh.ArrayType.Vertex] = _points.ToArray();
		data[(int)Mesh.ArrayType.Normal] = _normals.ToArray();
		data[(int)Mesh.ArrayType.Color] = _colors.ToArray();
		data[(int)Mesh.ArrayType.TexUV] = _uvs.ToArray();
		data[(int)Mesh.ArrayType.Index] = _indices.ToArray();
		var mesh = new ArrayMesh();
		mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, data);
		var node = new MeshInstance3D { Name = name, Mesh = mesh, MaterialOverride = material };
		if (!shadows) node.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
		parent.AddChild(node);
		_points.Clear(); _normals.Clear(); _colors.Clear(); _uvs.Clear(); _indices.Clear();
	}
}
