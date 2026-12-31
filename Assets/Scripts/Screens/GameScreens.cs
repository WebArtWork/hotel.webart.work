using System;
using System.Collections.Generic;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.SimUi;
using ITKamianets.Engine.TopDown;
using ITKamianets.Engine.UI;
using UnityEngine;
using UnityEngine.UI;

namespace WebArtWork.Hotel
{
	/// <summary>Everything on the screen: the numbers on top, the buttons at the bottom, and the tablet of the owner.</summary>
	public sealed partial class GameScreens : MonoBehaviour
	{
		public HotelGame Game;
		public OverheadCamera Overhead;
		public Camera Lens;

		/// <summary>The app that is open on the tablet; null when it is put away.</summary>
		public string App { get; private set; }
		public bool SettingsOpen { get; private set; }

		UiKit _kit;
		Floaters _floaters;
		RectTransform _safe, _panel, _task, _bar;
		readonly RectTransform[] _cards = new RectTransform[3];
		Text _cash, _today, _clock, _date, _rating, _rooms, _taskText;
		Button _doors, _floor, _device, _settings;
		Tablet _tablet;
		float _next;
		readonly Queue<(string Text, bool Good)> _news = new Queue<(string, bool)>();
		float _nextNews;

		Hotel Hotel => Game.Hotel;

		void Start()
		{
			// Night blue and gold: the colours of the icon.
			(UiKit.Colours.Brand, UiKit.Colours.BrandDark, UiKit.Colours.Amber) = (CrmTheme.Hex(0x24344D), CrmTheme.Hex(0x182438), CrmTheme.Hex(0xE3A83B));
			_kit = new UiKit { Program = () => SoftwareLibrary.Hotel };
			AddIcons();
			UiBuilder.EnsureEventSystem(transform);
			var canvas = UiBuilder.CreateCanvas(transform, "Screens");
			// One unit is always 1/1080 of the height: a wide phone gets more room, not smaller text.
			canvas.GetComponent<CanvasScaler>().matchWidthOrHeight = 1f;
			var pad = UiBuilder.Box("CameraPad", canvas.transform, Vector2.zero, Vector2.one, Color.clear).AddComponent<CameraPad>();
			pad.Camera = Overhead;
			pad.Lens = Lens;
			_floaters = new Floaters(_kit, (RectTransform)canvas.transform, Lens);
			var safe = new GameObject("SafeArea", typeof(RectTransform));
			safe.transform.SetParent(canvas.transform, false);
			_safe = (RectTransform)safe.transform;
			var area = Screen.safeArea;
			_safe.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
			_safe.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
			_safe.offsetMin = _safe.offsetMax = Vector2.zero;

			var money = _kit.Card("Money", _safe, 24, 24, 380, 108, UiKit.Colours.Cream);
			_cash = _kit.Raw(money, "", 26, 10, 330, 54, 44, UiKit.Colours.Ink, TextAnchor.MiddleLeft, true, false);
			_today = _kit.Raw(money, "", 26, 62, 330, 34, 23, UiKit.Colours.Muted, TextAnchor.MiddleLeft, false, false);
			var clock = Anchor(_kit.Card("Clock", _safe, 0, 0, 380, 108, UiKit.Colours.Cream), new Vector2(0.5f, 1f), new Vector2(0f, -24f));
			_clock = _kit.Raw(clock, "", 0, 10, 380, 54, 38, UiKit.Colours.Ink, TextAnchor.MiddleCenter, true, false);
			_date = _kit.Raw(clock, "", 0, 62, 380, 34, 23, UiKit.Colours.Muted, TextAnchor.MiddleCenter, false, false);
			var rating = Anchor(_kit.Card("Rating", _safe, 0, 0, 330, 108, UiKit.Colours.Cream), Vector2.one, new Vector2(-24f, -24f));
			UiKit.Star(rating, 24, 16, 42, UiKit.Colours.Amber);
			_rating = _kit.Raw(rating, "", 78, 10, 230, 54, 40, UiKit.Colours.Ink, TextAnchor.MiddleLeft, true, false);
			_rooms = _kit.Raw(rating, "", 26, 62, 290, 34, 23, UiKit.Colours.Muted, TextAnchor.MiddleLeft, false, false);

			_task = Anchor(_kit.Card("NextStep", _safe, 0, 0, 700, 62, UiKit.Colours.Brand), new Vector2(0.5f, 1f), new Vector2(0f, -144f));
			_taskText = _kit.Raw(_task, "", 20, 0, 660, 62, 25, UiKit.Colours.Cream, TextAnchor.MiddleCenter, true, false);

			(_cards[0], _cards[1], _cards[2]) = (money, clock, rating);
			var bar = _bar = Anchor(_kit.Card("Places", _safe, 0, 0, 980, 96, UiKit.Colours.Cream), new Vector2(0.5f, 0f), new Vector2(0f, 20f));
			_doors = _kit.Button(bar, "", 10, 12, 270, 72, UiKit.Look.Accent, () => Game.Do(h => h.SetOpen(!h.State.Open)), 27);
			_doors.name = "Doors";
			_floor = _kit.Button(bar, "", 290, 12, 230, 72, UiKit.Look.Quiet, () => Game.Look(1 - Game.Building.Floor), 27);
			_floor.name = "Floor";
			_device = _kit.Button(bar, "Tablet", 530, 12, 220, 72, UiKit.Look.Quiet, () => OpenApp(App == null ? Apps.Overview : null), 27);
			_device.name = "Tablet";
			_settings = _kit.Button(bar, "Settings", 760, 12, 210, 72, UiKit.Look.Quiet, () => OpenSettings(!SettingsOpen), 25);
			_settings.name = "Settings";

			Game.Changed += Rebuild;
			Game.Paid += (sum, place) => _floaters.Rise(UiKit.Signed(sum), place, UiKit.Colours.Brand);
			Game.Told += (text, good) => { if (_news.Count < 4) _news.Enqueue((text, good)); };
			Rebuild();
		}

