using Godot;

/// <summary>
/// Mochila (GDD 2.1.3), con Tab: muestra el equipo y los ítems, permite usar la comida o soltar
/// ítems, y arma la hotbar: con el mouse sobre una fila, un número del 1 al 6 la pone en esa
/// casilla (spec 202b). Mientras está abierta el jugador no se mueve (el GDD quiere ese riesgo).
/// Las filas se arman por código, así un ítem nuevo aparece sin tocar la escena.
/// </summary>
public partial class InventoryScreen : CanvasLayer
{
	// Cada fila guarda su ítem acá, para saber cuál está bajo el mouse.
	private const string ItemMeta = "item_id";

	// Se soltó 1 de un ítem (lo escucha el audio).
	[Signal]
	public delegate void ItemDroppedEventHandler(string itemId);

	[ExportCategory("InventoryScreen")]
	[ExportGroup("Referencias")]
	// Para el botón "Usar" de la comida.
	[Export] public EatComponent Eat;

	[ExportGroup("Nodos de UI")]
	[Export] public Control Panel;
	[Export] public VBoxContainer EntriesContainer;
	[Export] public Label CapacityLabel;

	[ExportGroup("Colores")]
	[Export] public Color SectionColor = new Color(1.0f, 0.82f, 0.35f);
	[Export] public Color SlotTagColor = new Color(1.0f, 0.82f, 0.35f);

	private bool open;

	public bool IsOpen => open;

	public override void _Ready()
	{
		if (WorldState.Instance != null)
		{
			WorldState.Instance.InventoryChanged += RefreshIfOpen;
			WorldState.Instance.HotbarChanged += RefreshIfOpen;
			WorldState.Instance.ToolChanged += OnEquipmentChanged;
			WorldState.Instance.WeaponChanged += OnEquipmentChanged;
		}

		SetOpen(false);
	}

	public override void _ExitTree()
	{
		if (WorldState.Instance != null)
		{
			WorldState.Instance.InventoryChanged -= RefreshIfOpen;
			WorldState.Instance.HotbarChanged -= RefreshIfOpen;
			WorldState.Instance.ToolChanged -= OnEquipmentChanged;
			WorldState.Instance.WeaponChanged -= OnEquipmentChanged;
		}
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event.IsActionPressed("toggle_inventory"))
		{
			SetOpen(!open);
			return;
		}

		if (!open)
		{
			return;
		}

		// Esc cierra la mochila antes que el juego (GameFlow solo recibe el Esc que nadie usó).
		if (@event.IsActionPressed("ui_cancel"))
		{
			SetOpen(false);
			GetViewport().SetInputAsHandled();
			return;
		}

		int slot = HotbarComponent.SlotPressed(@event);

		if (slot >= 0)
		{
			AssignToHotbar(HoveredItemId(), slot);
			GetViewport().SetInputAsHandled();
		}
	}

	public void SetOpen(bool value)
	{
		open = value;

		if (Panel != null)
		{
			Panel.Visible = open;
		}

		if (open)
		{
			UiState.Open(this);
			RefreshEntries();
		}
		else
		{
			UiState.Close(this);
		}
	}

	/// <summary>Pone el ítem en la casilla de la hotbar. Público para los tests (el mouse no existe en headless).</summary>
	public void AssignToHotbar(string itemId, int slot)
	{
		if (itemId != null)
		{
			WorldState.Instance?.AssignHotbarSlot(slot, itemId);
		}
	}

	/// <summary>Suelta 1 del ítem (el botón "Soltar 1"). Público para los tests.</summary>
	public void DropOne(string itemId)
	{
		if (WorldState.Instance?.RemoveItem(itemId) == true)
		{
			EmitSignal(SignalName.ItemDropped, itemId);
		}
	}

	private void RefreshIfOpen()
	{
		if (open)
		{
			RefreshEntries();
		}
	}

	private void OnEquipmentChanged(int tier)
	{
		RefreshIfOpen();
	}

	private void RefreshEntries()
	{
		if (EntriesContainer == null || WorldState.Instance == null)
		{
			return;
		}

		WorldState world = WorldState.Instance;

		if (CapacityLabel != null)
		{
			CapacityLabel.Text = $"Espacio: {world.TotalItems}/{world.Capacity}";
		}

		foreach (Node child in EntriesContainer.GetChildren())
		{
			child.QueueFree();
		}

		EntriesContainer.AddChild(SectionTitle("Equipo"));
		EntriesContainer.AddChild(BuildRow(world, ItemCatalog.Pickaxe, null));

		if (world.Weapon != WeaponTier.None)
		{
			EntriesContainer.AddChild(BuildRow(world, ItemCatalog.Sword, null));
		}

		EntriesContainer.AddChild(SectionTitle("Mochila"));
		bool any = false;

		foreach (var (itemId, count) in world.GetItems())
		{
			any = true;
			EntriesContainer.AddChild(BuildRow(world, itemId, count));
		}

		if (!any)
		{
			EntriesContainer.AddChild(new Label { Text = "(vacía — todavía no recogiste nada)" });
		}
	}

	/// <summary>Ícono, nombre, cantidad, casilla de la hotbar y botones. <paramref name="count"/> es null para el equipo.</summary>
	private Control BuildRow(WorldState world, string itemId, int? count)
	{
		var row = new HBoxContainer
		{
			// Pass: la fila detecta el mouse, pero sus botones siguen recibiendo el clic.
			MouseFilter = Control.MouseFilterEnum.Pass,
		};
		row.SetMeta(ItemMeta, itemId);
		row.AddThemeConstantOverride("separation", 12);

		row.AddChild(new TextureRect
		{
			Texture = ItemDisplay.Icon(itemId, world.Tool, world.Weapon),
			CustomMinimumSize = new Vector2(32, 32),
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.Scale,
			TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
		});

		string name = ItemDisplay.Name(itemId, world.Tool, world.Weapon);
		row.AddChild(new Label
		{
			Text = count.HasValue ? $"{name}   x{count}" : name,
			CustomMinimumSize = new Vector2(220, 0),
		});

		row.AddChild(SlotTag(world.HotbarSlotOf(itemId)));

		if (ItemCatalog.IsConsumable(itemId))
		{
			var useButton = new Button { Text = "Usar" };
			useButton.Pressed += () => Eat?.Use(itemId);
			row.AddChild(useButton);
		}

		if (count.HasValue)
		{
			var dropButton = new Button { Text = "Soltar 1" };
			dropButton.Pressed += () => DropOne(itemId);
			row.AddChild(dropButton);
		}

		return row;
	}

	// "[3]" si el ítem está en la casilla 3 de la hotbar; vacío si no está.
	private Label SlotTag(int slot)
	{
		var tag = new Label
		{
			Text = slot >= 0 ? $"[{slot + 1}]" : "",
			CustomMinimumSize = new Vector2(32, 0),
		};
		tag.AddThemeColorOverride("font_color", SlotTagColor);
		return tag;
	}

	private Label SectionTitle(string text)
	{
		var title = new Label { Text = text };
		title.AddThemeColorOverride("font_color", SectionColor);
		return title;
	}

	// La fila bajo el mouse (o la fila del botón bajo el mouse), o null.
	private string HoveredItemId()
	{
		Control hovered = GetViewport().GuiGetHoveredControl();

		for (Node node = hovered; node != null && node != EntriesContainer; node = node.GetParent())
		{
			if (node.HasMeta(ItemMeta))
			{
				return node.GetMeta(ItemMeta).AsString();
			}
		}

		return null;
	}
}
