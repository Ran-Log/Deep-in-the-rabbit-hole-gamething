namespace Tests.Integration;

using System.Threading.Tasks;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

// Spec 202e: el golpe mueve el brazo derecho (y no las piernas) y la mano muestra lo seleccionado.
[TestSuite]
[RequireGodotRuntime]
public class HeldItemTest
{
	[TestCase]
	public async Task ElGolpeMueveElBrazoDerechoYNoLasPiernas()
	{
		ISceneRunner runner = ISceneRunner.Load("res://Player/player_model.tscn", autoFree: true);
		await runner.SimulateFrames(10, 16);

		var model = (PlayerModel)runner.Scene();
		var skeleton = model.FindChild("Skeleton3D", true, false) as Skeleton3D;
		int arm = skeleton.FindBone("RightUpperArm");
		int leg = skeleton.FindBone("RightUpperLeg");

		Quaternion armBefore = skeleton.GetBonePoseRotation(arm);
		Quaternion legBefore = skeleton.GetBonePoseRotation(leg);

		model.PlaySwing();
		await runner.SimulateFrames(7, 16);

		AssertThat(model.Tree.Get("parameters/Swing/active").AsBool()).IsTrue();
		AssertThat(skeleton.GetBonePoseRotation(arm).AngleTo(armBefore)).IsGreater(0.5f);
		AssertThat(skeleton.GetBonePoseRotation(leg).AngleTo(legBefore)).IsLess(0.05f);
	}

	[TestCase]
	public async Task EnElJugadorCompletoElGolpeTambienMueveElBrazo()
	{
		ISceneRunner runner = ISceneRunner.Load("res://Player/player.tscn", autoFree: true);
		await runner.SimulateFrames(10, 16);

		var player = (Node3D)runner.Scene();
		var model = player.GetNode<PlayerModel>("PlayerModel");
		var skeleton = model.FindChild("Skeleton3D", true, false) as Skeleton3D;
		int arm = skeleton.FindBone("RightUpperArm");
		Quaternion armBefore = skeleton.GetBonePoseRotation(arm);

		player.GetNode<HeldItemComponent>("HeldItemComponent").Swing();
		await runner.SimulateFrames(7, 16);

		AssertThat(skeleton.GetBonePoseRotation(arm).AngleTo(armBefore)).IsGreater(0.5f);
	}

	[TestCase]
	public async Task LaManoMuestraLoQueHayEnLaCasillaSeleccionada()
	{
		var snapshot = new HotbarSnapshot();
		HotbarSnapshot.ResetToNewGame();

		try
		{
			ISceneRunner runner = ISceneRunner.Load("res://Player/player.tscn", autoFree: true);
			await runner.AwaitIdleFrame();

			var player = (Node3D)runner.Scene();
			var held = player.GetNode<HeldItemComponent>("HeldItemComponent");
			Node3D grip = player.GetNode<PlayerModel>("PlayerModel").HandGrip;

			AssertThat(held.Shown).IsNotEqual(HeldModel.None);
			AssertThat(grip.GetChildCount()).IsEqual(1);

			// Casilla vacía: la mano queda vacía (lo viejo se libera al final del frame).
			WorldState.Instance.SelectHotbarSlot(3);
			await runner.SimulateFrames(1);
			AssertThat(held.Shown).IsEqual(HeldModel.None);
			AssertThat(grip.GetChildCount()).IsEqual(0);

			HotbarSnapshot.Hold(ItemCatalog.Food);
			await runner.SimulateFrames(1);
			AssertThat(held.Shown).IsEqual(HeldModel.ItemCube);
			AssertThat(grip.GetChild(0)).IsInstanceOf<MeshInstance3D>();
		}
		finally
		{
			snapshot.Restore();
		}
	}

	[TestCase]
	public async Task LaHerramientaFrenteALaCamaraSoloSeVeEnPrimeraPersona()
	{
		ISceneRunner runner = ISceneRunner.Load("res://Player/player.tscn", autoFree: true);
		await runner.AwaitIdleFrame();

		var player = (Node3D)runner.Scene();
		var rig = player.GetNode<CameraRig>("CameraRig");
		var viewmodel = player.GetNode<Node3D>("CameraRig/Camera3D/ViewmodelSlot");
		bool startedInFirstPerson = rig.IsFirstPerson;

		if (startedInFirstPerson)
		{
			rig.ToggleView();
		}

		await runner.SimulateFrames(2);
		AssertThat(viewmodel.Visible).IsFalse();

		rig.ToggleView();
		await runner.SimulateFrames(2);
		AssertThat(viewmodel.Visible).IsTrue();

		// La vista se recuerda en la sesión: se deja como estaba.
		if (!startedInFirstPerson)
		{
			rig.ToggleView();
		}
	}
}
