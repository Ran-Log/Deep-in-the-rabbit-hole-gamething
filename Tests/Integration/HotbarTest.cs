namespace Tests.Integration;

using System.Threading.Tasks;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

// Spec 202b. Cada test deja la hotbar de WorldState como la encontró (es la partida real).
[TestSuite]
[RequireGodotRuntime]
public class HotbarTest
{
	private string[] savedSlots;
	private int savedSelected;

	[BeforeTest]
	public void SaveHotbar()
	{
		WorldState world = WorldState.Instance;
		savedSlots = new string[Hotbar.Size];

		for (int i = 0; i < Hotbar.Size; i++)
		{
			savedSlots[i] = world.GetHotbarItem(i);
		}

		savedSelected = world.HotbarSelected;

		// Punto de partida conocido: el pico en la 1, seleccionada, y el resto vacías.
		for (int i = 0; i < Hotbar.Size; i++)
		{
			world.AssignHotbarSlot(i, i == 0 ? ItemCatalog.Pickaxe : null);
		}

		world.SelectHotbarSlot(0);
	}

	[AfterTest]
	public void RestoreHotbar()
	{
		WorldState world = WorldState.Instance;

		for (int i = 0; i < Hotbar.Size; i++)
		{
			world.AssignHotbarSlot(i, savedSlots[i]);
		}

		world.SelectHotbarSlot(savedSelected);
	}

	[TestCase]
	public async Task LaBarraMuestraLasSeisCasillasYResaltaLaSeleccionada()
	{
		HotbarBar bar = await Load<HotbarBar>("res://UI/HotbarBar.tscn");

		AssertThat(bar.Slots.Count).IsEqual(Hotbar.Size);
		AssertThat(bar.Slots[0].IsSelected).IsTrue();
		AssertThat(bar.Slots[0].Icon.Texture).IsNotNull();
		AssertThat(bar.Slots[1].Icon.Texture).IsNull();

		WorldState.Instance.SelectHotbarSlot(3);

		AssertThat(bar.Slots[3].IsSelected).IsTrue();
		AssertThat(bar.Slots[0].IsSelected).IsFalse();
	}

	[TestCase]
	public async Task AsignarDesdeLaMochilaActualizaLaBarra()
	{
		var root = new Node();
		var inventory = GD.Load<PackedScene>("res://UI/InventoryScreen.tscn").Instantiate<InventoryScreen>();
		var bar = GD.Load<PackedScene>("res://UI/HotbarBar.tscn").Instantiate<HotbarBar>();
		root.AddChild(inventory);
		root.AddChild(bar);
		await Load<Node>(root);

		inventory.SetOpen(true);
		inventory.AssignToHotbar(ItemCatalog.Food, 2);

		WorldState world = WorldState.Instance;
		AssertThat(world.GetHotbarItem(2)).IsEqual(ItemCatalog.Food);
		AssertThat(bar.Slots[2].CountLabel.Text).IsEqual(world.GetItemCount(ItemCatalog.Food).ToString());

		inventory.AssignToHotbar(ItemCatalog.Food, 4);
		AssertThat(world.GetHotbarItem(4)).IsEqual(ItemCatalog.Food);
		AssertThat(world.GetHotbarItem(2)).IsNull();

		inventory.SetOpen(false);
	}

	[TestCase]
	public async Task ElComponenteAvisaQueCambioLoQueHayEnLaMano()
	{
		HotbarComponent hotbar = await Load(new HotbarComponent());
		WorldState.Instance.AssignHotbarSlot(4, ItemCatalog.Water);

		string inHand = null;
		int selectedSlot = -1;
		hotbar.SelectionChanged += itemId => inHand = itemId;
		hotbar.SlotSelected += slot => selectedSlot = slot;

		hotbar.Select(4);

		AssertThat(selectedSlot).IsEqual(4);
		AssertThat(inHand).IsEqual(ItemCatalog.Water);
		AssertThat(hotbar.ItemInHand).IsEqual(ItemCatalog.Water);

		hotbar.Select(5);
		AssertThat(inHand).IsEqual("");
	}

	private static async Task<T> Load<T>(string path) where T : Node
	{
		return await Load(GD.Load<PackedScene>(path).Instantiate<T>());
	}

	private static async Task<T> Load<T>(T node) where T : Node
	{
		ISceneRunner runner = ISceneRunner.Load(node, autoFree: true);
		await runner.AwaitIdleFrame();
		return node;
	}
}
