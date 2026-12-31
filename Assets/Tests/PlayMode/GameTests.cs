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

namespace WebArtWork.Hotel.Tests
{
	/// <summary>The real scene, through its real buttons. HOTEL_SHOTS names a folder for pictures of what the player sees.</summary>
	public sealed class GameTests
	{
		const long Day = 720_000;
		string _folder;
		long _now;
		HotelGame _game;
		GameScreens _screens;

		[UnitySetUp]
		public IEnumerator SetUp()
		{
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
			RoomDesigns.Ask = null;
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
			yield return Press("Role " + RoleIds.Receptionist);
			yield return Press("Hire");
			Assert.AreEqual(1, _game.Hotel.State.Team.Count);
			_screens.OpenApp(null);
			yield return null;
			yield return Press("Doors");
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
			_screens.OpenSettings(true);
			yield return null;
			CheckTexts("Settings", language);
			yield return Shot("30-settings-" + language);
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

		static readonly string[] Own = { "Hotel Upwork", "EduDB", "VRoom", "English", "Start", "Pro", "Enterprise", "Hotel AI", "Hotel Business", "id" };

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
			else if (name.EndsWith("02")) name = "hall.json";
			var path = Path.Combine("Assets/Tests/Rooms~", name);
			return File.Exists(path) ? new VRoomClient.Answer(200, File.ReadAllBytes(path)) : new VRoomClient.Answer(404, null);
		}

		/// <summary>Paste a link, the room gets the design; a hall is too big, and an unknown id keeps the furniture.</summary>
		[UnityTest]
		public IEnumerator Design_OfVRoom_FurnishesARoom()
		{
			RoomDesigns.Ask = Answer;
			yield return Load(Language.English);
			yield return Grown(1);
			foreach (var number in new[] { 203, 206 })
			{
				Assert.IsTrue(_game.Do(_ => _game.Designs.Use(number, "https://example.com/?project=00000000000000000000000000000001")));
				var view = _game.Building.Rooms.First(room => room.Number == number);
				for (var i = 0; i < 300 && !_game.Designs.IsShown(number); i++) yield return null;
				Assert.IsNull(_game.Designs.ProblemOf(number));
				Assert.IsTrue(_game.Designs.IsShown(number));
				yield return null;
				Assert.IsFalse(view.Set.activeSelf);
				var rect = HotelPlan.RoomRect(number);
				var bounds = new Bounds();
				for (var i = 0; i < 60; i++) yield return null;
				foreach (var part in view.Furnished.transform.Find("Design " + number).GetComponentsInChildren<Renderer>())
					if (bounds.size == Vector3.zero) bounds = part.bounds; else bounds.Encapsulate(part.bounds);
				Assert.Greater(bounds.min.x, rect.xMin - 0.3f);
				Assert.Less(bounds.max.x, rect.xMax + 0.3f);
				Assert.Greater(bounds.min.z, rect.yMin - 0.3f);
				Assert.Less(bounds.max.z, rect.yMax + 0.3f);
			}
			_screens.OpenApp(Apps.Rooms);
			yield return null;
			yield return Press("Room 203");
			yield return Press("LookAt");
			yield return Pass(3_000);
			yield return Shot("60-vroom");
			foreach (var (id, problem) in new[] { ("00000000000000000000000000000002", "This design is bigger than the room"), ("00000000000000000000000000000009", "VRoom has no project with this id") })
			{
				_game.Do(_ => _game.Designs.Use(203, id));
				for (var i = 0; i < 300 && _game.Designs.ProblemOf(203) == null; i++) yield return null;
				Assert.AreEqual(problem, _game.Designs.ProblemOf(203));
				Assert.IsTrue(_game.Building.Rooms.First(room => room.Number == 203).Set.activeSelf);
			}
			// The usual furniture comes back.
			_game.Do(hotel => hotel.SetDesign(206, null));
			yield return null;
			Assert.IsTrue(_game.Building.Rooms.First(room => room.Number == 206).Set.activeSelf);
		}

		/// <summary>A text without an id changes nothing.</summary>
		[UnityTest]
		public IEnumerator Design_WithoutAnId_KeepsTheFurniture()
		{
			yield return Grown(1);
			_screens.OpenApp(Apps.Rooms);
			yield return null;
			_game.Do(_ => _game.Designs.Use(101, "no id here!"));
			Assert.IsNull(_game.Hotel.RoomOf(101).Design);
		}

		IEnumerator Shot(string name)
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
			var target = new RenderTexture(1600, 900, 24) { antiAliasing = 4 };
			var canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(canvas => canvas.isRootCanvas && canvas.renderMode == RenderMode.ScreenSpaceOverlay).ToArray();
			lens.targetTexture = target;
			foreach (var canvas in canvases)
			{
				canvas.renderMode = RenderMode.ScreenSpaceCamera;
				canvas.worldCamera = lens;
				canvas.planeDistance = lens.nearClipPlane + 0.05f;
			}
			Canvas.ForceUpdateCanvases();
			lens.Render();
			lens.targetTexture = null;
			foreach (var canvas in canvases) canvas.renderMode = RenderMode.ScreenSpaceOverlay;
			RenderTexture.active = target;
			var picture = new Texture2D(1600, 900, TextureFormat.RGB24, false);
			picture.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
			RenderTexture.active = null;
			File.WriteAllBytes(Path.Combine(folder, name + ".png"), picture.EncodeToPNG());
			Object.Destroy(picture);
			target.Release();
			yield return null;
		}
	}
}
