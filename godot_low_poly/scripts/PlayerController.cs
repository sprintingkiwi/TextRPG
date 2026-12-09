using Godot;
using System;

public partial class PlayerController : CharacterBody3D
{

	private const float Speed = 4.0f;
	private const float TurnSpeed = 2.5f;
	private const float Gravity = 9.8f;


	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)

	{
	}

	public override void _PhysicsProcess(double delta)
	{
		// RUOTA
		float turnInput = Input.GetAxis("rotate_right", "rotate_left");
		RotateY(turnInput * TurnSpeed * (float)delta);



		// MUOVE
		float forwardInput = Input.GetActionStrength("move_forward");
		
		Vector3 forward = -GlobalBasis.Z;
		Vector3 velocity = Velocity;

		velocity.X = forward.X * forwardInput * Speed;
		velocity.Z = forward.Z * forwardInput * Speed;

		if (IsOnFloor())
		{
			velocity.Y = 0;
		}
		else
		{
			velocity.Y -= Gravity * (float)delta;
		}

		Velocity = velocity;
		MoveAndSlide();
	}
	
}
