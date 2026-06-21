using Godot;

/// <summary>
/// Handles network behavior for a player.
///
/// Current model:
/// - The owning client reads input and moves locally for responsiveness.
/// - The owning client sends input to the server.
/// - The server simulates the player using the latest received input.
/// - The server broadcasts authoritative position and yaw.
/// - Remote clients interpolate received state.
///
/// This is a simple prediction/interpolation model.
/// It does not yet implement full rollback/reconciliation.
/// </summary>
public partial class PlayerNetwork : Node
{
	[Export] public float RemoteInterpolationSpeed = 12.0f;

	private Player _player;

	private Vector3 _targetPosition;
	private float _targetYaw;
	private bool _hasNetworkState;

	// Last input received by the server for this player.
	// Used only on the server for players owned by remote clients.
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

	/// <summary>
	/// Runs on the owning client.
	/// Moves immediately for responsiveness, then sends input to the server.
	/// </summary>
	private void ClientLocalTick(double delta)
	{
		Vector2 input = _player.InputComponent.MoveInput;
		float yaw = _player.InputComponent.Yaw;

		_player.Motor.Move(input, yaw, delta);

		// Server peer ID is always 1 in Godot high-level multiplayer.
		RpcId(1, nameof(ServerReceiveInput), input, yaw);
	}

	/// <summary>
	/// Runs on the server for every player instance.
	/// The host player's input is local.
	/// Remote players use the last input received over the network.
	/// </summary>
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

	/// <summary>
	/// Runs on clients for players they do not own.
	/// Smoothly moves remote players toward the latest server state.
	/// </summary>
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

	/// <summary>
	/// Sends the authoritative server state to all clients.
	/// Only position and yaw are replicated here.
	/// Camera pitch is local-only and should not be synchronized.
	/// </summary>
	private void BroadcastState()
	{
		Rpc(nameof(ClientReceiveServerState), _player.GlobalPosition, _player.Rotation.Y);
	}

	/// <summary>
	/// Client -> Server.
	///
	/// The client never sends its position directly.
	/// It only sends input. The server remains responsible for simulation.
	/// </summary>
	[Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Unreliable)]
	private void ServerReceiveInput(Vector2 input, float yaw)
	{
		if (!Multiplayer.IsServer())
			return;

		long senderId = Multiplayer.GetRemoteSenderId();

		// Prevent one peer from controlling another peer's player.
		if (senderId != _player.GetMultiplayerAuthority())
			return;

		_serverInput = input;
		_serverYaw = yaw;
	}

	/// <summary>
	/// Server -> Clients.
	///
	/// Receives the latest authoritative state from the server.
	/// This RPC accepts AnyPeer at the Godot level, then manually validates
	/// that the sender is actually the server.
	/// </summary>
	[Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Unreliable)]
	private void ClientReceiveServerState(Vector3 position, float yaw)
	{
		// Ignore state updates not coming from the server.
		if (Multiplayer.GetRemoteSenderId() != 1)
			return;

		_targetPosition = position;
		_targetYaw = yaw;
		_hasNetworkState = true;
	}
}