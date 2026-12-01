namespace Tests.Integration;

using System.Threading.Tasks;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

// El rayo de la mira reutiliza su lista de exclusión entre llamadas (fix del cierre del juego).
[TestSuite]
[RequireGodotRuntime]
public class CrosshairRayTest
{
	[TestCase]
	public async Task IgnoraElCuerpoExcluidoAunqueSeLlameVariasVeces()
	{
		var root = new Node3D();
		var camera = new Camera3D();
		StaticBody3D near = Box(new Vector3(0.0f, 0.0f, -3.0f));
		StaticBody3D far = Box(new Vector3(0.0f, 0.0f, -6.0f));
		root.AddChild(camera);
		root.AddChild(near);
		root.AddChild(far);

		ISceneRunner runner = ISceneRunner.Load(root, autoFree: true);
		await runner.SimulateFrames(3);

		AssertThat(CrosshairRay.Cast(camera, 10.0f, 1, null, out CrosshairRay.Hit first)).IsTrue();
		AssertThat(first.Collider).IsSame(near);

		for (int i = 0; i < 2; i++)
		{
			AssertThat(CrosshairRay.Cast(camera, 10.0f, 1, near, out CrosshairRay.Hit behind)).IsTrue();
			AssertThat(behind.Collider).IsSame(far);
		}

		AssertThat(CrosshairRay.Cast(camera, 10.0f, 1, far, out CrosshairRay.Hit again)).IsTrue();
		AssertThat(again.Collider).IsSame(near);
	}

	// Un cubo de 1 m con colisión en la capa 1, frente a la cámara (que mira hacia -Z).
	private static StaticBody3D Box(Vector3 position)
	{
		var body = new StaticBody3D { Position = position };
		body.AddChild(new CollisionShape3D { Shape = new BoxShape3D() });
		return body;
	}
}
