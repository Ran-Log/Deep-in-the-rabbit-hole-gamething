namespace Tests.Integration;

using System.Threading.Tasks;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

// Feedback (a) de la Beta: un clic en la UI le devolvía el control al jugador con la pantalla abierta.
[TestSuite]
[RequireGodotRuntime]
public class UiStateTest
{
	[TestCase]
	public async Task CerrarUnaPantallaConOtraAbiertaNoDevuelveElControl()
	{
		var (menu, _, _) = await LoadScreens();
		var journal = GD.Load<PackedScene>("res://UI/JournalScreen.tscn").Instantiate<JournalScreen>();
		menu.GetParent().AddChild(journal);

		journal.Open();
		journal.Close();

		AssertThat(menu.IsOpen).IsTrue();
		AssertThat(UiState.PlayerHasControl).IsFalse();

		menu.Close();

		AssertThat(UiState.PlayerHasControl).IsTrue();
	}

	[TestCase]
	public async Task UnClicConLaEstacionAbiertaNoLeDevuelveElControl()
	{
		var (menu, _, rig) = await LoadScreens();

		var click = new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true };
		rig._Input(click);

		AssertThat(menu.IsOpen).IsTrue();
		AssertThat(UiState.PlayerHasControl).IsFalse();

		menu.Close();
	}

	// La estación abierta, más la cámara del jugador (la que antes recapturaba el mouse con el clic).
	private static async Task<(UpgradeMenu, PlayerEquipment, CameraRig)> LoadScreens()
	{
		var root = new Node();
		var menu = GD.Load<PackedScene>("res://UI/UpgradeMenu.tscn").Instantiate<UpgradeMenu>();
		var equipment = new PlayerEquipment();
		var rig = new CameraRig();
		rig.AddChild(new Camera3D { Name = "Camera3D" });

		root.AddChild(menu);
		root.AddChild(equipment);
		root.AddChild(rig);

		ISceneRunner runner = ISceneRunner.Load(root, autoFree: true);
		await runner.AwaitIdleFrame();

		menu.Open(equipment);
		return (menu, equipment, rig);
	}
}
