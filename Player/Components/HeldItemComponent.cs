using Godot;

/// <summary>
/// Lo que el jugador tiene en la mano (spec 202e): pone el modelo de la casilla seleccionada en la
/// mano del personaje y, en primera persona, frente a la cámara. Hace el golpe ("Swing") cada vez
/// que se mina, se ataca, se come o se construye. Solo escucha señales de los otros componentes
/// (Observer); la elección del modelo es de HeldItemRules.
/// </summary>
public partial class HeldItemComponent : Node
{
	[ExportCategory("HeldItemComponent")]
	[ExportGroup("Referencias")]
	[Export] public HotbarComponent Hotbar;
	[Export] public PlayerEquipment Equipment;
	[Export] public PlayerModel Model;
	[Export] public CameraRig CameraRig;
	// Hijo de la cámara: lo que se ve en primera persona.
	[Export] public Node3D ViewmodelSlot;

	[ExportGroup("Cuándo golpea")]
	[Export] public MiningComponent Mining;
	[Export] public CombatComponent Combat;
	[Export] public EatComponent Eat;
	[Export] public BuildComponent Build;

	[ExportGroup("Modelos")]
	[Export] public PackedScene PickaxeBasic;
	[Export] public PackedScene PickaxeReinforced;
	[Export] public PackedScene PickaxeAdvanced;
	[Export] public PackedScene SwordIron;
	[Export] public PackedScene SwordGold;
	// Lado del cubito que representa comida, agua o un material.
	[Export] public float ItemCubeSize = 0.3f;

	[ExportGroup("Primera persona")]
	// Cuánto gira la herramienta hacia abajo en el golpe y cuánto dura (igual que el cooldown de minar).
	[Export] public Vector3 SwingRotationDegrees = new Vector3(-75.0f, 0.0f, 15.0f);
	[Export] public float SwingSeconds = 0.3f;

	private HeldModel shown = HeldModel.None;
	private string shownCubeItem;
	private Vector3 viewmodelRestRotation;
	private Tween viewmodelTween;

	public HeldModel Shown => shown;

	public override void _Ready()
	{
		if (Model == null || Model.HandGrip == null || Equipment == null)
		{
			GD.PushError($"{Name}: faltan Model (con HandGrip) o Equipment.");
			return;
		}

		if (ViewmodelSlot != null)
		{
			viewmodelRestRotation = ViewmodelSlot.RotationDegrees;
		}

		Subscribe();
		Refresh();
	}

	public override void _ExitTree()
	{
		Unsubscribe();
	}

	public override void _Process(double delta)
	{
		if (ViewmodelSlot != null && CameraRig != null)
		{
			ViewmodelSlot.Visible = CameraRig.IsFirstPerson;
		}
	}

	/// <summary>Pone en la mano lo que corresponde a la casilla seleccionada. Público para los tests.</summary>
	public void Refresh()
	{
		string itemInHand = Equipment.ItemInHand;
		HeldModel next = HeldItemRules.ModelFor(itemInHand, Equipment.Tool, Equipment.Weapon);

		// El cubito cambia de ícono aunque siga siendo "un cubito".
		if (next == shown && (next != HeldModel.ItemCube || itemInHand == shownCubeItem))
		{
			return;
		}

		shown = next;
		shownCubeItem = next == HeldModel.ItemCube ? itemInHand : null;

		Replace(Model.HandGrip, BuildModel(next, itemInHand), Model.RenderLayer);

		if (ViewmodelSlot != null)
		{
			// En primera persona la cámara no dibuja el cuerpo (capa del modelo); esta copia va en la capa 1.
			Replace(ViewmodelSlot, BuildModel(next, itemInHand), 1);
		}
	}

	/// <summary>El golpe: el brazo del modelo y, en primera persona, la herramienta frente a la cámara.</summary>
	public void Swing()
	{
		Model?.PlaySwing();

		if (ViewmodelSlot == null)
		{
			return;
		}

		viewmodelTween?.Kill();
		ViewmodelSlot.RotationDegrees = viewmodelRestRotation;

		viewmodelTween = CreateTween();
		viewmodelTween.TweenProperty(ViewmodelSlot, "rotation_degrees", viewmodelRestRotation + SwingRotationDegrees, SwingSeconds * 0.4f)
			.SetEase(Tween.EaseType.Out);
		viewmodelTween.TweenProperty(ViewmodelSlot, "rotation_degrees", viewmodelRestRotation, SwingSeconds * 0.6f)
			.SetEase(Tween.EaseType.InOut);
	}

