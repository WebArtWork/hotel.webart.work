using System.Collections.Generic;
using ITKamianets.Engine.Graybox.EditorTools;
using ITKamianets.Engine.People.EditorTools;
using ITKamianets.Engine.SimUi;
using ITKamianets.Engine.Street;
using ITKamianets.Engine.Street.EditorTools;
using ITKamianets.Engine.TopDown;
using ITKamianets.Engine.Update;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using ITKamianets.Engine.Software;

namespace WebArtWork.Hotel.EditorTools
{
	/// <summary>Builds <c>Assets/Scenes/Main.unity</c> from scratch. Never edit the scene by hand. Menu: Hotel > Build Scene.</summary>
	public static partial class HotelSceneBuilder
	{
		public const string ScenePath = "Assets/Scenes/Main.unity";

		[MenuItem("Hotel/Build Scene")]
		public static void Build()
		{
			ApplySettings();
			ShapeKit.Begin();
			var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
			var world = new GameObject("World").transform;

			var outside = new StreetBuilder
			{
				LawnFrom = 10.2f, PavementBack = 7.4f, SnowFrom = 9.4f, LawnFront = -5.4f, DryHalf = new Vector2(9.6f, 6.9f), GrassTo = new Vector2(24f, 15f), FirstNeighbour = 24f,
				Trees = new[] { (-13f, 0.5f, "chestnut", 1.15f), (-12f, 6f, "maple", 1.1f), (12.6f, 1f, "maple", 1.1f), (14f, 6.5f, "chestnut", 1.25f), (-4.5f, 11f, "chestnut", 1.3f), (4f, 11.5f, "maple", 1.4f) },
				Lamps = new[] { -11.5f, 11.5f },
			};
			outside.Street(world);
			outside.Grass(world, new PlaceView[0]);

			var root = new GameObject("Game");
			var game = root.AddComponent<HotelGame>();
			var lamps = new List<Light>();
			game.Building = Building(world, lamps);
			game.Lamps = lamps.ToArray();
			game.Weather = outside.Weather(world);
			game.PersonPrefab = PersonBuilder.Build(SoftwareLibrary.Hotel.Theme.Primary);
			game.Basis = ShapeKit.Paint(UiKit.Colours.Cream);
			game.Updater = root.AddComponent<AutoUpdater>();
			game.Sounds = root.AddComponent<HotelSounds>();
			var lens = Lens();
			var sun = StreetBuilder.Sun();
			game.DayLight = sun.gameObject.AddComponent<DayLight>();
			game.DayLight.Sun = sun;
			game.DayLight.Camera = lens;
			StreetBuilder.Look("GameLook");
			game.Play = Play(root, game, lens);

			var screens = root.AddComponent<GameScreens>();
			screens.Game = game;
			screens.Lens = lens;
			screens.Overhead = lens.GetComponent<OverheadCamera>();

			System.IO.Directory.CreateDirectory("Assets/Scenes");
			EditorSceneManager.SaveScene(scene, ScenePath);
			EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
			AssetDatabase.SaveAssets();
			Debug.Log("[" + GameInfo.Name + "] Scene built: " + ScenePath);
		}

		static Camera Lens()
		{
			var holder = new GameObject("Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
			var lens = holder.GetComponent<Camera>();
			(lens.fieldOfView, lens.nearClipPlane, lens.farClipPlane, lens.clearFlags) = (26f, 1f, 160f, CameraClearFlags.SolidColor);
			lens.backgroundColor = StreetColours.MorningSky;
			var data = lens.GetUniversalAdditionalCameraData();
			data.renderPostProcessing = true;
			data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
			var overhead = holder.AddComponent<OverheadCamera>();
			(overhead.Pitch, overhead.Yaw, overhead.Distance, overhead.MinDistance, overhead.MaxDistance) = (48f, 28f, 38f, 12f, 50f);
			overhead.Focus = new Vector3(0.4f, 0f, 0.2f);
			overhead.Bounds = new Rect(-10f, -8f, 20f, 16f);
			overhead.EdgePan = false;
			return lens;
		}

		static void ApplySettings()
		{
			PlayerSettings.companyName = GameInfo.Company;
			PlayerSettings.productName = GameInfo.Name;
			PlayerSettings.bundleVersion = GameInfo.Version;
			foreach (var target in new[] { NamedBuildTarget.Standalone, NamedBuildTarget.Android, NamedBuildTarget.iOS }) PlayerSettings.SetApplicationIdentifier(target, GameInfo.Bundle);
			var parts = System.Version.Parse(GameInfo.Version);
			PlayerSettings.Android.bundleVersionCode = parts.Major * 10000 + parts.Minor * 100 + parts.Build;
			var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icon/icon.png");
			if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
		}
	}
}
