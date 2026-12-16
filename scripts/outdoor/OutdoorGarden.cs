using Godot;

/// <summary>Preview the same geometry in the editor, without saving generated meshes in the scene.</summary>
[Tool]
public partial class OutdoorGarden : Node3D
{
	public override void _Ready()
	{
		new CliffGarden().Build(this);
	}
}
