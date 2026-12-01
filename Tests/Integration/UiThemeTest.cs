namespace Tests.Integration;

using System.Threading.Tasks;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

// Spec 205: un Theme para todo el proyecto y barras en el HUD.
[TestSuite]
[RequireGodotRuntime]
public class UiThemeTest
{
	[TestCase]
	public void ElProyectoUsaElThemeConLaFuentePixel()
	{
		Theme theme = ThemeDB.GetProjectTheme();

		AssertThat(theme).IsNotNull();
		// Una variación de la fuente pixel sin ligaduras: con "liga", "fi" se dibujaba como otra letra.
		var font = theme.DefaultFont as FontVariation;
		AssertThat(font).IsNotNull();
		AssertThat(font.BaseFont.ResourcePath).Contains("PixelifySans");
		AssertThat(font.OpentypeFeatures[(int)TextServerManager.GetPrimaryInterface().NameToTag("liga")].AsInt32()).IsEqual(0);
		AssertThat(theme.HasStylebox("normal", "Button")).IsTrue();
		AssertThat(theme.HasStylebox("panel", "PanelContainer")).IsTrue();
	}

	[TestCase]
	public async Task LaBarraSePoneEnAlertaCuandoQuedaPoco()
	{
		var bar = GD.Load<PackedScene>("res://UI/StatBar.tscn").Instantiate<StatBar>();
		ISceneRunner runner = ISceneRunner.Load(bar, autoFree: true);
		await runner.AwaitIdleFrame();

		bar.SetValue(80, 100);
		AssertThat(bar.IsLow).IsFalse();
		AssertThat(bar.ValueLabel.Text).IsEqual("80/100");

		bar.SetValue(20, 100);
		AssertThat(bar.IsLow).IsTrue();
		AssertThat(bar.Bar.Value).IsEqual(20.0);
	}

	[TestCase]
	public async Task LaBarraDeVidaDelHudMuestraElDano()
	{
		ISceneRunner runner = ISceneRunner.Load("res://Player/player.tscn", autoFree: true);
		await runner.AwaitIdleFrame();

		var player = (Player)runner.Scene();
		var bar = player.GetNode<StatBar>("Hud/Vitals/HealthBar");
		int before = player.Health.Current;

		player.Health.TakeDamage(10);

		AssertThat(bar.Bar.Value).IsEqual((double)(before - 10));
		AssertThat(bar.ValueLabel.Text).IsEqual($"{before - 10}/{player.Health.MaxHealth}");
	}
}
