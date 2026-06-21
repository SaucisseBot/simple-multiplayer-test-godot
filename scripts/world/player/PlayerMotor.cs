using Godot;

/// <summary>
/// Applies physical movement to the CharacterBody3D.
///
/// This component is network-agnostic:
/// it does not know whether movement comes from local input,
/// server simulation, AI, or replay.
/// </summary>
public partial class PlayerMotor : Node
{
	[Export] public float Speed = 6.0f;
	[Export] public float Gravity = 20.0f;

	private Player _player;

	public void Initialize(Player player)
	{
		_player = player;
	}

	/// <summary>
	/// Moves the player using a 2D input vector and a body yaw.
	///
	/// input.X = left/right
	/// input.Y = forward/backward
	/// yaw     = horizontal body rotation
	/// </summary>
	public void Move(Vector2 input, float yaw, double delta)
	{
		// Apply horizontal body rotation first.
		// Movement direction depends on this rotation.
		Vector3 rotation = _player.Rotation;
		rotation.Y = yaw;
		_player.Rotation = rotation;

		// Convert local input into world-space movement direction.
		Vector3 direction = _player.GlobalTransform.Basis * new Vector3(input.X, 0.0f, input.Y);
		direction.Y = 0.0f;
		direction = direction.Normalized();

		Vector3 velocity = _player.Velocity;

		velocity.X = direction.X * Speed;
		velocity.Z = direction.Z * Speed;

		// Keep vertical velocity independent from horizontal movement.
		// This prevents movement input from overwriting gravity.
		if (!_player.IsOnFloor())
			velocity.Y -= Gravity * (float)delta;
		else if (velocity.Y < 0.0f)
			velocity.Y = 0.0f;

		_player.Velocity = velocity;
		_player.MoveAndSlide();
	}
}