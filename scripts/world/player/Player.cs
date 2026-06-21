using Godot;

/// <summary>
/// Root player node.
///
/// This class only wires the player components together.
/// It should stay small: movement, camera, input and networking are handled
/// by dedicated child components.
/// </summary>
public partial class Player : CharacterBody3D
{
	public PlayerInput InputComponent { get; private set; }
	public PlayerMotor Motor { get; private set; }
	public PlayerCamera CameraController { get; private set; }
	public PlayerNetwork Network { get; private set; }

	public override void _Ready()
	{
		// Components are direct children of the Player scene.
		// If one of these paths breaks, the scene structure is wrong.
		InputComponent = GetNode<PlayerInput>("PlayerInput");
		Motor = GetNode<PlayerMotor>("PlayerMotor");
		CameraController = GetNode<PlayerCamera>("PlayerCamera");
		Network = GetNode<PlayerNetwork>("PlayerNetwork");

		// Every component receives a reference to the root Player.
		// This keeps components decoupled from hardcoded scene paths.
		InputComponent.Initialize(this);
		Motor.Initialize(this);
		CameraController.Initialize(this);
		Network.Initialize(this);

		GD.Print($"Player {Name} ready. Local: {IsMultiplayerAuthority()}, Authority: {GetMultiplayerAuthority()}");
	}
}