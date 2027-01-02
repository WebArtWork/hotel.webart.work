using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.VRoom;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using ITKamianets.Engine.Software;

namespace WebArtWork.Hotel.Tests
{
	/// <summary>The real scene, through its real buttons. HOTEL_SHOTS names a folder for pictures of what the player sees.</summary>
	public sealed partial class GameTests
	{
		const long Day = 720_000;
		string _folder;
		long _now;
		float _scale;
		HotelGame _game;
		GameScreens _screens;

		[UnitySetUp]
		public IEnumerator SetUp()
		{
			_scale = Time.timeScale;
			_folder = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
			// 1 March 2027, noon.
			_now = 1_803_902_400_000;
			HotelGame.SaveDirectory = _folder;
			HotelGame.Now = () => _now;
			yield return Load(Language.English);
		}

		IEnumerator Load(Language language)
		{
			yield return SceneManager.LoadSceneAsync("Main");
			_game = Object.FindFirstObjectByType<HotelGame>();
			_screens = Object.FindFirstObjectByType<GameScreens>();
			_game.ChooseLanguage(language);
			yield return null;
			yield return null;
		}

		[TearDown]
		public void TearDown()
		{
			HotelGame.SaveDirectory = null;
			HotelGame.Now = () => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
			HotelDesigns.Ask = null;
			Time.timeScale = _scale;
			if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
		}

		static Button Find(string name) => Object.FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(button => button.name == name);

		static IEnumerator Press(string name)
		{
			var button = Find(name);
			Assert.IsNotNull(button, "No button " + name);
			Assert.IsTrue(button.interactable, "Cannot press " + name);
			button.onClick.Invoke();
			yield return null;
			yield return null;
		}

		IEnumerator Pass(long ms, long step = 1000)
		{
			for (var done = 0L; done < ms; done += step)
			{
				_now += step;
				yield return null;
			}
		}

		/// <summary>A hotel with ten rooms and a team, some days old.</summary>
		IEnumerator Grown(int days)
		{
			_game.Do(hotel =>
			{
				hotel.State.Cash = 2_000_000;
				foreach (var place in Catalog.Rooms) hotel.Furnish(place.Number);
				hotel.ChoosePlan("enterprise");
				foreach (var role in new[] { RoleIds.Receptionist, RoleIds.Receptionist, RoleIds.Housekeeper, RoleIds.Housekeeper, RoleIds.Cook, RoleIds.Manager, RoleIds.Maintenance }) hotel.Hire(hotel.Candidates(role)[0]);
				hotel.SetOpen(true);
				return null;
			});
			_now += days * Day;
			yield return null;
			yield return null;
		}

		[UnityTest]
		public IEnumerator Player_FurnishesHiresOpens_AndEarns()
		{
			Assert.IsNotNull(GameScreens.NextStep(_game.Hotel));
			yield return Press("Tablet");
			_screens.OpenApp(Apps.Rooms);
			yield return null;
			foreach (var number in new[] { 101, 102, 103 })
			{
				yield return Press("Room " + number);
				yield return Press("Furnish");
			}
			Assert.AreEqual(3, _game.Hotel.State.Rooms.Count);
			_screens.OpenApp(Apps.Plans);
			yield return null;
			yield return Press("Choose start");
			_screens.OpenApp(Apps.Team);
			yield return null;
			// EduDB is its own program: the first tab of the team leads there.
			yield return Press("Tab edudb");
			Assert.AreEqual(Apps.Jobs, _screens.App);
			yield return Press("Role " + RoleIds.Receptionist);
			yield return Press("Hire");
			Assert.AreEqual(1, _game.Hotel.State.Team.Count);
			_screens.OpenApp(null);
			yield return null;
			yield return Press("OpenDoors");
			Assert.IsTrue(_game.Hotel.State.Open);
			var most = 0;
			for (var i = 0; i < 4 * 72; i++)
			{
				_now += 10_000;
				yield return null;
				most = Mathf.Max(most, Object.FindObjectsByType<ITKamianets.Engine.People.PersonView>(FindObjectsSortMode.None).Length);
			}
			Assert.Greater(_game.Hotel.State.Total.Income + _game.Hotel.State.Today.Income, 0);
			Assert.Greater(most, 1, "People have to be seen in the hotel.");
		}

