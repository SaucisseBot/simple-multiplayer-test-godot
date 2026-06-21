using Godot;

/// <summary>
/// Handles local camera activation and mouse look.
///
/// Only the player owned by this peer should process mouse input.
/// Remote players must never control the camera.
/// </summary>
public partial class PlayerCamera : Node
{
	[Export] public float MouseSensitivity = 0.002f;

	private Player _player;
	private Node3D _head;
	private Camera3D _camera;

	public void Initialize(Player player)
	{
		_player = player;

		// The camera rig is part of the Player scene.
		// Head rotates vertically, while the Player body rotates horizontally.
		_head = _player.GetNode<Node3D>("Head");
		_camera = _player.GetNode<Camera3D>("Head/Camera3D");

		bool isLocal = _player.IsMultiplayerAuthority();

		// Only the local player's camera is active.
		_camera.Current = isLocal;

		if (isLocal)
			Input.MouseMode = Input.MouseModeEnum.Captured;
	}

	public override void _Input(InputEvent @event)
	{
		if (_player == null)
			return;

		// Ignore mouse input for remote players.
		if (!_player.IsMultiplayerAuthority())
			return;

		if (@event is not InputEventMouseMotion mouse)
			return;

		// Horizontal look rotates the entire player body.
		_player.RotateY(-mouse.Relative.X * MouseSensitivity);

		// Vertical look rotates only the head/camera rig.
		_head.RotateX(-mouse.Relative.Y * MouseSensitivity);

		// Clamp pitch to avoid flipping the camera upside down.
		Vector3 headRotation = _head.Rotation;
		headRotation.X = Mathf.Clamp(
			headRotation.X,
			Mathf.DegToRad(-80),
			Mathf.DegToRad(80)
		);
		_head.Rotation = headRotation;
	}
}