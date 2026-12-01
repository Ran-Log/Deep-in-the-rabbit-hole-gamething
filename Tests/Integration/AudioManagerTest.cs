namespace Tests.Integration;

using System.Threading.Tasks;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

[TestSuite]
[RequireGodotRuntime]
public class AudioManagerTest
{
	[TestCase]
	public void ElAutoloadTieneTodosLosSonidosAsignados()
	{
		AudioManager audio = AudioManager.Instance;

		AssertThat(audio).IsNotNull();

		AudioStream[] sounds =
		{
			audio.MineHit, audio.BlockBreak, audio.Pickup, audio.HitRejected,
			audio.EnemyHit, audio.EnemyDeath, audio.PlayerHurt, audio.PlayerDeath,
			audio.ChestOpen, audio.NoteOpen, audio.Eat, audio.Upgrade, audio.Build,
			audio.NightFalls, audio.Explosion, audio.Victory, audio.UiClick, audio.DayAmbience, audio.NightAmbience,
			// Spec 203.
			audio.BedRest, audio.TorchToggle, audio.ItemDrop, audio.Footstep, audio.UiHover,
			audio.BackpackOpen, audio.StationOpen, audio.PageFlip, audio.BookClose,
		};

		foreach (AudioStream sound in sounds)
		{
			AssertThat(sound).IsNotNull();
		}
	}

	// Spec 209: música CC0 en el menú, de día y de noche, y en loop.
	[TestCase]
	public void HayMusicaParaElMenuElDiaYLaNoche()
	{
		AudioManager audio = AudioManager.Instance;

		foreach (AudioStream music in new[] { audio.MenuMusic, audio.DayMusic, audio.NightMusic })
		{
			AssertThat(music).IsNotNull();
			AssertThat(((AudioStreamOggVorbis)music).Loop).IsTrue();
		}
	}

	[TestCase]
	public void CambiarDeTemaRecuerdaCualSuena()
	{
		AudioManager audio = AudioManager.Instance;
		AudioManager.MusicTrack before = audio.CurrentMusic;

		audio.PlayMusic(AudioManager.MusicTrack.Night);
		AssertThat(audio.CurrentMusic).IsEqual(AudioManager.MusicTrack.Night);

		audio.PlayMusic(AudioManager.MusicTrack.Menu);
		AssertThat(audio.CurrentMusic).IsEqual(AudioManager.MusicTrack.Menu);

		audio.PlayMusic(before);
	}

	[TestCase]
	public async Task UnMenuPrincipalPoneLaMusicaDelMenu()
	{
		AudioManager.Instance.PlayMusic(AudioManager.MusicTrack.None);

		ISceneRunner runner = ISceneRunner.Load("res://UI/MainMenu.tscn", autoFree: true);
		await runner.AwaitIdleFrame();

		AssertThat(AudioManager.Instance.CurrentMusic).IsEqual(AudioManager.MusicTrack.Menu);
	}

	[TestCase]
	public async Task UnBotonQueEntraAlArbolSuenaAlPresionarlo()
	{
		var button = new Button();
		ISceneRunner runner = ISceneRunner.Load(button, autoFree: true);
		await runner.AwaitIdleFrame();

		button.EmitSignal(BaseButton.SignalName.Pressed);

		AssertThat(AudioManager.Instance.LastPlayed).IsSame(AudioManager.Instance.UiClick);
	}

	// --- Spec 203: interacciones, pantallas y pasos ---

	[TestCase]
	public async Task AbrirLaMochilaSuenaATela()
	{
		var inventory = GD.Load<PackedScene>("res://UI/InventoryScreen.tscn").Instantiate<InventoryScreen>();
		ISceneRunner runner = ISceneRunner.Load(inventory, autoFree: true);
		await runner.AwaitIdleFrame();

		inventory.SetOpen(true);
		AssertThat(AudioManager.Instance.LastPlayed).IsSame(AudioManager.Instance.BackpackOpen);

		inventory.SetOpen(false);
	}

	[TestCase]
	public async Task EncenderUnaAntorchaSuena()
	{
		var torch = GD.Load<PackedScene>("res://World/Props/Torch.tscn").Instantiate<Torch>();
		ISceneRunner runner = ISceneRunner.Load(torch, autoFree: true);
		await runner.AwaitIdleFrame();

		torch.Interact(null);

		AssertThat(AudioManager.Instance.LastPlayed).IsSame(AudioManager.Instance.TorchToggle);
	}

	[TestCase]
	public async Task CadaPasoSuena()
	{
		var steps = new FootstepComponent { Body = new CharacterBody3D() };
		steps.AddChild(steps.Body);
		ISceneRunner runner = ISceneRunner.Load(steps, autoFree: true);
		await runner.AwaitIdleFrame();

		steps.EmitSignal(FootstepComponent.SignalName.Stepped);

		AssertThat(AudioManager.Instance.LastPlayed).IsSame(AudioManager.Instance.Footstep);
	}

	[TestCase]
	public async Task PasarElMouseSobreUnBotonSuenaSoloSiEstaHabilitado()
	{
		var button = new Button { Disabled = true };
		ISceneRunner runner = ISceneRunner.Load(button, autoFree: true);
		await runner.AwaitIdleFrame();

		AudioManager.Instance.Play(AudioManager.Instance.UiClick);
		button.EmitSignal(Control.SignalName.MouseEntered);
		AssertThat(AudioManager.Instance.LastPlayed).IsSame(AudioManager.Instance.UiClick);

		button.Disabled = false;
		button.EmitSignal(Control.SignalName.MouseEntered);
		AssertThat(AudioManager.Instance.LastPlayed).IsSame(AudioManager.Instance.UiHover);
	}

	[TestCase]
	public async Task SoloLasMejorasRealesSuenan()
	{
		var equipment = new PlayerEquipment();
		ISceneRunner runner = ISceneRunner.Load(equipment, autoFree: true);
		await runner.AwaitIdleFrame();

		// Cargar o empezar una partida cambia el equipo sin que sea una mejora: no suena.
		AudioManager.Instance.Play(AudioManager.Instance.UiClick);
		equipment.EmitSignal(PlayerEquipment.SignalName.ToolChanged, (int)ToolTier.Advanced);
		AssertThat(AudioManager.Instance.LastPlayed).IsSame(AudioManager.Instance.UiClick);

		WorldState.Instance.EmitSignal(WorldState.SignalName.Upgraded, UpgradeTable.CampLine, 1);
		AssertThat(AudioManager.Instance.LastPlayed).IsSame(AudioManager.Instance.Upgrade);
	}

	[TestCase]
	public async Task GolpearAUnEnemigoYMatarloSuena()
	{
		ISceneRunner runner = ISceneRunner.Load("res://Enemies/Zombie.tscn", autoFree: false);
		await runner.AwaitIdleFrame();

		var enemy = (Enemy)runner.Scene();
		enemy.TakeHit(999, enemy.GlobalPosition + Vector3.Forward);

		AssertThat(AudioManager.Instance.LastPlayed).IsSame(AudioManager.Instance.EnemyDeath);

		await runner.SimulateFrames(2);
	}
}
