namespace Tests.Integration;

using static GdUnit4.Assertions;

/// <summary>
/// Los tests comparten la mochila de WorldState durante toda la corrida. Esto agrega solo lo que
/// falta para tener <c>amount</c>, en vez de sumar siempre: así la mochila no se llena test a test.
/// </summary>
internal static class TestInventory
{
	public static void EnsureAtLeast(string itemId, int amount)
	{
		int missing = amount - WorldState.Instance.GetItemCount(itemId);

		if (missing > 0)
		{
			AssertThat(WorldState.Instance.TryAddItem(itemId, missing))
				.OverrideFailureMessage($"No cupieron {missing} {itemId} en la mochila de los tests")
				.IsTrue();
		}
	}
}
