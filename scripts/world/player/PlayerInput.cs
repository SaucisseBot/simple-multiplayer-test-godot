using Godot;

/// <summary>
/// Reads local player input.
///
/// This component does not move the player.
/// It only exposes the current input state to other systems.
/// </summary>
public partial class PlayerInput : Node
{
	public Vector2 MoveInput { get; private set; }
	public float Yaw { get; private set; }

	private Player _player;

	public void Initialize(Player player)
	{
		_player = player;
	}

	public override void _PhysicsProcess(double delta)
	{
		if (_player == null)
			return;

		// Only the local authority player reads keyboard/gamepad input.
		// Remote players receive their state from the network instead.
		if (!_player.IsMultiplayerAuthority())
			return;

		MoveInput = Input.GetVector(
			"move_left",
			"move_right",
			"move_forward",
			"move_backward"
		);

		// Yaw is sent with movement input so the server can simulate movement
		// in the same facing direction as the client.
		Yaw = _player.Rotation.Y;
	}
}