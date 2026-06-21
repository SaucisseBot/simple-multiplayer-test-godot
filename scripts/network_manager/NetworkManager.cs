using Godot;
using System;

/// <summary>
/// Owns the low-level multiplayer connection lifecycle.
///
/// Responsibilities:
/// - Start a host/server.
/// - Join an existing host.
/// - Report connection events.
///
/// This class should not spawn players, enemies, objects, or contain gameplay logic.
/// Spawning is delegated to child systems such as PlayerSpawner.
/// </summary>
public partial class NetworkManager : Node
{
	private const int Port = 7777;
	private const int MaxPlayers = 8;

	public override void _Ready()
	{
		// Client-side connection events.
		// These are mostly used for feedback, debugging, and later UI state.
		Multiplayer.ConnectedToServer += OnConnectedToServer;
		Multiplayer.ConnectionFailed += OnConnectionFailed;
		Multiplayer.ServerDisconnected += OnServerDisconnected;

		// In the editor multi-instance runner, launch arguments are returned
		// by GetCmdlineArgs(), not GetCmdlineUserArgs().
		string[] args = OS.GetCmdlineArgs();
		GD.Print($"Run args: {string.Join(" ", args)}");

		if (Array.Exists(args, arg => arg == "host" || arg == "--host"))
			Host();
		else if (Array.Exists(args, arg => arg == "join" || arg == "--join"))
			Join("127.0.0.1");
	}

	/// <summary>
	/// Starts this instance as the host.
	///
	/// In this project model, the host is both:
	/// - the server
	/// - a player client
	/// </summary>
	public void Host()
	{
		var peer = new ENetMultiplayerPeer();
		Error error = peer.CreateServer(Port, MaxPlayers);

		if (error != Error.Ok)
		{
			GD.PrintErr($"Host failed: {error}");
			return;
		}

		// Assigning the peer activates Godot's high-level multiplayer API.
		Multiplayer.MultiplayerPeer = peer;

		GD.Print($"Server started on port {Port}");
		GD.Print($"Server ID: {Multiplayer.GetUniqueId()}");
	}

	/// <summary>
	/// Connects this instance to a host.
	/// </summary>
	public void Join(string ip)
	{
		var peer = new ENetMultiplayerPeer();
		Error error = peer.CreateClient(ip, Port);

		if (error != Error.Ok)
		{
			GD.PrintErr($"Join failed: {error}");
			return;
		}

		// The connection is asynchronous. OnConnectedToServer will be called
		// if the connection succeeds.
		Multiplayer.MultiplayerPeer = peer;

		GD.Print($"Connecting to {ip}:{Port}");
	}

	private void OnConnectedToServer()
	{
		GD.Print("Connected to server");
		GD.Print($"My ID: {Multiplayer.GetUniqueId()}");
	}

	private void OnConnectionFailed()
	{
		GD.PrintErr("Connection failed");
	}

	private void OnServerDisconnected()
	{
		GD.PrintErr("Disconnected from server");
	}
}