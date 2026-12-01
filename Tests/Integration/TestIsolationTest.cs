namespace Tests.Integration;

using GdUnit4;
using static GdUnit4.Assertions;

// Los tests no deben depender de la partida del jugador ni modificarla (.runsettings → DITRH_TESTS).
[TestSuite]
[RequireGodotRuntime]
public class TestIsolationTest
{
	[TestCase]
	public void LosTestsJueganEnSuPropiaPartida()
	{
		AssertThat(WorldState.IsTestRun)
			.OverrideFailureMessage("Falta DITRH_TESTS=1 en .runsettings: los tests estarían usando la partida del jugador")
			.IsTrue();
	}
}
