using Godot;

public partial class PlayerMotor : Node
{
	[Export] public float Speed = 6.0f;
	[Export] public float Gravity = 20.0f;

	private Player _player;

	public void Initialize(Player player)
	{
		_player = player;
	}

	public void Move(Vector2 input, float yaw, double delta)
	{
		Vector3 rotation = _player.Rotation;
		rotation.Y = yaw;
		_player.Rotation = rotation;

		Vector3 direction = _player.GlobalTransform.Basis * new Vector3(input.X, 0.0f, input.Y);
		direction.Y = 0.0f;
		direction = direction.Normalized();

		Vector3 velocity = _player.Velocity;

		velocity.X = direction.X * Speed;
		velocity.Z = direction.Z * Speed;

		if (!_player.IsOnFloor())
			velocity.Y -= Gravity * (float)delta;
		else if (velocity.Y < 0.0f)
			velocity.Y = 0.0f;

		_player.Velocity = velocity;
		_player.MoveAndSlide();
	}
}