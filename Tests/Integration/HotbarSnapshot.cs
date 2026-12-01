namespace Tests.Integration;

/// <summary>
/// Los tests usan el WorldState compartido (la partida real). Esto guarda su hotbar antes de un
/// test y la deja igual al terminar, para que un test no cambie lo que ve el siguiente.
/// </summary>
internal sealed class HotbarSnapshot
{
	private readonly string[] slots = new string[Hotbar.Size];
	private readonly int selected;

	public HotbarSnapshot()
	{
		WorldState world = WorldState.Instance;

		for (int i = 0; i < Hotbar.Size; i++)
		{
			slots[i] = world.GetHotbarItem(i);
		}

		selected = world.HotbarSelected;
	}

	/// <summary>Punto de partida conocido: el pico en la casilla 1, seleccionada, y el resto vacías.</summary>
	public static void ResetToNewGame()
	{
		WorldState world = WorldState.Instance;

		for (int i = 0; i < Hotbar.Size; i++)
		{
			world.AssignHotbarSlot(i, i == 0 ? ItemCatalog.Pickaxe : null);
		}

		world.SelectHotbarSlot(0);
	}

	/// <summary>Pone <paramref name="itemId"/> en la mano (lo asigna a la casilla 2 si no estaba).</summary>
	public static void Hold(string itemId)
	{
		WorldState world = WorldState.Instance;
		int slot = world.HotbarSlotOf(itemId);

		if (slot < 0)
		{
			slot = 1;
			world.AssignHotbarSlot(slot, itemId);
		}

		world.SelectHotbarSlot(slot);
	}

	public void Restore()
	{
		WorldState world = WorldState.Instance;

		for (int i = 0; i < Hotbar.Size; i++)
		{
			world.AssignHotbarSlot(i, slots[i]);
		}

		world.SelectHotbarSlot(selected);
	}
}
