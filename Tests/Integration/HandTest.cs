namespace Tests.Integration;

using System.Threading.Tasks;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

// Spec 202c: el clic hace lo que corresponde a lo que hay en la mano.
[TestSuite]
[RequireGodotRuntime]
public class HandTest
{
	private HotbarSnapshot snapshot;

	[BeforeTest]
	public void SaveHotbar()
	{
		snapshot = new HotbarSnapshot();
		HotbarSnapshot.ResetToNewGame();
	}

	[AfterTest]
	public void RestoreHotbar()
	{
		snapshot.Restore();
	}

	[TestCase]
	public async Task ConLaEspadaEnLaManoElBloqueNoRecibeDanoYDestella()
	{
		var (mining, block) = await LoadMiningWithBlock(new Vector3(40.0f, 0.0f, 40.0f));
		HotbarSnapshot.Hold(ItemCatalog.Sword);

		bool rejected = false;
		mining.HitRejected += _ => rejected = true;
		int healthBefore = block.Health;

		mining.StrikeBlock(block);

		AssertThat(block.Health).IsEqual(healthBefore);
		AssertThat(block.IsFlashing).IsTrue();
		AssertThat(rejected).IsTrue();
	}

	[TestCase]
	public async Task ConElPicoEnLaManoSeMina()
	{
		var (mining, block) = await LoadMiningWithBlock(new Vector3(44.0f, 0.0f, 40.0f));
		HotbarSnapshot.Hold(ItemCatalog.Pickaxe);
		int healthBefore = block.Health;

		mining.StrikeBlock(block);

		AssertThat(block.Health).IsLess(healthBefore);
		AssertThat(block.IsFlashing).IsFalse();
	}

	[TestCase]
	public async Task ElDanoAUnEnemigoDependeDeLoQueHayEnLaMano()
	{
		var equipment = await Load(new PlayerEquipment());

		HotbarSnapshot.Hold("Stone");
		AssertThat(equipment.CombatDamage).IsEqual(equipment.FistDamage);

		HotbarSnapshot.Hold(ItemCatalog.Pickaxe);
		AssertThat(equipment.CombatDamage).IsEqual(equipment.PickaxeCombatDamage);
	}

	[TestCase]
	public async Task ConComidaEnLaManoElClicCome()
	{
		var root = new Node();
		var health = new HealthComponent();
		var hunger = new NeedComponent { Health = health, DrainPerMinute = 10.0f };
		var equipment = new PlayerEquipment();
		var eat = new EatComponent { Health = health, Hunger = hunger, Equipment = equipment };
		root.AddChild(health);
		root.AddChild(hunger);
		root.AddChild(equipment);
		root.AddChild(eat);
		await Load(root);

		hunger.SetProcess(false);
		hunger.Tick(300.0);

		WorldState world = WorldState.Instance;

		if (world.GetItemCount(ItemCatalog.Food) == 0)
		{
			AssertThat(world.TryAddItem(ItemCatalog.Food)).IsTrue();
		}

		int foodBefore = world.GetItemCount(ItemCatalog.Food);
		int hungerBefore = hunger.Current;

		HotbarSnapshot.Hold("Stone");
		AssertThat(eat.UseItemInHand()).IsFalse();

		HotbarSnapshot.Hold(ItemCatalog.Food);
		AssertThat(eat.UseItemInHand()).IsTrue();
		AssertThat(world.GetItemCount(ItemCatalog.Food)).IsEqual(foodBefore - 1);
		AssertThat(hunger.Current).IsGreater(hungerBefore);
	}

	// Un bloque de piedra y un MiningComponent con su equipo (sin cámara: el golpe se da a mano).
	private static async Task<(MiningComponent, DestructibleBlock)> LoadMiningWithBlock(Vector3 position)
	{
		var root = new Node3D();
		var block = GD.Load<PackedScene>("res://World/Blocks/DestructibleBlock.tscn").Instantiate<DestructibleBlock>();
		block.Mineral = MineralType.Stone;
		block.RequiredTool = MineralRules.RequiredTool(MineralType.Stone);
		block.Position = position;

		var equipment = new PlayerEquipment();
		var mining = new MiningComponent { Equipment = equipment };
		root.AddChild(block);
		root.AddChild(equipment);
		root.AddChild(mining);
		await Load(root);

		return (mining, block);
	}

	private static async Task<T> Load<T>(T node) where T : Node
	{
		ISceneRunner runner = ISceneRunner.Load(node, autoFree: true);
		await runner.AwaitIdleFrame();
		return node;
	}
}