	private Node3D BuildModel(HeldModel model, string itemInHand)
	{
		PackedScene scene = model switch
		{
			HeldModel.PickaxeBasic => PickaxeBasic,
			HeldModel.PickaxeReinforced => PickaxeReinforced,
			HeldModel.PickaxeAdvanced => PickaxeAdvanced,
			HeldModel.SwordIron => SwordIron,
			HeldModel.SwordGold => SwordGold,
			_ => null,
		};

		if (scene != null)
		{
			return scene.Instantiate<Node3D>();
		}

		return model == HeldModel.ItemCube ? ItemCube(itemInHand) : null;
	}

	// Un cubito con el ícono del ítem en sus caras (el mismo de la hotbar), en pixel art.
	private Node3D ItemCube(string itemId)
	{
		var material = new StandardMaterial3D
		{
			AlbedoTexture = ItemDisplay.Icon(itemId, Equipment.Tool, Equipment.Weapon),
			TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest,
			Roughness = 0.9f,
		};

		return new MeshInstance3D
		{
			Mesh = new BoxMesh { Size = Vector3.One * ItemCubeSize, Material = material },
			// Un poco hacia los dedos, para que no quede dentro de la mano.
			Position = new Vector3(0.0f, ItemCubeSize * 0.5f, 0.0f),
		};
	}

	private static void Replace(Node3D slot, Node3D model, int renderLayer)
	{
		foreach (Node child in slot.GetChildren())
		{
			slot.RemoveChild(child);
			child.QueueFree();
		}

		if (model == null)
		{
			return;
		}

		SetLayer(model, renderLayer);
		slot.AddChild(model);
	}

	private static void SetLayer(Node node, int renderLayer)
	{
		if (node is VisualInstance3D visual)
		{
			visual.Layers = 1u << (renderLayer - 1);
		}

		foreach (Node child in node.GetChildren())
		{
			SetLayer(child, renderLayer);
		}
	}

	private void Subscribe()
	{
		if (Hotbar != null)
		{
			Hotbar.SelectionChanged += OnSelectionChanged;
		}

		Equipment.ToolChanged += OnTierChanged;
		Equipment.WeaponChanged += OnTierChanged;

		if (Mining != null)
		{
			Mining.BlockHit += OnBlockHit;
			Mining.HitRejected += OnHitRejected;
		}

		if (Combat != null)
		{
			Combat.EnemyHit += OnEnemyStruck;
			Combat.HitResisted += OnEnemyStruck;
		}

		if (Eat != null)
		{
			Eat.Ate += Swing;
			Eat.Drank += Swing;
		}

		if (Build != null)
		{
			Build.StructureBuilt += OnStructureBuilt;
		}
	}

	private void Unsubscribe()
	{
		if (Hotbar != null)
		{
			Hotbar.SelectionChanged -= OnSelectionChanged;
		}

		if (Equipment != null)
		{
			Equipment.ToolChanged -= OnTierChanged;
			Equipment.WeaponChanged -= OnTierChanged;
		}

		if (Mining != null)
		{
			Mining.BlockHit -= OnBlockHit;
			Mining.HitRejected -= OnHitRejected;
		}

		if (Combat != null)
		{
			Combat.EnemyHit -= OnEnemyStruck;
			Combat.HitResisted -= OnEnemyStruck;
		}

		if (Eat != null)
		{
			Eat.Ate -= Swing;
			Eat.Drank -= Swing;
		}

		if (Build != null)
		{
			Build.StructureBuilt -= OnStructureBuilt;
		}
	}

	private void OnSelectionChanged(string itemId) => Refresh();

	private void OnTierChanged(int tier) => Refresh();

	private void OnBlockHit(int mineral) => Swing();

	private void OnHitRejected(DestructibleBlock block) => Swing();

	private void OnEnemyStruck(Node3D target) => Swing();

	private void OnStructureBuilt(string name) => Swing();
}
