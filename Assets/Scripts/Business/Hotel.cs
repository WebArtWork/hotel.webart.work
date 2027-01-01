using System;
using System.Collections.Generic;
using ITKamianets.Engine.Business;
using ITKamianets.Engine.Service;

namespace WebArtWork.Hotel
{
	/// <summary>What happens while somebody watches. Nobody listens while time away is calculated.</summary>
	public interface IHotelListener
	{
		void Booked(Booking booking);
		void Came(Booking booking);
		void CheckedIn(Booking booking);
		void Left(Booking booking);
		/// <summary>Waited too long, or the room was sold twice.</summary>
		void TurnedAway(Booking booking);
		void Cleaned(Room room);
		void Broke(Room room);
		void Repaired(Room room);
		void Reviewed(Review review);
		void DayEnded(Ledger day);
		void ClosedByGame(string reason);
	}

	/// <summary>
	/// The rules of the hotel, with no Unity in them. It never closes: a day goes from 7:00 to 7:00 with three shifts, and one night of a
	/// guest lies inside one day. The result never depends on how time was cut into pieces, and nothing is random: what looks random is
	/// worked out from the seed and the number of a request, a day or a room.
	/// </summary>
	public sealed partial class Hotel
	{
		/// <summary>A tick is two minutes in the hotel and one second for the player: a day takes twelve minutes.</summary>
		public static readonly BusinessClock Clock = new BusinessClock(7, 24, 0, 3, 30);
		// These need the clock, so they stand under it: the order between the files of a class is not defined.
		static readonly int BreakfastTick = (int)Clock.TickOn(1, 8.5);
		/// <summary>Rooms of people who stay are cleaned between 10:00 and 17:00.</summary>
		static readonly int ServiceFrom = (int)Clock.TickOn(1, 10), ServiceTo = (int)Clock.TickOn(1, 17);
		const int DaysKept = 60;
		const double Overdraft = -30000;

		public HotelState State { get; }

		public Hotel(HotelState state)
		{
			State = state ?? throw new ArgumentNullException(nameof(state));
			SeeWhoIsHere();
		}

		// ---- Reading ----

		public long Day => Clock.DayAt(State.Tick);
		public double ClockHours => Clock.HoursAt(State.Tick);
		int TickOfDay => Clock.TickOfDay(State.Tick);
		public int Shift => Clock.ShiftAt(State.Tick);
		public static int Ticks(double minutes) => (int)Math.Round(minutes * Clock.HourTicks / 60);

		public DateTime DateOn(long day) => BusinessCalendar.DateOf(State.StartDate, day);
		public string Written(long day) => BusinessCalendar.Written(DateOn(day));
		/// <summary>The date on the wall: after midnight it is already the next one, while the day of the hotel goes on until 7:00.</summary>
		public string DateNow => Written(ClockHours < Clock.OpeningHour ? Day + 1 : Day);
		public int WeekdayOf(long day) => BusinessCalendar.WeekdayOf(State.StartDate, day);

		double Luck(long number, ulong kind) => Chance.Of(number + State.Seed * 100003, kind);

		public Room RoomOf(int number)
		{
			var rooms = State.Rooms;
			for (var i = 0; i < rooms.Count; i++)
				if (rooms[i].Number == number) return rooms[i];
			return null;
		}

		public Booking Find(long id)
		{
			var all = State.Bookings;
			for (var i = 0; i < all.Count; i++)
				if (all[i].Id == id) return all[i];
			return null;
		}

		/// <summary>Who lives in the room now; null when nobody does.</summary>
		public Booking GuestIn(int number)
		{
			foreach (var booking in State.Bookings)
				if (booking.Room == number && (booking.Stage == Stage.Staying || booking.Stage == Stage.Leaving)) return booking;
			return null;
		}

		/// <summary>Who has the room in the night of a day.</summary>
		public Booking HolderOf(int number, long day)
		{
			foreach (var booking in State.Bookings)
				if (booking.Room == number && booking.Holds && booking.From <= day && day < booking.To) return booking;
			return null;
		}