		[UnityTest]
		public IEnumerator Building_ShowsWhatTheHotelHas()
		{
			var before = _game.Building.Rooms.Count(room => room.Furnished.activeInHierarchy);
			Assert.AreEqual(0, before);
			yield return Shot("00-empty");
			yield return Grown(12);
			yield return Pass(100_000);
			Assert.AreEqual(10, _game.Building.Rooms.Count(room => room.Furnished.activeSelf));
			yield return Shot("01-floor-1");
			yield return Press("Floor");
			yield return Pass(20_000);
			yield return Shot("02-floor-2");
		}

		[UnityTest]
		public IEnumerator EveryApp_Opens([Values(Language.English, Language.Ukrainian)] Language language)
		{
			_game.ChooseLanguage(language);
			yield return Grown(20);
			yield return Pass(8_000);
			foreach (var app in Apps.All)
			{
				_screens.OpenApp(app);
				yield return null;
				yield return null;
				Assert.AreEqual(app, _screens.App);
				Assert.IsNull(Find("SeePlans"), app + " is locked with the best plan");
				CheckTexts(app, language);
				foreach (var software in SoftwareLibrary.All) Assert.IsNotNull(Find("Program " + software.Id), app);
				yield return Shot("10-" + app + "-" + language);
			}
			_screens.OpenApp(Apps.Team);
			yield return null;
			foreach (var tab in new[] { "people", "week" })
			{
				yield return Press("Tab " + tab);
				CheckTexts(tab, language);
				yield return Shot("20-" + tab + "-" + language);
			}
			_screens.OpenApp(null);
			yield return null;
			foreach (var (button, parts) in new[] { ("Team", new[] { "find", "people", "week" }), ("CRM", new[] { "hotel", "plans", "uses" }), ("Interior", new[] { "vroom", "styles", "place", "equipment" }) })
			{
				yield return Press(button);
				foreach (var part in parts)
				{
					yield return Press("Part " + part);
					yield return null;
					CheckTexts(button + " " + part, language);
					yield return Shot("25-" + button + "-" + part + "-" + language);
				}
				yield return Press("Close");
			}
			yield return Press("Settings");
			CheckTexts("Settings", language);
			yield return Shot("30-settings-" + language);
			_screens.OpenSettings(false);
			_game.Do(h => h.SetOpen(false));
			yield return null;
			CheckTexts("Closed", language);
			yield return Shot("31-closed-" + language);
		}

		/// <summary>No text is cut, and none is left in the other language.</summary>
		void CheckTexts(string page, Language language)
		{
			Canvas.ForceUpdateCanvases();
			var problems = new List<string>();
			foreach (var text in Object.FindObjectsByType<Text>(FindObjectsSortMode.None))
			{
				if (string.IsNullOrWhiteSpace(text.text)) continue;
				var box = text.rectTransform.rect;
				var smallest = text.resizeTextForBestFit ? text.resizeTextMinSize : text.fontSize;
				var settings = text.GetGenerationSettings(box.size);
				settings.resizeTextForBestFit = false;
				settings.fontSize = smallest;
				settings.scaleFactor = 1f;
				var width = text.cachedTextGeneratorForLayout.GetPreferredWidth(text.text, settings);
				var height = text.cachedTextGeneratorForLayout.GetPreferredHeight(text.text, settings);
				if (text.horizontalOverflow == HorizontalWrapMode.Overflow ? width > box.width + 2 : height > box.height + 6) problems.Add("too long: " + text.text);
				if (language == Language.Ukrainian && text.text.Any(c => c >= 'a' && c <= 'z') && !Own.Any(text.text.Contains)) problems.Add("not translated: " + text.text);
			}
			CollectionAssert.IsEmpty(problems.Distinct(), page);
		}

