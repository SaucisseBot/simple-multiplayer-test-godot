using Godot;

public partial class PlayerCamera : Node
{
	[Export] public float MouseSensitivity = 0.002f;

	private Player _player;
	private Node3D _head;
	private Camera3D _camera;

	public void Initialize(Player player)
	{
		_player = player;

		_head = _player.GetNode<Node3D>("Head");
		_camera = _player.GetNode<Camera3D>("Head/Camera3D");

		bool isLocal = _player.IsMultiplayerAuthority();

		_camera.Current = isLocal;

		if (isLocal)
			Input.MouseMode = Input.MouseModeEnum.Captured;
	}

	public override void _Input(InputEvent @event)
	{
		if (_player == null)
			return;

		if (!_player.IsMultiplayerAuthority())
			return;

		if (@event is not InputEventMouseMotion mouse)
			return;

		_player.RotateY(-mouse.Relative.X * MouseSensitivity);
		_head.RotateX(-mouse.Relative.Y * MouseSensitivity);

		Vector3 headRotation = _head.Rotation;
		headRotation.X = Mathf.Clamp(
			headRotation.X,
			Mathf.DegToRad(-80),
			Mathf.DegToRad(80)
		);
		_head.Rotation = headRotation;
	}
}