		public bool IsReady(Room room) => room.Cleaning == Cleaning.Ready && room.Broken == null && GuestIn(room.Number) == null;

		public int Occupied
		{
			get
			{
				var count = 0;
				foreach (var room in State.Rooms)
					if (GuestIn(room.Number) != null) count++;
				return count;
			}
		}

		// ---- Decisions ----

		public string WhyNotFurnish(int number)
		{
			if (RoomOf(number) != null) return "Ready";
			var plan = Program;
			if (plan != null && State.Rooms.Count >= plan.Rooms) return "Your plan has no place for more rooms";
			return State.Cash < Catalog.KindOf(number).Furnish ? "Not enough money" : null;
		}

		public string Furnish(int number)
		{
			var problem = WhyNotFurnish(number);
			if (problem != null) return problem;
			State.Cash -= Catalog.KindOf(number).Furnish;
			State.Rooms.Add(new Room { Number = number });
			State.Rooms.Sort((a, b) => a.Number.CompareTo(b.Number));
			return null;
		}

		public string DesignOf(int floor) => floor == 0 ? State.Floor1Design : State.Floor2Design;

		/// <summary>Builds a floor like a project of VRoom; null brings the walls of the hotel back.</summary>
		public string SetDesign(int floor, string design)
		{
			if (floor == 0) State.Floor1Design = design;
			else State.Floor2Design = design;
			return null;
		}

		public string WhyNotOpen => State.Rooms.Count == 0 ? "Furnish the first room" : State.Cash < 0 ? "Not enough money" : null;

		public string SetOpen(bool open)
		{
			if (open && WhyNotOpen is string problem) return problem;
			State.Open = open;
			if (open) State.ClosedReason = null;
			return null;
		}

		public void SetPriceLevel(int level) => State.PriceLevel = Math.Max(0, Math.Min(Catalog.PriceFactors.Length - 1, level));

		/// <summary>The price of a night. With analytics it follows the day of the week and the season a little.</summary>
		public double PriceOf(int number, long day)
		{
			var price = Catalog.KindOf(number).Price * Catalog.PriceFactors[State.PriceLevel];
			if (Has(Parts.Analytics)) price *= Math.Max(0.93, Math.Min(1.15, Season(day)));
			return Math.Round(price * Place.Wallet / 10) * 10;
		}

		// ---- Time ----

		public long AdvanceTo(long nowMs, IHotelListener listener = null)
		{
			var ticks = BusinessClock.Passed(ref State.CalculatedToMs, nowMs);
			return State.Open ? Advance(ticks, listener) : 0;
		}

		/// <returns>The ticks that counted: fewer when the hotel closed by itself.</returns>
		public long Advance(long ticks, IHotelListener listener = null)
		{
			var done = 0L;
			for (; done < ticks && State.Open; done++) Step(listener);
			return done;
		}

		void Step(IHotelListener listener)
		{
			var s = State;
			var tick = TickOfDay;
			if (tick % Clock.ShiftTicks == 0) SeeWhoIsHere();
			if (tick == 0) Morning(listener);
			Requests(listener);
			Arrivals(listener);
			if (tick == BreakfastTick) Breakfast();
			Departures();
			Desk(listener);
			Housekeeping(listener);
			Repairs(listener);
			if (Clock.Closes(s.Tick)) EndDay(listener);
			s.Tick++;
		}

		void Morning(IHotelListener listener)
		{
			ProgramMorning();
			State.OwnerTicks = 0;
			// Whoever did not come by the morning after does not come.
			foreach (var booking in State.Bookings)
				if (booking.Stage == Stage.Booked && booking.From < Day) booking.Stage = Stage.NoShow;
			Breakdowns(listener);
		}