		static readonly string[] Own = { "Hotel Upwork", "EduDB", "VRoom", "English", "Start", "Pro", "Enterprise", "Hotel AI", "Hotel Business", "id", "edudb.webart.work" };

		[UnityTest]
		public IEnumerator Programs_StandOnTheTablet_AndOpen()
		{
			yield return Grown(1);
			yield return Press("Tablet");
			yield return Press("Program vroom");
			Assert.AreEqual(Apps.Designs, _screens.App);
			yield return Press("Program edudb");
			Assert.AreEqual(Apps.Jobs, _screens.App);
			yield return Press("Program hotel-upwork");
			Assert.AreEqual(Apps.Overview, _screens.App);
			_screens.OpenApp(Apps.Rooms);
			yield return null;
			yield return Press("OpenVRoom");
			Assert.AreEqual(Apps.Designs, _screens.App);
		}

		[UnityTest]
		public IEnumerator FreePlan_ShowsWhatIsLocked()
		{
			_game.Do(hotel => hotel.ChoosePlan("start"));
			_screens.OpenApp(Apps.Housekeeping);
			yield return null;
			Assert.IsNotNull(Find("SeePlans"));
			yield return Shot("40-locked");
			yield return Press("SeePlans");
			Assert.AreEqual(Apps.Plans, _screens.App);
			yield return Shot("41-plans");
		}

		[UnityTest]
		public IEnumerator Time_GoesOnWhileTheGameIsClosed()
		{
			yield return Grown(3);
			_game.Save();
			var day = _game.Hotel.Day;
			_now += 10 * Day;
			yield return Load(Language.Ukrainian);
			Assert.AreEqual(day + 10, _game.Hotel.Day);
			Assert.AreEqual(10, _game.Hotel.State.Rooms.Count);
			yield return Shot("50-back");
		}

		[UnityTest]
		public IEnumerator Settings_StartAgain_NeedsTwoPresses()
		{
			yield return Grown(2);
			_screens.OpenSettings(true);
			yield return null;
			yield return Press("Again");
			Assert.AreEqual(10, _game.Hotel.State.Rooms.Count);
			yield return Press("Again");
			Assert.AreEqual(0, _game.Hotel.State.Rooms.Count);
		}

		/// <summary>VRoom without a network: sample rooms made by Rooms~/make.py.</summary>
		static async Task<VRoomClient.Answer> Answer(string address, string body)
		{
			await Task.Yield();
			var name = address.Substring(address.LastIndexOf('/') + 1);
			if (body != null) name = "catalog.json";
			else if (name.EndsWith("01")) name = "room.json";
			else if (name.EndsWith("02")) name = "big.json";
			else if (name.EndsWith("03")) name = "floor1.json";
			else if (name.EndsWith("04")) name = "house.json";
			var path = Path.Combine("Assets/Tests/Rooms~", name);
			return File.Exists(path) ? new VRoomClient.Answer(200, File.ReadAllBytes(path)) : new VRoomClient.Answer(404, null);
		}

