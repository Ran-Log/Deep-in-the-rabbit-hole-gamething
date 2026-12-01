namespace Tests.Integration;

using System.Threading.Tasks;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

// Spec 202d: se construye con lo que hay en la mano; la trampa se fabrica en la estación.
[TestSuite]
[RequireGodotRuntime]
public class BuildTest
{
	private static readonly string StoneId = ItemCatalog.IdOf(MineralType.Stone);
	private static readonly string CoalId = ItemCatalog.IdOf(MineralType.Coal);
	private static readonly string IronId = ItemCatalog.IdOf(MineralType.Iron);

	[TestCase]
	public void CadaMaterialLlevaASuConstruccion()
	{
		AssertThat(NameFor(StoneId)).IsEqual("Barricada");
		AssertThat(NameFor(CoalId)).IsEqual("Antorcha");
		AssertThat(NameFor(ItemCatalog.Trap)).IsEqual("Trampa de pinchos");

		AssertThat(BuildComponent.OptionIndexFor(IronId)).IsEqual(-1);
		AssertThat(BuildComponent.OptionIndexFor(ItemCatalog.Pickaxe)).IsEqual(-1);
		AssertThat(BuildComponent.OptionIndexFor(null)).IsEqual(-1);
	}

	[TestCase]
	public async Task ConPiedraEnLaManoSeConstruyeYNoSeMina()
	{
		var root = new Node3D();
		var mining = new MiningComponent();
		var build = new BuildComponent { Mining = mining };
		root.AddChild(mining);
		root.AddChild(build);

		ISceneRunner runner = ISceneRunner.Load(root, autoFree: true);
		await runner.AwaitIdleFrame();

		bool? modeEvent = null;
		build.BuildModeChanged += active => modeEvent = active;

		build.OnHandChanged(StoneId);
		AssertThat(build.IsActive).IsTrue();
		AssertThat(mining.Enabled).IsFalse();
		AssertThat(modeEvent).IsEqual(true);

		build.OnHandChanged(ItemCatalog.Pickaxe);
		AssertThat(build.IsActive).IsFalse();
		AssertThat(mining.Enabled).IsTrue();
		AssertThat(modeEvent).IsEqual(false);
	}

	[TestCase]
	public void FabricarLaTrampaGastaLosMaterialesYDaUna()
	{
		WorldState world = WorldState.Instance;
		EnsureAtLeast(IronId, UpgradeTable.TrapCost[IronId]);
		EnsureAtLeast(StoneId, UpgradeTable.TrapCost[StoneId]);

		int trapsBefore = world.GetItemCount(ItemCatalog.Trap);
		int ironBefore = world.GetItemCount(IronId);
		UpgradeOption trapRow = UpgradeTable.Options(new PlayerEquipment())[4];

		AssertThat(UpgradeTable.TryBuy(trapRow, null, out string message)).IsTrue();
		AssertThat(world.GetItemCount(ItemCatalog.Trap)).IsEqual(trapsBefore + 1);
		AssertThat(world.GetItemCount(IronId)).IsEqual(ironBefore - UpgradeTable.TrapCost[IronId]);
		AssertThat(message).Contains("Fabricaste");

		// La trampa fabricada no queda en la partida.
		world.RemoveItem(ItemCatalog.Trap);
	}

	private static string NameFor(string itemId)
	{
		return BuildComponent.Options[BuildComponent.OptionIndexFor(itemId)].Name;
	}

	// Solo agrega lo que falta, para no llenar la mochila de la partida real.
	private static void EnsureAtLeast(string itemId, int amount)
	{
		int missing = amount - WorldState.Instance.GetItemCount(itemId);

		if (missing > 0)
		{
			AssertThat(WorldState.Instance.TryAddItem(itemId, missing)).IsTrue();
		}
	}
}