		void EndDay(IHotelListener listener)
		{
			var s = State;
			var day = s.Today;
			day.Day = Day;
			day.Rooms = s.Rooms.Count;
			day.Occupied = Occupied;
			var people = 0;
			var cut = PowerCutOn(Day);
			foreach (var booking in s.Bookings)
			{
				if (booking.Stage != Stage.Staying) continue;
				people += booking.People;
				var room = RoomOf(booking.Room);
				if (room.Broken != null || booking.From < Day && room.ServedDay != Day || cut && !Owns(EquipmentIds.Generator)) booking.BadNights++;
			}
			day.Rent = Place.Rent;
			day.Utilities = Catalog.UtilitiesEmpty + Catalog.UtilitiesRoom * day.Occupied + (cut && Owns(EquipmentIds.Generator) ? Fuel : 0);
			day.Laundry += Catalog.LaundryNight * day.Occupied * LaundryPart;
			day.Software = (Program?.MonthFee ?? 0) / 30.0;
			// The guide walks with guests in the morning, unless somebody has done it by hand today.
			if (Count(RoleIds.Guide) > 0 && s.WalkDay != Day)
			{
				day.Walks += WalkMoney;
				s.Cash += WalkMoney;
			}
			if (BooksAreKept)
			{
				day.Utilities *= 1 - BookSaving;
				day.Laundry *= 1 - BookSaving;
				// Food was paid when breakfast was served: the account gets the saving back.
				s.Cash += day.Food * BookSaving;
				day.Food *= 1 - BookSaving;
			}
			var wages = 0.0;
			foreach (var employee in s.Team)
				for (var shift = 0; shift < Clock.Shifts; shift++)
					if (WeekPlan.Works(employee.Week, WeekPlan.Slot(WeekdayOf(Day), shift, Clock.Shifts))) wages += employee.Wage;
			day.Wages = wages * (1 + Taxes2026.WageSocial);
			var year = DateOn(Day).Year;
			if (s.Year != year) (s.Year, s.YearSales) = (year, 0);
			s.YearSales += day.Income;
			day.Taxes = TaxOf(day.Income) + people * Catalog.TouristTax;
			// The fee of the program was paid for a month ahead, the rest of the costs leaves the account now.
			s.Cash -= day.Rent + day.Utilities + day.Laundry + day.Wages + day.Taxes;
			Forget();
			day.Round();
			s.Days.Add(day);
			if (s.Days.Count > DaysKept) s.Days.RemoveAt(0);
			s.Total.Add(day);
			s.Today = new Ledger();
			listener?.DayEnded(day);
			if (s.Cash >= Overdraft) return;
			s.Open = false;
			s.ClosedReason = OutOfMoney;
			listener?.ClosedByGame(OutOfMoney);
		}

		public const string OutOfMoney = "out-of-money";

		/// <summary>The accountant saves this part of light, water, linen and food.</summary>
		public const double BookSaving = 0.15;
		/// <summary>Two of five guests like to walk, and pay this each.</summary>
		const double WalkPrice = 250, WalkShare = 0.4;

		public double WalkMoney => Math.Round(PeopleInRooms * WalkShare) * WalkPrice;
		bool BooksAreKept => Count(RoleIds.Accountant) > 0 || State.BooksDay == Day;

		/// <summary>The sole trader pays group 2 while sales and people allow it, then group 3.</summary>
		public int TaxGroup => State.YearSales > Taxes2026.Group2Limit || State.Team.Count > Taxes2026.Group2People ? 3 : 2;

		double LaundryPart => Owns(EquipmentIds.Washer) ? 0.5 : 1;
		double FoodPrice => Catalog.BreakfastFood * (Owns(EquipmentIds.Kitchen) ? 0.8 : 1);

		double TaxOf(double income)
		{
			var month = TaxGroup == 2 ? Taxes2026.Group2Tax + Taxes2026.Group2Levy : 0;
			return (month + Taxes2026.OwnerSocial) / 30 + (TaxGroup == 3 ? income * (Taxes2026.Group3Tax + Taxes2026.Group3Levy) : 0);
		}

		/// <summary>Bookings that are over leave the save after some days.</summary>
		void Forget() => State.Bookings.RemoveAll(b => !b.Holds && b.To + 3 < Day);
	}
}