		static RectTransform Anchor(RectTransform card, Vector2 anchor, Vector2 position)
		{
			card.anchorMin = card.anchorMax = card.pivot = anchor;
			card.anchoredPosition = position;
			return card;
		}

		public void OpenApp(string app)
		{
			App = app;
			SettingsOpen = false;
			Rebuild();
		}

		public void OpenSettings(bool open)
		{
			SettingsOpen = open;
			App = null;
			Rebuild();
		}

		/// <summary>What the player should do now; null when everything goes by itself.</summary>
		public static string NextStep(Hotel hotel)
		{
			var s = hotel.State;
			if (s.Rooms.Count == 0) return "Furnish your first rooms: Tablet, Rooms";
			if (hotel.Program == null) return "Choose a plan of Hotel Upwork: Tablet, Plans";
			if (!s.Open) return s.ClosedReason == Hotel.OutOfMoney ? "The money is over. Settings: start again" : "Everything is ready: open the hotel";
			var line = 0;
			foreach (var booking in s.Bookings)
				if (booking.Stage == Stage.Waiting) line++;
			if (hotel.OwnerIsTired && s.Team.Count == 0) return "You are tired. Hire somebody in EduDB: Tablet, Team";
			if (line >= 3 && hotel.Count(RoleIds.Receptionist) == 0) return "Guests wait at the desk: you need a receptionist";
			var dirty = 0;
			foreach (var room in s.Rooms)
				if (room.Cleaning == Cleaning.Dirty) dirty++;
			if (dirty >= 3 && hotel.Count(RoleIds.Housekeeper) == 0) return "Rooms wait to be cleaned: you need a housekeeper";
			return null;
		}

		void Rebuild()
		{
			if (_panel != null) Destroy(_panel.gameObject);
			if (_tablet != null) Destroy(_tablet.Body.gameObject);
			_panel = null;
			_tablet = null;
			UiKit.SetState(_doors, true, Hotel.State.Open ? UiKit.Look.Quiet : UiKit.Look.Accent, Hotel.State.Open ? "Close the hotel" : "Open the hotel");
			UiKit.SetState(_floor, true, UiKit.Look.Quiet, Game.Building.Floor == 0 ? "Go to floor 2" : "Go to floor 1");
			UiKit.SetState(_device, true, UiKit.Look.Quiet, "Tablet");
			UiKit.SetState(_settings, true, UiKit.Look.Quiet, "Settings");
			// The tablet needs the whole screen: nothing of the game looks out from behind it.
			_bar.gameObject.SetActive(App == null);
			foreach (var card in _cards) card.gameObject.SetActive(App == null);
			if (SettingsOpen) Settings();
			if (App != null) ShowTablet();
			ShowNumbers();
		}