		/// <summary>The pictures of the website in docs/.</summary>
		[UnityTest]
		public IEnumerator Website_Pictures()
		{
			if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("HOTEL_SHOTS"))) Assert.Ignore("Only with HOTEL_SHOTS");
			yield return Grown(20);
			// The message about the time away goes.
			yield return new WaitForSecondsRealtime(7f);
			var hour = 7;
			foreach (var at in new[] { 8, 11, 15, 17 })
			{
				yield return Pass((at - hour) * 30_000);
				hour = at;
				foreach (var floor in new[] { 0, 1 })
				{
					_game.Look(floor);
					yield return Shot("site-" + at + "-" + floor, false);
					yield return Shot("site-seo-" + at + "-" + floor, false, 1200, 630);
					foreach (var language in new[] { Language.English, Language.Ukrainian })
					{
						_game.ChooseLanguage(language);
						yield return Shot("site-" + at + "-" + floor + "-" + language);
					}
				}
			}
			foreach (var number in new[] { 101, 202, 203, 204, 205, 206, 207 })
			{
				_screens.LookAt(number);
				_screens.Overhead.Snap();
				yield return null;
				yield return Shot("site-room-" + number, false);
			}
		}

		[UnityTest]
		public IEnumerator Design_OfVRoom_BuildsBothFloors()
		{
			HotelDesigns.Ask = Answer;
			yield return Load(Language.English);
			yield return Grown(1);
			_screens.OpenApp(Apps.Designs);
			yield return null;
			var shell = _game.Building.Inside.transform.Find("Blocks").GetComponentsInChildren<BoxCollider>(true).Where(box => box.name == "Shell").ToList();
			Assert.IsNotEmpty(shell);
			Assert.IsTrue(_game.Do(_ => _game.Designs.Use("https://example.com/?project=00000000000000000000000000000004")));
			for (var i = 0; i < 300 && !_game.Designs.IsShown(1) && _game.Designs.Problem == null; i++) yield return null;
			Assert.IsNull(_game.Designs.Problem);
			Assert.IsTrue(_game.Designs.IsShown(0) && _game.Designs.IsShown(1), "One project gives both floors");
			yield return null;
			CheckTexts("VRoom", Language.English);
			yield return Shot("60-vroom-app");
			foreach (var room in Catalog.Rooms)
			{
				var area = HotelPlan.RoomRect(room.Number);
				Assert.Less(area.width, 5f, room.Number + " is one of the drawn rooms");
				var bed = WorkPlaces.Of(Place.Bed, room.Number).Stand;
				Assert.IsTrue(area.Contains(new Vector2(bed.x, bed.z)), "The bed of " + room.Number + " is reached inside it");
			}
			// A way from the front door to a room upstairs has no gap that is walked through a wall.
			var way = HotelPlan.Way(HotelPlan.Street(true), HotelPlan.InRoom(205, 0f, 0f, 0f));
			Assert.Greater(way.Length, 5);
			var door = HotelPlan.Street(true).Out[1];
			var outside = HotelPlan.Way(HotelPlan.InRoom(205, 0f, 0f, 0f), HotelPlan.Street(true));
			Assert.IsTrue(outside.Any(point => Vector3.Distance(point, door) < 0.5f), "A guest leaves through the front door");
			Assert.IsTrue(shell.All(box => box != null && box.enabled), "The floors and the stair hold");
			_screens.OpenApp(null);
			for (var floor = 0; floor < HotelPlan.Floors; floor++)
			{
				_game.Look(floor);
				_screens.Overhead.Snap();
				yield return Pass(3_000);
				yield return Shot("61-vroom-floor" + (floor + 1));
			}
			_game.Work(RoleIds.Receptionist);
			for (var i = 0; i < 30; i++) yield return null;
			yield return Shot("62-vroom-inside");
			yield return Press("EndWork");
			yield return Press("Close");
			// A project of one floor draws the first floor only.
			_game.Do(_ => _game.Designs.Use("00000000000000000000000000000003"));
			for (var i = 0; i < 300 && (_game.Designs.IsShown(1) || !_game.Designs.IsShown(0)); i++) yield return null;
			Assert.IsTrue(_game.Designs.IsShown(0));
			Assert.IsFalse(_game.Designs.IsShown(1));
			Assert.AreEqual(4.5f, HotelPlan.RoomRect(201).width, 0.01f);
			// A design that does not do leaves the walls of the hotel.
			foreach (var (id, problem) in new[]
			{
				("00000000000000000000000000000001", "The first floor needs three rooms with a bed, each with its own walls"),
				("00000000000000000000000000000002", "This design is bigger than the hotel"),
				("00000000000000000000000000000009", "VRoom has no project with this id"),
			})
			{
				_game.Do(_ => _game.Designs.Use(id));
				for (var i = 0; i < 300 && _game.Designs.Problem == null; i++) yield return null;
				Assert.AreEqual(problem, _game.Designs.Problem);
				Assert.IsFalse(_game.Designs.IsShown(0));
				Assert.AreEqual(4.5f, HotelPlan.RoomRect(101).width, 0.01f);
			}
		}

		/// <summary>A text without an id changes nothing.</summary>
		[UnityTest]
		public IEnumerator Design_WithoutAnId_KeepsTheWalls()
		{
			yield return Grown(1);
			_screens.OpenApp(Apps.Designs);
			yield return null;
			_game.Do(_ => _game.Designs.Use("no id here!"));
			Assert.IsNull(_game.Hotel.State.Design);
		}

		/// <summary>A picture of what the player sees. The screens are drawn over the world without its light and colour effects, as in the game.</summary>
		IEnumerator Shot(string name, bool screens = true, int width = 1600, int height = 900)
		{
			var folder = Environment.GetEnvironmentVariable("HOTEL_SHOTS");
			if (string.IsNullOrEmpty(folder)) yield break;
			Directory.CreateDirectory(folder);
#if UNITY_EDITOR
			// Without this the first pictures show materials whose shaders are not ready yet.
			UnityEditor.ShaderUtil.allowAsyncCompilation = false;
#endif
			// The animations of the screens and the light come to rest.
			for (var i = 0; i < 20; i++) yield return null;
			var lens = Camera.main;
			var world = new RenderTexture(width, height, 24) { antiAliasing = 4 };
			lens.targetTexture = world;
			lens.Render();
			lens.targetTexture = null;
			var target = world;
			if (screens)
			{
				var canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(canvas => canvas.isRootCanvas && canvas.renderMode == RenderMode.ScreenSpaceOverlay).ToList();
				// Names over people stand where the real window has them, and this picture has another size.
				var names = GameObject.Find("Floaters");
				if (names != null) names.SetActive(false);
				var back = new GameObject("Back", typeof(Canvas), typeof(RawImage)).GetComponent<Canvas>();
				back.GetComponent<RawImage>().texture = world;
				back.sortingOrder = -1000;
				canvases.Add(back);
				// Far below the hotel, so it sees nothing but the screens.
				var glass = new GameObject("Glass").AddComponent<Camera>();
				glass.enabled = false;
				glass.transform.position = Vector3.down * 5000f;
				glass.nearClipPlane = 0.3f;
				glass.farClipPlane = 5f;
				glass.targetTexture = target = new RenderTexture(width, height, 24) { antiAliasing = 4 };
				foreach (var canvas in canvases)
				{
					canvas.renderMode = RenderMode.ScreenSpaceCamera;
					canvas.worldCamera = glass;
					canvas.planeDistance = 1f;
				}
				Canvas.ForceUpdateCanvases();
				glass.Render();
				canvases.Remove(back);
				Object.DestroyImmediate(back.gameObject);
				foreach (var canvas in canvases) canvas.renderMode = RenderMode.ScreenSpaceOverlay;
				glass.targetTexture = null;
				Object.DestroyImmediate(glass.gameObject);
				if (names != null) names.SetActive(true);
			}
			RenderTexture.active = target;
			var picture = new Texture2D(width, height, TextureFormat.RGB24, false);
			picture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
			RenderTexture.active = null;
			File.WriteAllBytes(Path.Combine(folder, name + ".png"), picture.EncodeToPNG());
			Object.Destroy(picture);
			world.Release();
			target.Release();
			yield return null;
		}
	}
}
