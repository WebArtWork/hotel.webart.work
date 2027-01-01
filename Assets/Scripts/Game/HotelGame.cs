using System;
using ITKamianets.Engine.Business;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.People;
using ITKamianets.Engine.Service;
using ITKamianets.Engine.Street;
using ITKamianets.Engine.Update;
using UnityEngine;

namespace WebArtWork.Hotel
{
	/// <summary>
	/// The root: owns the hotel, moves it with real time, saves it and tells the views. The clock on the wall decides how much time
	/// passed, never the frame, so a sleeping phone and a closed game are the same thing.
	/// </summary>
	public sealed class HotelGame : MonoBehaviour, IHotelListener
	{
		/// <summary>A longer gap was not watched: it is calculated at once.</summary>
		const long AwayMs = 60_000;
		const float SaveSeconds = 15f;

		public DayLight DayLight;
		public WeatherView Weather;
		public AutoUpdater Updater;
		public HotelSounds Sounds;
		public PersonView PersonPrefab;
		public Material Basis;
		public HotelBuilding Building;
		public RolePlay Play;
		public Light[] Lamps = new Light[0];

		/// <summary>Set before the scene loads to keep tests away from the save of the player.</summary>
		public static string SaveDirectory;
		/// <summary>Real time in UTC milliseconds. Tests replace it to travel in time.</summary>
		public static Func<long> Now = () => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

		public Hotel Hotel { get; private set; }
		public PeopleView People { get; private set; }
		public HotelDesigns Designs { get; private set; }

		/// <summary>Something was decided: the screens draw themselves again.</summary>
		public event Action Changed;
		/// <summary>A sentence for the player, and whether it is good news.</summary>
		public event Action<string, bool> Told;
		public event Action<double, Vector3> Paid;

		HotelSave _save;
		float _nextSave;
		long _weatherOf = -1;

		void Awake()
		{
			Application.targetFrameRate = 60;
			Say.Load();
			_save = new HotelSave(SaveDirectory);
			var state = _save.LoadOrNew();
			if (state.StartDate == 0)
			{
				state.StartDate = BusinessCalendar.NumberOf(DateTime.Today);
				state.Seed = Now() % 100000;
			}
			Hotel = new Hotel(state);
			People = new GameObject("People").AddComponent<PeopleView>();
			People.Begin(this);
			Designs = gameObject.AddComponent<HotelDesigns>();
			Designs.Begin(this);
			Designs.Changed += () => Changed?.Invoke();
			DayLight.Use(Lamps);
			Building.Look(0);
		}

		void Start()
		{
			Updater.Repo = GameInfo.Repo;
			if (!Application.isEditor) Updater.Check();
		}

		void Update()
		{
			var now = Now();
			var before = Hotel.State.CalculatedToMs;
			var away = before > 0 && now - before > AwayMs;
			var passed = Hotel.AdvanceTo(now, away ? null : this);
			if (away)
			{
				People.Clear();
				if (passed > 0) Told?.Invoke(Say.It("While you were away: {0}", GameTexts.Time(passed / (double)Hotel.Clock.DayTicks)), true);
				Changed?.Invoke();
			}
			ShowSky();
			DayLight.Show(Hotel.ClockHours);
			Building.Show(Hotel);
			Designs.Show();
			People.Show();
			if (Time.unscaledTime >= _nextSave) Save();
		}

		/// <summary>The sky is only a picture: it follows from the day, and nothing in the rules asks for it.</summary>
		void ShowSky()
		{
			var day = Hotel.Day;
			if (_weatherOf == day) return;
			_weatherOf = day;
			var month = Hotel.DateOn(day).Month;
			var winter = month == 12 || month <= 2;
			var luck = Chance.Of(day + Hotel.State.Seed, 200);
			var fall = luck < 0.22 ? winter ? Fall.Snow : Fall.Rain : Fall.Nothing;
			Weather.Show(fall, fall == Fall.Snow);
			DayLight.Clouds = fall != Fall.Nothing ? 1f : luck < 0.45 ? 0.5f : 0f;
		}

		void OnApplicationPause(bool paused)
		{
			if (paused) Save();
		}

		void OnApplicationQuit()
		{
			Play.End();
			Save();
		}

		public void Save()
		{
			_nextSave = Time.unscaledTime + SaveSeconds;
			_save?.Write(Hotel.State);
		}

		// ---- What the player decides ----

		/// <summary>Does something with the hotel. A text is the reason why it was not done.</summary>
		public bool Do(Func<Hotel, string> decision)
		{
			var problem = decision(Hotel);
			if (problem != null) Told?.Invoke(Say.It(problem), false);
			Sounds.Play(problem == null ? HotelSound.Click : HotelSound.No);
			Save();
			Changed?.Invoke();
			return problem == null;
		}

		public void Look(int floor)
		{
			Building.Look(floor);
			Changed?.Invoke();
		}

		/// <summary>The player begins to work in a role. A new shift ends the one before.</summary>
		public void Work(string roleId)
		{
			Play.Begin(roleId);
			Changed?.Invoke();
		}

		public void FinishWork()
		{
			Play.End();
			Save();
			Changed?.Invoke();
		}

		public void ChooseLanguage(Language language)
		{
			Say.Choose(language);
			Changed?.Invoke();
		}

		public void StartAgain()
		{
			Play.End();
			Hotel = new Hotel(new HotelState { StartDate = BusinessCalendar.NumberOf(DateTime.Today), Seed = Now() % 100000 });
			People.Clear();
			Save();
			Changed?.Invoke();
		}

		// ---- What happens ----

		void IHotelListener.Booked(Booking booking) { }
		void IHotelListener.Came(Booking booking) => Sounds.Play(HotelSound.DoorBell);
		void IHotelListener.CheckedIn(Booking booking)
		{
			Sounds.Play(HotelSound.Coin);
			Paid?.Invoke(booking.Price, HotelPlan.DeskAt + Vector3.up * 1.6f);
		}
		void IHotelListener.Left(Booking booking) { }
		void IHotelListener.TurnedAway(Booking booking) => Told?.Invoke(Say.It("{0} waited too long and went away", Say.It(booking.Name)), false);
		void IHotelListener.Cleaned(Room room) { }
		void IHotelListener.Broke(Room room) => Told?.Invoke(Say.It("Room {0}: {1}", room.Number, Say.It(GameTexts.Broken(room.Broken))), false);
		void IHotelListener.Repaired(Room room) => Told?.Invoke(Say.It("Room {0} works again", room.Number), true);
		void IHotelListener.Reviewed(Review review) { }
		void IHotelListener.DayEnded(Ledger day)
		{
			Sounds.Play(HotelSound.DayEnd);
			Told?.Invoke(Say.It("Day finished: {0}", ITKamianets.Engine.SimUi.UiKit.Signed(day.Profit)), day.Profit >= 0);
			Changed?.Invoke();
		}

		void IHotelListener.ClosedByGame(string reason)
		{
			Told?.Invoke(Say.It("The money is over: the hotel is closed"), false);
			Changed?.Invoke();
		}
	}
}
