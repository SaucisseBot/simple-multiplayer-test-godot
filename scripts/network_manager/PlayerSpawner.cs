using Godot;
using System.Collections.Generic;

/// <summary>
/// Handles networked player spawning and despawning.
///
/// This node is expected to be a child of NetworkManager:
///
/// Main
/// ├─ NetworkManager
/// │  └─ PlayerSpawner
/// └─ World
///    └─ Players
///
/// Responsibilities:
/// - Spawn the host player.
/// - Spawn newly connected peers.
/// - Despawn disconnected peers.
/// - Assign multiplayer authority to each player.
/// - Mirror player spawns on all connected clients.
///
/// This class should not handle movement, camera, input, combat, or gameplay rules.
/// </summary>
public partial class PlayerSpawner : Node
{
	[Export] public PackedScene PlayerScene;

	// PlayerSpawner is under Main/NetworkManager/PlayerSpawner.
	// "../../World/Players" goes back to Main, then into World/Players.
	[Export] public NodePath PlayersPath = "../../World/Players";

	private Node3D _players;

	// Runtime player instances currently present on this peer.
	private readonly Dictionary<long, Player> _spawnedPlayers = new();

	// Stable spawn positions per peer.
	// The server owns this data and broadcasts it to clients.
	private readonly Dictionary<long, Vector3> _spawnPositions = new();

	public override void _Ready()
	{
		_players = GetNode<Node3D>(PlayersPath);

		// These signals are emitted on all peers, but only the server is allowed
		// to decide who gets spawned or despawned.
		Multiplayer.PeerConnected += OnPeerConnected;
		Multiplayer.PeerDisconnected += OnPeerDisconnected;

		// NetworkManager creates the server peer in its _Ready().
		// We defer host spawning by one frame so Multiplayer.IsServer()
		// reflects the initialized network state.
		CallDeferred(nameof(SpawnHostIfServer));
	}

	/// <summary>
	/// Spawns the host player on the server.
	/// The server always has peer ID 1 in Godot high-level multiplayer.
	/// </summary>
	private void SpawnHostIfServer()
	{
		if (!Multiplayer.IsServer())
			return;

		SpawnPlayer(1, GetSpawnPosition(1));
	}

	/// <summary>
	/// Called when a new peer connects.
	///
	/// The server:
	/// - creates the new player locally
	/// - broadcasts all known player spawns to every client
	/// </summary>
	private void OnPeerConnected(long peerId)
	{
		GD.Print($"Peer connected: {peerId}");

		if (!Multiplayer.IsServer())
			return;

		Vector3 spawnPosition = GetSpawnPosition(peerId);
		SpawnPlayer(peerId, spawnPosition);

		// Broadcast the complete spawn list.
		// Existing players are ignored locally because SpawnPlayer checks duplicates.
		foreach (var pair in _spawnPositions)
			Rpc(nameof(ClientSpawnPlayer), pair.Key, pair.Value);
	}

	/// <summary>
	/// Called when a peer disconnects.
	///
	/// Only the server decides despawns, then replicates the despawn to clients.
	/// </summary>
	private void OnPeerDisconnected(long peerId)
	{
		GD.Print($"Peer disconnected: {peerId}");

		if (!Multiplayer.IsServer())
			return;

		DespawnPlayer(peerId);
		_spawnPositions.Remove(peerId);

		Rpc(nameof(ClientDespawnPlayer), peerId);
	}

	/// <summary>
	/// Returns a stable spawn position for a peer.
	///
	/// The position is generated once and then reused.
	/// This prevents players from moving if the spawn list is rebroadcast.
	/// </summary>
	private Vector3 GetSpawnPosition(long peerId)
	{
		if (_spawnPositions.TryGetValue(peerId, out Vector3 existing))
			return existing;

		float offset = _spawnPositions.Count * 3.0f;
		Vector3 position = new Vector3(offset, 1.0f, 0.0f);

		_spawnPositions[peerId] = position;
		return position;
	}

	/// <summary>
	/// Instantiates a Player scene on this peer.
	///
	/// Important:
	/// The authority must match the peer that owns the player.
	/// This is what allows each client to control only its own Player.
	/// </summary>
	private void SpawnPlayer(long peerId, Vector3 position)
	{
		if (PlayerScene == null)
		{
			GD.PrintErr("PlayerScene is not assigned.");
			return;
		}

		if (_players == null)
		{
			GD.PrintErr("Players container is null.");
			return;
		}

		// Avoid duplicate players when the server rebroadcasts the full spawn list.
		if (_spawnedPlayers.ContainsKey(peerId))
			return;

		var player = PlayerScene.Instantiate<Player>();

		player.Name = peerId.ToString();
		player.SetMultiplayerAuthority((int)peerId);

		// Add to the tree before setting GlobalPosition.
		// Global transforms require the node to be inside the scene tree.
		_players.AddChild(player);
		player.GlobalPosition = position;

		_spawnedPlayers[peerId] = player;

		GD.Print($"Spawned player {peerId}, authority: {player.GetMultiplayerAuthority()}");
	}

	/// <summary>
	/// Removes a spawned player from this peer.
	/// </summary>
	private void DespawnPlayer(long peerId)
	{
		if (!_spawnedPlayers.TryGetValue(peerId, out Player player))
			return;

		player.QueueFree();
		_spawnedPlayers.Remove(peerId);
	}

	/// <summary>
	/// Server -> Clients.
	///
	/// Spawns a player on client machines.
	/// The RPC mode is Authority because only the server should call it.
	/// </summary>
	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = false, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void ClientSpawnPlayer(long peerId, Vector3 position)
	{
		SpawnPlayer(peerId, position);
	}

	/// <summary>
	/// Server -> Clients.
	///
	/// Removes a player on client machines.
	/// </summary>
	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = false, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void ClientDespawnPlayer(long peerId)
	{
		DespawnPlayer(peerId);
	}
}