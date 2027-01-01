using System;
using System.Collections.Generic;
using ITKamianets.Engine.Input;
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

		UiKit _kit;
		Floaters _floaters;
		RectTransform _safe, _panel, _task, _bar;
		readonly RectTransform[] _cards = new RectTransform[3];
		Text _cash, _today, _clock, _date, _rating, _rooms, _taskText;
		Button _floor;
		RectTransform _closed;
		readonly Dictionary<Section, Button> _nav = new Dictionary<Section, Button>();
		Button _work, _device;
		Tablet _tablet;
		float _next;
		readonly Queue<(string Text, bool Good)> _news = new Queue<(string, bool)>();
		float _nextNews;

		Hotel Hotel => Game.Hotel;

		void Start()
		{
			// Night blue and gold: the colours of the icon.
			(UiKit.Colours.Brand, UiKit.Colours.BrandDark, UiKit.Colours.Amber) = (CrmTheme.Hex(0x24344D), CrmTheme.Hex(0x182438), CrmTheme.Hex(0xE3A83B));
			_kit = new UiKit { Program = () => Apps.ProgramOf(App ?? PanelApp) };
			AddIcons();
			UiBuilder.EnsureEventSystem(transform);
			var canvas = UiBuilder.CreateCanvas(transform, "Screens");
			// One unit is always 1/1080 of the height: a wide phone gets more room, not smaller text.
			canvas.GetComponent<CanvasScaler>().matchWidthOrHeight = 1f;
			var pad = UiBuilder.Box("CameraPad", canvas.transform, Vector2.zero, Vector2.one, Color.clear).AddComponent<CameraPad>();
			pad.Camera = Overhead;
			pad.Lens = Lens;
			_pad = pad;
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
			var bar = _bar = Anchor(_kit.Card("Places", _safe, 0, 0, 1138, 96, UiKit.Colours.Cream), new Vector2(0.5f, 0f), new Vector2(0f, 20f));
			Button Place(int index, string text, string name, UiKit.Look look, Action press)
			{
				var button = _kit.Button(bar, text, 10 + index * 188, 12, 178, 72, look, press, 27);
				button.name = name;
				return button;
			}
			_work = Place(0, "Work", "Work", UiKit.Look.Quiet, () => OpenWork(!WorkOpen));
			_nav[Section.Team] = Place(1, "Team", "Team", UiKit.Look.Quiet, () => OpenSection(Section == Section.Team ? Section.None : Section.Team));
			_nav[Section.Crm] = Place(2, "CRM", "CRM", UiKit.Look.Quiet, () => OpenSection(Section == Section.Crm ? Section.None : Section.Crm));
			_nav[Section.Interior] = Place(3, "Interior", "Interior", UiKit.Look.Quiet, () => OpenSection(Section == Section.Interior ? Section.None : Section.Interior));
			_device = Place(4, "Tablet", "Tablet", UiKit.Look.Quiet, () => OpenApp(App == null ? Apps.Overview : null));
			_nav[Section.Settings] = Place(5, "Settings", "Settings", UiKit.Look.Quiet, () => OpenSettings(!SettingsOpen));
			_floor = _kit.Button(_safe, "", 24, 144, 250, 66, UiKit.Look.Quiet, () => Game.Look((Game.Building.Floor + 1) % HotelPlan.Floors), 25);
			_floor.name = "Floor";

			BeginPlay(canvas.transform);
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
			Section = Section.None;
			WorkOpen = false;
			_summary = null;
			if (Game.Play.Playing) Game.Play.OnDevice = app != null;
			Rebuild();
		}

		/// <summary>What the player should do now; null when everything goes by itself.</summary>
		public static string NextStep(Hotel hotel)
		{
			var s = hotel.State;
			if (s.Rooms.Count == 0) return "Furnish your first rooms: Tablet, Rooms";
			if (hotel.Program == null) return "Choose a plan of Hotel Upwork: CRM";
			if (!s.Open) return s.ClosedReason == Hotel.OutOfMoney ? "The money is over. Settings: start over" : "Everything is ready: open the hotel";
			var line = 0;
			foreach (var booking in s.Bookings)
				if (booking.Stage == Stage.Waiting) line++;
			if (hotel.OwnerIsTired && s.Team.Count == 0) return "You are tired. Hire somebody: Team";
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
			if (_phone != null) Destroy(_phone.Body.gameObject);
			if (_closed != null) Destroy(_closed.gameObject);
			_closed = null;
			_panel = null;
			_update = null;
			_tablet = null;
			_phone = null;
			_live = null;
			var playing = Game.Play.Playing;
			_pad.gameObject.SetActive(!playing);
			UiKit.SetState(_floor, true, UiKit.Look.Quiet, Say.It("Go to floor {0}", (Game.Building.Floor + 1) % HotelPlan.Floors + 1));
			_floor.gameObject.SetActive(App == null && !playing);
			UiKit.SetState(_device, true, UiKit.Look.Quiet, "Tablet");
			UiKit.SetState(_work, true, WorkOpen ? UiKit.Look.Primary : UiKit.Look.Quiet, "Work");
			foreach (var pair in _nav) UiKit.SetState(pair.Value, true, pair.Key == Section ? UiKit.Look.Primary : UiKit.Look.Quiet, pair.Key == Section.Crm ? "CRM" : pair.Key.ToString());
			// The tablet needs the whole screen: nothing of the game looks out from behind it.
			_bar.gameObject.SetActive(App == null && !playing);
			foreach (var card in _cards) card.gameObject.SetActive(App == null);
			if (Section != Section.None) Panel();
			if (WorkOpen) WorkList();
			if (_summary != null) Summary();
			if (App != null && playing && !RoleDevices.HasTablet(Game.Play.RoleId)) ShowPhone();
			else if (App != null) ShowTablet();
			// A closed hotel says so, with the one button that matters.
			if (!Hotel.State.Open && Section == Section.None && App == null && !playing && !WorkOpen && _summary == null && Hotel.Program != null && Hotel.WhyNotOpen == null)
			{
				_closed = Anchor(_kit.Card("ClosedHotel", _safe, 0, 0, 560, 156, UiKit.Colours.Cream), new Vector2(0.5f, 0f), new Vector2(0f, 136f));
				_kit.Text(_closed, "The hotel is closed", 20, 10, 520, 48, 32, UiKit.Colours.Brand, TextAnchor.MiddleCenter, true, false);
				var open = _kit.Button(_closed, "Open the hotel", 130, 70, 300, 70, UiKit.Look.Accent, () => Game.Do(h => h.SetOpen(true)), 28);
				open.name = "OpenDoors";
			}
			ShowNumbers();
		}

		void Update()
		{
			var input = EngineInput.Default;
			if (input.UI.Pause.WasPressedThisFrame())
			{
				if (App != null) OpenApp(null);
				else if (Game.Play.Playing) Game.Play.Paused = !Game.Play.Paused;
				else if (WorkOpen || _summary != null) OpenWork(false);
				else OpenSection(Section == Section.None ? Section.Settings : Section.None);
			}
			if (Game.Play.Playing && App == null && input.Player.ToggleView.WasPressedThisFrame()) TakeDevice();
			_play.Update();
			_floaters.Update(App == null && Section == Section.None && !WorkOpen && _summary == null ? Seen() : (IReadOnlyList<NameTag>)Array.Empty<NameTag>());
			if (_news.Count > 0 && Time.unscaledTime >= _nextNews)
			{
				var (text, good) = _news.Dequeue();
				_nextNews = Time.unscaledTime + 3f;
				_floaters.Banner(text, good ? UiKit.Colours.Good : UiKit.Colours.Danger);
			}
			if (Time.unscaledTime < _next) return;
			_next = Time.unscaledTime + 0.25f;
			ShowNumbers();
			ShowUpdate();
			if (_live != null && (_tablet != null || _phone != null || _panel != null)) _kit.Crm(true, () => _live());
		}

		readonly List<NameTag> _seen = new List<NameTag>();

		List<NameTag> Seen()
		{
			_seen.Clear();
			foreach (var tag in Game.People.Tags)
				if (tag.Who != null && Game.Building.Sees(tag.Who.position) && (!Game.Play.Playing || IsNear(tag.Who.position))) _seen.Add(tag);
			return _seen;
		}

		/// <summary>In first person only the names of people in front of the player are read, not those behind walls and floors.</summary>
		bool IsNear(Vector3 who)
		{
			var away = who - Game.Play.Motor.transform.position;
			return Mathf.Abs(away.y) < 1f && away.magnitude < 5f && Vector3.Dot(away, Lens.transform.forward) > 0f;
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
			var step = App == null && Section == Section.None && !WorkOpen && _summary == null && !Game.Play.Playing ? NextStep(Hotel) : null;
			_task.gameObject.SetActive(step != null);
			if (step != null) UiBuilder.SetText(_taskText, Say.It(step));
			_tablet?.ShowTime(Hotel.ClockHours);
			_phone?.ShowTime(Hotel.ClockHours);
		}
	}
}