		void Settings()
		{
			_panel = Anchor(_kit.Card("Panel", _safe, 0, 0, 640, 560, UiKit.Colours.Cream), new Vector2(0.5f, 0.5f), Vector2.zero);
			_kit.Text(_panel, "Settings", 32, 18, 500, 52, 38, UiKit.Colours.Brand, TextAnchor.MiddleLeft, true, false);
			_kit.Text(_panel, "Language", 32, 90, 300, 44, 28, UiKit.Colours.Ink, TextAnchor.MiddleLeft, true);
			_kit.Button(_panel, "English", 32, 146, 280, 64, Say.Language == Language.English ? UiKit.Look.Primary : UiKit.Look.Quiet, () => Game.ChooseLanguage(Language.English)).name = "English";
			_kit.Button(_panel, "Українська", 328, 146, 280, 64, Say.Language == Language.Ukrainian ? UiKit.Look.Primary : UiKit.Look.Quiet, () => Game.ChooseLanguage(Language.Ukrainian)).name = "Ukrainian";
			_kit.Text(_panel, "Start again", 32, 246, 560, 44, 28, UiKit.Colours.Ink, TextAnchor.MiddleLeft, true);
			_kit.Text(_panel, "A new hotel with an empty building. The one of now is gone for ever.", 32, 290, 576, 64, 22, UiKit.Colours.Muted);
			Button again = null;
			var sure = false;
			again = _kit.Button(_panel, "Start again", 32, 366, 576, 64, UiKit.Look.Quiet, () =>
			{
				if (sure)
				{
					Game.StartAgain();
					OpenSettings(false);
					return;
				}
				sure = true;
				UiKit.SetState(again, true, UiKit.Look.Danger, "Press again to lose this hotel");
			});
			again.name = "Again";
			_kit.Raw(_panel, GameInfo.Name + " " + GameInfo.Version, 32, 446, 576, 30, 20, UiKit.Colours.Muted);
			_kit.Button(_panel, "Close", 32, 484, 576, 56, UiKit.Look.Accent, () => OpenSettings(false)).name = "Close";
		}

		void Update()
		{
			_floaters.Update(App == null && !SettingsOpen ? Seen() : (IReadOnlyList<NameTag>)Array.Empty<NameTag>());
			if (_news.Count > 0 && Time.unscaledTime >= _nextNews)
			{
				var (text, good) = _news.Dequeue();
				_nextNews = Time.unscaledTime + 3f;
				_floaters.Banner(text, good ? UiKit.Colours.Good : UiKit.Colours.Danger);
			}
			if (Time.unscaledTime < _next) return;
			_next = Time.unscaledTime + 0.25f;
			ShowNumbers();
			if (_live != null && _tablet != null) _kit.Crm(true, () => _live());
		}

		readonly List<NameTag> _seen = new List<NameTag>();

		List<NameTag> Seen()
		{
			_seen.Clear();
			foreach (var tag in Game.People.Tags)
				if (tag.Who != null && Game.Building.Sees(tag.Who.position)) _seen.Add(tag);
			return _seen;
		}

		void ShowNumbers()
		{
			var s = Hotel.State;
			UiBuilder.SetText(_cash, UiKit.Money(s.Cash));
			UiBuilder.SetText(_today, Say.It("Income today: {0}", UiKit.Money(s.Today.Income)));
			UiBuilder.SetText(_clock, UiKit.Clock(Hotel.ClockHours));
			UiBuilder.SetText(_date, Hotel.DateNow + ", " + Say.It(s.Open ? "Open" : "Closed"));
			UiBuilder.SetText(_rating, GameTexts.Stars(s.Rating));
			UiBuilder.SetText(_rooms, Say.It("Rooms taken: {0} of {1}", Hotel.Occupied, s.Rooms.Count));
			var step = App == null && !SettingsOpen ? NextStep(Hotel) : null;
			_task.gameObject.SetActive(step != null);
			if (step != null) UiBuilder.SetText(_taskText, Say.It(step));
			_tablet?.ShowTime(Hotel.ClockHours);
		}
	}
}
