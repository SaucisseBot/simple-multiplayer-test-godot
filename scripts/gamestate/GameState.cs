using Godot;

public partial class GameState : Node
{
	public bool GameStarted { get; private set; } = false;

	public void StartGame()
	{
		if (!Multiplayer.IsServer())
			return;

		GameStarted = true;
		GD.Print("Game started");
	}

	public void StopGame()
	{
		if (!Multiplayer.IsServer())
			return;

		GameStarted = false;
		GD.Print("Game stopped");
	}
}
