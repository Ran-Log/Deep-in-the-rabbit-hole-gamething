using Godot;

/// <summary>
/// Hotbar del jugador (spec 202b): las teclas 1 a 6 eligen qué tiene en la mano. Las casillas
/// viven en WorldState (se guardan con la partida); este nodo lee el input y avisa a los demás
/// componentes qué quedó en la mano.
/// </summary>
public partial class HotbarComponent : Node
{
	// Se apretó un número (aunque la casilla no cambie de ítem). Para el sonido.
	[Signal]
	public delegate void SlotSelectedEventHandler(int slot);

	// Cambió lo que hay en la mano ("" = mano vacía): por elegir otra casilla o por reasignarla.
	[Signal]
	public delegate void SelectionChangedEventHandler(string itemId);

	[ExportCategory("HotbarComponent")]
	[ExportGroup("Referencias")]
	// Mientras el modo construcción esté abierto, los números eligen la estructura (hasta la 202d).
	[Export] public BuildComponent Build;

	private string itemInHand;

	// null = mano vacía.
	public string ItemInHand => WorldState.Instance?.SelectedHotbarItem;

	public override void _Ready()
	{
		itemInHand = ItemInHand;

		if (WorldState.Instance != null)
		{
			WorldState.Instance.HotbarChanged += OnHotbarChanged;
		}
	}

	public override void _ExitTree()
	{
		if (WorldState.Instance != null)
		{
			WorldState.Instance.HotbarChanged -= OnHotbarChanged;
		}
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (!UiState.PlayerHasControl || Build?.IsActive == true)
		{
			return;
		}

		int slot = SlotPressed(@event);

		if (slot >= 0)
		{
			Select(slot);
			GetViewport().SetInputAsHandled();
		}
	}

	// Público para los tests (el input simulado no llega en modo headless).
	public void Select(int slot)
	{
		WorldState.Instance?.SelectHotbarSlot(slot);
		EmitSignal(SignalName.SlotSelected, slot);
	}

	/// <summary>Qué casilla eligió el evento (hotbar_1 → 0), o -1 si no es un número de la hotbar.</summary>
	public static int SlotPressed(InputEvent @event)
	{
		for (int slot = 0; slot < Hotbar.Size; slot++)
		{
			if (@event.IsActionPressed($"hotbar_{slot + 1}"))
			{
				return slot;
			}
		}

		return -1;
	}

	private void OnHotbarChanged()
	{
		string current = ItemInHand;

		if (current == itemInHand)
		{
			return;
		}

		itemInHand = current;
		EmitSignal(SignalName.SelectionChanged, current ?? "");
	}
}
