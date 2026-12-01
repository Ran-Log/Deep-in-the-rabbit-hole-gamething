namespace Tests.Integration;

using System.Threading.Tasks;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

// Spec 204b: los props usan los modelos de Assets/Models/Props sin perder lo que el código usa.
[TestSuite]
[RequireGodotRuntime]
public class PropsTest
{
	[TestCase]
	public void CadaPropTieneSuModeloConMallas()
	{
		string[] scenes =
		{
			"res://World/Props/Torch.tscn", "res://World/Props/Chest.tscn", "res://Enemies/AntNest.tscn",
			"res://Camp/Bed.tscn", "res://Camp/UpgradeStation.tscn", "res://Camp/WaterBarrel.tscn",
		};

		foreach (string path in scenes)
		{
			Node prop = GD.Load<PackedScene>(path).Instantiate();
			Node model = prop.GetNodeOrNull("Model");

			AssertThat(model).OverrideFailureMessage($"{path} no tiene el nodo Model").IsNotNull();
			AssertThat(model.FindChildren("*", "MeshInstance3D", true, false).Count).IsGreater(0);
			prop.Free();
		}
	}

	[TestCase]
	public async Task LaLlamaDeLaAntorchaSePrendeYApaga()
	{
		var torch = GD.Load<PackedScene>("res://World/Props/Torch.tscn").Instantiate<Torch>();
		ISceneRunner runner = ISceneRunner.Load(torch, autoFree: true);
		await runner.AwaitIdleFrame();

		bool before = torch.Flame.Visible;
		torch.Interact(null);

		AssertThat(torch.Flame.Visible).IsEqual(!before);
		AssertThat(torch.Light.Visible).IsEqual(!before);
	}

	[TestCase]
	public void LaTapaDelCofreGiraDesdeLaBisagra()
	{
		var chest = GD.Load<PackedScene>("res://World/Props/Chest.tscn").Instantiate<Chest>();

		AssertThat(chest.LidPivot).IsNotNull();
		AssertThat(chest.LidPivot.GetNodeOrNull("Lid")).IsNotNull();
		chest.Free();
	}
}
