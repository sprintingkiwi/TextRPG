using Godot;
using System;

public partial class PlayerLight : SpotLight3D
{
	[Export] Node3D Player;

	Vector3 _offset;

	public override void _Ready()
	{
		base._Ready();
		_offset = Position;
	}

	public override void _Process(double delta)
	{
		base._Process(delta);
		Position = Player.Position + _offset;
	}
}
