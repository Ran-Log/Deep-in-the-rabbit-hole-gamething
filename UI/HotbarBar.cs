using System.Collections.Generic;
using Godot;

/// <summary>
/// La hotbar en el HUD (spec 202b): las 6 casillas abajo al centro y, al cambiar de casilla,
/// el nombre de lo que quedó en la mano por un momento. Solo dibuja: escucha a WorldState
/// (Observer) y no sabe del input.
/// </summary>
public partial class HotbarBar : CanvasLayer
{
	[ExportCategory("HotbarBar")]
	[ExportGroup("Nodos de UI")]
	[Export] public HBoxContainer SlotsContainer;
	[Export] public Label SelectedNameLabel;

	[ExportGroup("Escenas")]
	// Se instancia una por casilla (Hotbar.Size).
	[Export] public PackedScene SlotScene;

	[ExportGroup("Tiempos")]
	// Cuánto se ve el nombre de lo que quedó en la mano antes de desvanecerse.
	[Export] public float NameVisibleSeconds = 1.2f;
	[Export] public float NameFadeSeconds = 0.4f;

	private readonly List<HotbarSlot> slots = new();
	private int shownSelection = -1;
	private Tween nameTween;

	public IReadOnlyList<HotbarSlot> Slots => slots;

	public override void _Ready()
	{
		if (SlotsContainer == null || SelectedNameLabel == null || SlotScene == null)
		{
			GD.PushError($"{Name}: faltan nodos o la escena de la casilla.");
			return;
		}

		CreateSlots();
		SelectedNameLabel.Modulate = Colors.Transparent;

		if (WorldState.Instance != null)
		{
			WorldState.Instance.HotbarChanged += Refresh;
			WorldState.Instance.InventoryChanged += Refresh;
			WorldState.Instance.ToolChanged += OnEquipmentChanged;
			WorldState.Instance.WeaponChanged += OnEquipmentChanged;
		}

		Refresh();
	}

	public override void _ExitTree()
	{
		if (WorldState.Instance != null)
		{
			WorldState.Instance.HotbarChanged -= Refresh;
			WorldState.Instance.InventoryChanged -= Refresh;
			WorldState.Instance.ToolChanged -= OnEquipmentChanged;
			WorldState.Instance.WeaponChanged -= OnEquipmentChanged;
		}
	}

	public void Refresh()
	{
		WorldState world = WorldState.Instance;

		if (world == null || slots.Count == 0)
		{
			return;
		}

		for (int i = 0; i < slots.Count; i++)
		{
			string itemId = world.GetHotbarItem(i);

			slots[i].Display(
				i + 1,
				ItemDisplay.Icon(itemId, world.Tool, world.Weapon),
				CountText(world, itemId),
				world.IsHotbarItemUsable(itemId),
				i == world.HotbarSelected
			);
		}

		// La primera vez (al cargar) no se anuncia: solo al cambiar de casilla.
		if (shownSelection >= 0 && shownSelection != world.HotbarSelected)
		{
			ShowSelectedName(world);
		}

		shownSelection = world.HotbarSelected;
	}

	private void CreateSlots()
	{
		for (int i = 0; i < Hotbar.Size; i++)
		{
			var slot = SlotScene.Instantiate<HotbarSlot>();
			SlotsContainer.AddChild(slot);
			slots.Add(slot);
		}
	}

	// El equipo no tiene cantidad; lo demás muestra cuántos quedan en la mochila.
	private static string CountText(WorldState world, string itemId)
	{
		if (itemId == null || ItemCatalog.IsEquipment(itemId))
		{
			return "";
		}

		return world.GetItemCount(itemId).ToString();
	}

	private void ShowSelectedName(WorldState world)
	{
		SelectedNameLabel.Text = ItemDisplay.Name(world.SelectedHotbarItem, world.Tool, world.Weapon);

		nameTween?.Kill();
		SelectedNameLabel.Modulate = Colors.White;
		nameTween = CreateTween();
		nameTween.TweenInterval(NameVisibleSeconds);
		nameTween.TweenProperty(SelectedNameLabel, "modulate:a", 0.0f, NameFadeSeconds);
	}

	private void OnEquipmentChanged(int tier)
	{
		Refresh();
	}
}
