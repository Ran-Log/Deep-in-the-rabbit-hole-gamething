using Godot;

/// <summary>
/// Construir (GDD 2.1.8) con lo que hay en la mano (spec 202d): piedra = barricada,
/// carbón = antorcha, trampa = trampa. Un fantasma verde o rojo muestra dónde iría y el
/// clic lo coloca. Dónde se puede y cuánto cuesta lo decide cada IStructurePlacer.
/// </summary>
public partial class BuildComponent : Node3D
{
	// Una construcción: qué ítem en la mano la activa, su costo (texto) y el grupo del nodo que la coloca.
	public readonly struct BuildOption
	{
		public readonly string Name;
		public readonly string ItemId;
		public readonly string CostText;
		public readonly string PlacerGroup;
		public readonly Vector3 GhostSize;

		public BuildOption(string name, string itemId, string costText, string placerGroup, Vector3 ghostSize)
		{
			Name = name;
			ItemId = itemId;
			CostText = costText;
			PlacerGroup = placerGroup;
			GhostSize = ghostSize;
		}
	}

	public static readonly BuildOption[] Options =
	{
		new BuildOption("Barricada", ItemCatalog.IdOf(MineralType.Stone), $"{UpgradeTable.DefenseStoneCost} Piedra · solo en el campamento", CampDefenses.Group, new Vector3(2.02f, 2.02f, 2.02f)),
		new BuildOption("Antorcha", ItemCatalog.IdOf(MineralType.Coal), $"{UpgradeTable.TorchCoalCost} Carbón · en cualquier suelo", TorchPlacer.Group, new Vector3(0.5f, 2.0f, 0.5f)),
		new BuildOption("Trampa de pinchos", ItemCatalog.Trap, "1 trampa (se fabrica en la estación) · suelo del campamento", TrapPlacer.Group, new Vector3(1.8f, 0.4f, 1.8f)),
	};

	// Se activa o se apaga al cambiar lo que hay en la mano.
	[Signal]
	public delegate void BuildModeChangedEventHandler(bool active);

	// index = posición en Options, o -1 si no se construye nada.
	[Signal]
	public delegate void SelectionChangedEventHandler(int index);

	// name = BuildOption.Name ("Barricada", "Antorcha"...).
	[Signal]
	public delegate void StructureBuiltEventHandler(string name);

	[ExportCategory("BuildComponent")]
	[ExportGroup("Referencias")]
	[Export] public Camera3D Camera;
	[Export] public CollisionObject3D ExcludedBody;
	[Export] public MiningComponent Mining;
	// Avisa qué hay en la mano.
	[Export] public HotbarComponent Hotbar;

	[ExportGroup("Construcción")]
	// Metros desde el jugador (CrosshairRay suma la distancia de la cámara).
	[Export] public float Range = 6.0f;

	[ExportGroup("Visual")]
	[Export] public Color ValidColor = new Color(0.3f, 1.0f, 0.4f, 0.35f);
	[Export] public Color InvalidColor = new Color(1.0f, 0.3f, 0.3f, 0.35f);

	private int selected = -1;
	private MeshInstance3D ghost;
	private BoxMesh ghostMesh;
	private StandardMaterial3D ghostMaterial;

	public bool IsActive => selected >= 0;

	public int Selected => selected;

	public override void _Ready()
	{
		CreateGhost();

		if (Hotbar != null)
		{
			Hotbar.SelectionChanged += OnHandChanged;
			OnHandChanged(Hotbar.ItemInHand);
		}
	}

	public override void _ExitTree()
	{
		if (Hotbar != null)
		{
			Hotbar.SelectionChanged -= OnHandChanged;
		}
	}

	public override void _PhysicsProcess(double delta)
	{
		if (!IsActive)
		{
			return;
		}

		IStructurePlacer placer = GetTree().GetFirstNodeInGroup(Options[selected].PlacerGroup) as IStructurePlacer;

		if (placer == null || !FindTarget(out Vector3I cell, out bool onTop))
		{
			ghost.Visible = false;
			return;
		}

		bool valid = placer.CanPlace(cell, onTop, out _);

		// Apoyado en el fondo de la celda (la trampa es baja; la barricada la llena entera).
		float cellSize = BlockGrid.Instance.CellSize;
		float lift = (cellSize - Options[selected].GhostSize.Y) * 0.5f;
		ghost.GlobalPosition = BlockGrid.Instance.GridToWorld(cell) - new Vector3(0.0f, lift, 0.0f);
		ghost.Visible = true;
		ghostMaterial.AlbedoColor = valid ? ValidColor : InvalidColor;

		if (UiState.PlayerHasControl && Input.IsActionJustPressed("mine") && placer.TryPlace(cell, onTop))
		{
			EmitSignal(SignalName.StructureBuilt, Options[selected].Name);
		}
	}

	/// <summary>Qué construcción activa <paramref name="itemId"/>, o -1 si con eso no se construye.</summary>
	public static int OptionIndexFor(string itemId)
	{
		return System.Array.FindIndex(Options, option => option.ItemId == itemId);
	}

	// Público para los tests (también lo llama la señal de la hotbar). "" o null = mano vacía.
	public void OnHandChanged(string itemId)
	{
		int next = OptionIndexFor(itemId);

		if (next == selected)
		{
			return;
		}

		bool wasActive = IsActive;
		selected = next;
		ghost.Visible = false;

		if (IsActive)
		{
			ghostMesh.Size = Options[selected].GhostSize;
		}

		// Con un material en la mano el clic construye: no debe además golpear el bloque.
		if (Mining != null)
		{
			Mining.Enabled = !IsActive;
		}

		if (wasActive != IsActive)
		{
			EmitSignal(SignalName.BuildModeChanged, IsActive);
		}

		EmitSignal(SignalName.SelectionChanged, selected);
	}

	// La celda vacía pegada a la cara apuntada. onTop = se apuntó a la cara de
	// arriba de algo, que es donde puede ir una antorcha.
	private bool FindTarget(out Vector3I cell, out bool onTop)
	{
		cell = default;
		onTop = false;

		BlockGrid grid = BlockGrid.Instance;

		if (grid == null || !CrosshairRay.Cast(Camera, Range, 1, ExcludedBody, out CrosshairRay.Hit hit))
		{
			return false;
		}

		cell = grid.WorldToGrid(hit.Position + hit.Normal * grid.CellSize * 0.5f);
		onTop = hit.Normal.Y > 0.7f;
		return true;
	}

	private void CreateGhost()
	{
		ghostMaterial = new StandardMaterial3D
		{
			AlbedoColor = ValidColor,
			Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
			ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
		};

		ghostMesh = new BoxMesh { Size = Options[0].GhostSize };

		ghost = new MeshInstance3D
		{
			Mesh = ghostMesh,
			MaterialOverride = ghostMaterial,
			TopLevel = true,
			Visible = false,
			CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
		};

		AddChild(ghost);
	}
}
