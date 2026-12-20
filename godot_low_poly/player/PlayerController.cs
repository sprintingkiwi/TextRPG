using Godot;
using System;
using PhantomCamera;

public partial class PlayerController : CharacterBody3D
{
	// In EDITOR
	[Export] public string[] loopAnimations;
	[Export] public float MouseSensitivity = 0.1f;
	[Export] public Node3D phantomCamera;



	// Istanza del Character per dati RPG
	public PlayerCharacter Character {get;} = new PlayerCharacter();



	// PRIVATI
	// Animazioni e movimento player
	private const float Speed = 4.0f;
	private const float TurnSpeed = 2.5f;
	private const float Gravity = 9.8f;
	private AnimationPlayer _animationPlayer = null!;
	private string _currentAnimation = "";

	// Mouse e rotazione camera
	private float _yawDegrees = 0.0f;
	private PhantomCamera3D _camera;



	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		Input.MouseMode = Input.MouseModeEnum.Captured;

		_camera = PhantomCamera3DExtensions.AsPhantomCamera3D(phantomCamera);

		_animationPlayer = GetNode<AnimationPlayer>("Skeleton_Warrior/AnimationPlayer");

		foreach (string animName in loopAnimations)
		{
			Animation animation = _animationPlayer.GetAnimation(animName);
			animation.LoopMode = Animation.LoopModeEnum.Linear;
		}

		PlayAnimation("Idle");
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		InputEventMouseMotion motion = @event as InputEventMouseMotion;
		if (motion != null)
		{
			_yawDegrees -= motion.Relative.X * MouseSensitivity;
			_yawDegrees = Mathf.Wrap(_yawDegrees, 0.0f, 360.0f);
		}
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
		// ROTAZIONE
		// float turnInput = Input.GetAxis("rotate_right", "rotate_left");
		// RotateY(turnInput * TurnSpeed * (float)delta);
		Vector3 rotation = new Vector3(0.0f, _yawDegrees, 0.0f);
		_camera.SetThirdPersonRotationDegrees(rotation);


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


		// Gestione INPUT
		if (forwardInput > 0.01f)
		{
			// animazione cammina
			PlayAnimation("Walking_A");

			// il mouse ruota camera e player assieme solo quando il player cammina
			_camera.SetThirdPersonRotationDegrees(RotationDegrees);
			RotationDegrees = rotation;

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
