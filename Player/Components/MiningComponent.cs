using Godot;

/// <summary>
/// Minar: golpea el bloque apuntado mientras se mantiene "mine", y al romperlo
/// suma el mineral a la mochila (GDD 2.1.2). Solo se mina con el pico en la mano
/// (spec 202c); con otra cosa el bloque destella y se avisa. Avisa al HUD con señales.
/// </summary>
public partial class MiningComponent : Node3D
{
	[Signal]
	public delegate void TargetAcquiredEventHandler(DestructibleBlock block);

	[Signal]
	public delegate void TargetLostEventHandler();

	/// <summary>El golpe no entró: no hay pico en la mano, o el pico no alcanza.</summary>
	[Signal]
	public delegate void HitRejectedEventHandler(DestructibleBlock block);

	[Signal]
	public delegate void BlockDestroyedEventHandler(int mineral);

	// Un golpe que sí entró (lo escucha el audio).
	[Signal]
	public delegate void BlockHitEventHandler(int mineral);

	// El mineral entró a la mochila (con la mochila llena se pierde y no se avisa).
	[Signal]
	public delegate void MineralCollectedEventHandler(string itemId);

	[ExportCategory("MiningComponent")]
	[ExportGroup("Referencias")]
	[Export] public Camera3D Camera;
	// El rayo lo ignora (el propio jugador).
	[Export] public CollisionObject3D ExcludedBody;
	[Export] public PlayerEquipment Equipment;

	[ExportGroup("Minado")]
	// Metros desde el jugador (CrosshairRay suma la distancia de la cámara).
	[Export] public float Range = 4.0f;
	// Segundos entre golpe y golpe mientras se mantiene presionado.
	[Export] public float HitCooldown = 0.3f;
	[Export(PropertyHint.Layers3DPhysics)] public uint TargetLayers = 1;
	// Cada cuánto se puede repetir el aviso de "solo con el pico".
	[Export] public float WrongToolMessageSeconds = 4.0f;

	private DestructibleBlock target;
	private float cooldownLeft;
	private float wrongToolMessageLeft;
	private bool enabled = true;

	/// <summary>Bloque apuntado ahora mismo, o null.</summary>
	public DestructibleBlock Target => GodotObject.IsInstanceValid(target) ? target : null;

	public ToolTier Tool => Equipment?.Tool ?? ToolTier.Basic;

	// Sin equipo (escenas sueltas, tests viejos) se comporta como con el pico.
	private string ItemInHand => Equipment != null ? Equipment.ItemInHand : ItemCatalog.Pickaxe;

	// BuildComponent lo apaga con un material de construcción en la mano, para que el clic no haga las dos cosas.
	public bool Enabled
	{
		get => enabled;
		set
		{
			enabled = value;

			if (!enabled)
			{
				UpdateTarget(null);
			}
		}
	}

	public override void _PhysicsProcess(double delta)
	{
		if (Camera == null || !Enabled)
		{
			return;
		}

		cooldownLeft = Mathf.Max(0.0f, cooldownLeft - (float)delta);
		wrongToolMessageLeft = Mathf.Max(0.0f, wrongToolMessageLeft - (float)delta);

		UpdateTarget(RaycastFromCrosshair());

		if (ShouldStrike())
		{
			StrikeBlock(target);
		}
	}

	/// <summary>Un golpe al bloque con lo que hay en la mano. Público para probarlo sin apuntar con el mouse.</summary>
	public void StrikeBlock(DestructibleBlock block)
	{
		cooldownLeft = HitCooldown;

		if (!HandRules.CanMine(ItemInHand))
		{
			Reject(block);
			WarnWrongTool();
			return;
		}

		if (!block.TakeDamage(Equipment?.MiningDamage ?? 1, Tool))
		{
			Reject(block);
			return;
		}

		EmitSignal(SignalName.BlockHit, (int)block.Mineral);

		if (block.Health <= 0)
		{
			CollectMineral(block.Mineral);
			EmitSignal(SignalName.BlockDestroyed, (int)block.Mineral);

			// El bloque ya se liberó: se suelta ya para que el HUD no muestre un nodo muerto.
			if (block == target)
			{
				target = null;
				EmitSignal(SignalName.TargetLost);
			}
		}
	}

	private DestructibleBlock RaycastFromCrosshair()
	{
		if (!CrosshairRay.Cast(Camera, Range, TargetLayers, ExcludedBody, out CrosshairRay.Hit hit))
		{
			return null;
		}

		return hit.Collider as DestructibleBlock;
	}

	private void UpdateTarget(DestructibleBlock next)
	{
		if (next == Target)
		{
			return;
		}

		if (Target != null)
		{
			target.SetHighlighted(false);
			EmitSignal(SignalName.TargetLost);
		}

		target = next;

		if (target != null)
		{
			target.SetHighlighted(true);
			EmitSignal(SignalName.TargetAcquired, target);
		}
	}

	// Con comida o agua en la mano el clic es de EatComponent: acá no se golpea.
	private bool ShouldStrike()
	{
		return Target != null
			&& cooldownLeft <= 0.0f
			&& UiState.PlayerHasControl
			&& Input.IsActionPressed("mine")
			&& HandRules.IsSwung(ItemInHand);
	}

	private void Reject(DestructibleBlock block)
	{
		block.FlashRejected();
		EmitSignal(SignalName.HitRejected, block);
	}

	// Dice dónde está el pico, para que el jugador sepa qué número apretar.
	private void WarnWrongTool()
	{
		if (wrongToolMessageLeft > 0.0f)
		{
			return;
		}

		wrongToolMessageLeft = WrongToolMessageSeconds;
		int slot = WorldState.Instance?.HotbarSlotOf(ItemCatalog.Pickaxe) ?? -1;

		GameEvents.PostMessage(slot >= 0
			? $"Solo puedes minar con el pico: está en la casilla {slot + 1}"
			: "Solo puedes minar con el pico: ponlo en la hotbar desde la mochila (Tab)");
	}

	private void CollectMineral(MineralType mineral)
	{
		string itemId = ItemCatalog.IdOf(mineral);

		if (WorldState.Instance == null)
		{
			return;
		}

		if (!WorldState.Instance.TryAddItem(itemId))
		{
			GameEvents.PostMessage($"Mochila llena: se perdió 1 {ItemCatalog.DisplayName(itemId)}");
			return;
		}

		EmitSignal(SignalName.MineralCollected, itemId);
	}
}
