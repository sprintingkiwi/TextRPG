using Godot;
using System;

public partial class PlayerController : CharacterBody3D
{
	// In EDITOR
	[Export] public string[] loopAnimations;


	// Istanza del Character per dati RPG
	public PlayerCharacter Character {get;} = new PlayerCharacter();
	

	// Privati
	private const float Speed = 4.0f;
	private const float TurnSpeed = 2.5f;
	private const float Gravity = 9.8f;
	private AnimationPlayer _animationPlayer = null!;
	private string _currentAnimation = "";



	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		_animationPlayer = GetNode<AnimationPlayer>("Skeleton_Warrior/AnimationPlayer");

		foreach (string animName in loopAnimations)
		{
			Animation animation = _animationPlayer.GetAnimation(animName);
			animation.LoopMode = Animation.LoopModeEnum.Linear;
		}

		PlayAnimation("Idle");
	}

	private void PlayAnimation(string animationName)
	{
		if (_currentAnimation == animationName)
			return;

		_animationPlayer.Play(animationName);
		_currentAnimation = animationName;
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



		// GET INPUT
		float forwardInput = Input.GetActionStrength("move_forward");
		bool attacco = Input.GetActionStrength("attacco") > 0.01f;


		// MUOVE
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


		// ANIMAZIONE
		if (forwardInput > 0.01f)
		{
			PlayAnimation("Walking_A");
		}
		else if (attacco)
		{
			PlayAnimation("1H_Melee_Attack_Slice_Diagonal");
		}
		else
		{
			PlayAnimation("Idle");
		}
	}
	
}
