using Godot;

public partial class PlayerNetwork : Node
{
	[Export] public float RemoteInterpolationSpeed = 12.0f;

	private Player _player;

	private Vector3 _targetPosition;
	private float _targetYaw;
	private bool _hasNetworkState;

	private Vector2 _serverInput = Vector2.Zero;
	private float _serverYaw = 0.0f;

	public void Initialize(Player player)
	{
		_player = player;

		_targetPosition = _player.GlobalPosition;
		_targetYaw = _player.Rotation.Y;
	}

	public override void _PhysicsProcess(double delta)
	{
		if (_player == null)
			return;

		if (Multiplayer.IsServer())
		{
			ServerTick(delta);
			return;
		}

		if (_player.IsMultiplayerAuthority())
		{
			ClientLocalTick(delta);
			return;
		}

		RemoteTick(delta);
	}

	private void ClientLocalTick(double delta)
	{
		Vector2 input = _player.InputComponent.MoveInput;
		float yaw = _player.InputComponent.Yaw;

		_player.Motor.Move(input, yaw, delta);

		RpcId(1, nameof(ServerReceiveInput), input, yaw);
	}

	private void ServerTick(double delta)
	{
		if (_player.IsMultiplayerAuthority())
		{
			Vector2 input = _player.InputComponent.MoveInput;
			float yaw = _player.InputComponent.Yaw;

			_player.Motor.Move(input, yaw, delta);
			BroadcastState();
		}
		else
		{
			_player.Motor.Move(_serverInput, _serverYaw, delta);
			BroadcastState();
		}
	}

	private void RemoteTick(double delta)
	{
		if (!_hasNetworkState)
			return;

		float t = Mathf.Clamp((float)delta * RemoteInterpolationSpeed, 0.0f, 1.0f);

		_player.GlobalPosition = _player.GlobalPosition.Lerp(_targetPosition, t);

		Vector3 rot = _player.Rotation;
		rot.Y = Mathf.LerpAngle(rot.Y, _targetYaw, t);
		_player.Rotation = rot;
	}

	private void BroadcastState()
	{
		Rpc(nameof(ClientReceiveServerState), _player.GlobalPosition, _player.Rotation.Y);
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Unreliable)]
	private void ServerReceiveInput(Vector2 input, float yaw)
	{
		if (!Multiplayer.IsServer())
			return;

		long senderId = Multiplayer.GetRemoteSenderId();

		if (senderId != _player.GetMultiplayerAuthority())
			return;

		_serverInput = input;
		_serverYaw = yaw;
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Unreliable)]
	private void ClientReceiveServerState(Vector3 position, float yaw)
	{
		if (Multiplayer.GetRemoteSenderId() != 1)
			return;

		_targetPosition = position;
		_targetYaw = yaw;
		_hasNetworkState = true;
	}
}