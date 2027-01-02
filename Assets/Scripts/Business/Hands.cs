using System;
using System.Collections.Generic;
using ITKamianets.Engine.Service;
using ITKamianets.Engine.Work;

namespace WebArtWork.Hotel
{
	/// <summary>What can be learned in the hotel. Ids go into the save: never rename one.</summary>
	public static class Skills
	{
		public static readonly Skill CheckIn = Of("check-in", "Check-in"), CheckOut = Of("check-out", "Check-out"), Call = Of("call", "Phone bookings"), Clean = Of("clean", "Cleaning a room"), Tidy = Of("tidy", "Details of a room"),
			Breakfast = Of("breakfast", "Breakfast dishes"), Request = Of("request", "Requests from the website"), Answer = Of("answer", "Answers to reviews"), Repair = Of("repair", "Repairs"), Inspect = Of("inspect", "Checking a room"),
			Walk = Of("walk", "Walks with guests"), Books = Of("books", "Money of the day"), Post = Of("post", "Posts about the hotel");

		public static readonly IReadOnlyList<Skill> All = new[] { CheckIn, CheckOut, Call, Clean, Tidy, Breakfast, Request, Answer, Repair, Inspect, Walk, Books, Post };

		static Skill Of(string id, string name) => new Skill { Id = id, Name = name, Needed = 4 };
	}

	/// <summary>Somebody who asks for a room, by phone or on the website, while the player answers.</summary>
	public sealed class Request
	{
		public long Number;
		public string Channel, Name;
		public long From;
		public int Nights, People;
		/// <summary>A room that fits; 0 when none is free.</summary>
		public int Room;
		/// <summary>The price for all nights that the guest was told; 0 before anybody said one.</summary>
		public double Quote;
	}

	/// <summary>
	/// Work that the player does in first person. It is a pair of hands more: the team and the owner go on by their own rules, and only
	/// the guest, the room or the repair in the hands of the player waits for them. What is in the hands is not in the save: when the
	/// game closes in the middle, the ordinary rules take it over. Random numbers 160 to 179 belong to this file.
	/// </summary>
	public sealed partial class Hotel
	{
		/// <summary>Requests that the player can answer in one day, and the breakfasts that can stand ready.</summary>
		public const int RequestsByHand = 4, MostPortions = 24;
		public const int PortionsOfADish = 6;
		/// <summary>Below this the work has to be done again.</summary>
		public const double GoodEnough = 0.5;
		/// <summary>So long a checked room does not break.</summary>
		const int CheckedDays = 7;
		/// <summary>Requests by hand have their own numbers, so the others stay the same.</summary>
		const long HandNumbers = 500_000_000;

		long _myGuest;
		int _myRoom, _myRepair;

		// ---- The desk ----

		/// <summary>The guest whom the player serves. Somebody who is served does not lose patience.</summary>
		public Booking MyGuest
		{
			get
			{
				var booking = _myGuest == 0 ? null : Find(_myGuest);
				return booking != null && (booking.Stage == Stage.Waiting || booking.Stage == Stage.Leaving) ? booking : null;
			}
		}

		/// <summary>Takes the next guest of the line; null when nobody is there who can be served.</summary>
		public Booking TakeGuest()
		{
			if (MyGuest is Booking mine) return mine;
			_myGuest = 0;
			var next = NextAtDesk();
			if (next == null) return null;
			_myGuest = next.Id;
			if (State.AtDesk == next.Id) State.AtDesk = 0;
			next.Waited = Math.Min(1, (State.Tick - next.Since) / (double)Math.Max(1, next.Patience));
			next.Since = State.Tick;
			return next;
		}

		public void LeaveGuest()
		{
			if (MyGuest is Booking booking) booking.Since = State.Tick;
			_myGuest = 0;
		}

		/// <summary>The guest has the key, or has given it back.</summary>
		public bool FinishGuest(double quality, IHotelListener listener)
		{
			var booking = MyGuest;
			_myGuest = 0;
			if (booking == null) return false;
			if (booking.Stage == Stage.Leaving)
			{
				CheckOut(booking, listener);
				return true;
			}
			// The desk of the team may have given the room away in the meantime: the guest waits for another one.
			if (booking.Stage == Stage.Waiting && !CanMoveIn(booking)) return false;
			var waited = booking.Waited;
			CheckIn(booking, listener);
			booking.Waited = Math.Min(1, waited + (1 - quality) * 0.6);
			booking.StaffId = null;
			return true;
		}

		// ---- Requests ----

		int RequestsToday => State.HandDay == Day ? State.HandToday : 0;
		public int RequestsLeft => State.Rooms.Count == 0 ? 0 : RequestsByHand - RequestsToday;

		public Request NextRequest(string channel)
		{
			if (RequestsLeft <= 0) return null;
			var number = HandNumbers + State.HandRequests;
			var people = Luck(number, 160) < 0.25 ? 1 : Luck(number, 160) < 0.85 ? 2 : 3;
			var request = new Request
			{
				Number = number, Channel = channel, People = people, Nights = 1 + (int)(Luck(number, 161) * 3), From = Day + 1 + (int)(Luck(number, 162) * 6),
				Name = Catalog.GuestNames[(int)(Luck(number, 163) * Catalog.GuestNames.Length)],
			};
			// When the first dates are full they ask for other ones.
			for (var i = 0; i < 4 && request.Room == 0; i++)
			{
				if (i > 0) request.From = Math.Min(Day + CalendarDays - 4, request.From + 1);
				request.Room = FreeRoom(number, request.From, request.Nights, people, true);
			}
			return request;
		}

		/// <summary>A good answer brings the booking; after a bad one they look for another hotel.</summary>
		public Booking FinishRequest(Request request, double quality, IHotelListener listener)
		{
			State.HandRequests++;
			State.HandToday = RequestsToday + 1;
			State.HandDay = Day;
			if (request.Room == 0 || request.From < Day || quality < GoodEnough || !IsFree(request.Room, request.From, request.Nights)) return null;
			return Book(request.Number, request.Channel, request.Name, request.Room, request.From, request.Nights, request.People, listener, request.Quote);
		}

		/// <summary>The oldest complaint that nobody has answered.</summary>
		public Review ReviewToAnswer => State.Reviews.Latest.Find(review => !review.Good && !review.Answered);

		public void FinishAnswer(Review review, double quality)
		{
			review.Answered = true;
			State.Rating = Math.Max(1, Math.Min(5, State.Rating + (quality >= GoodEnough ? 0.02 : -0.01)));
		}

		// ---- Rooms ----

		public int MyRoom => _myRoom;
		/// <summary>The player cleans this room now, or looks after its details.</summary>
		public Room TakeDirtyRoom()
		{
			LeaveRoom();
			var room = NextToClean();
			// A colleague finishes what they have begun.
			if (room != null && room.Cleaning == Cleaning.InWork && Here(RoleIds.Housekeeper) > 0)
			{
				_myRoom = room.Number;
				room = NextToClean();
			}
			_myRoom = room?.Number ?? 0;
			if (room == null) return null;
			if (room.Cleaning == Cleaning.Ready) room.WorkLeft = Ticks(ServiceMinutes);
			room.Cleaning = Cleaning.InWork;
			return room;
		}

		/// <summary>A clean and free room where small things can still be made better.</summary>
		public Room TakeCleanRoom()
		{
			LeaveRoom();
			foreach (var room in State.Rooms)
			{
				if (room.Care || !IsReady(room)) continue;
				_myRoom = room.Number;
				return room;
			}
			return null;
		}

		/// <summary>Whoever works here goes on with a room that was begun.</summary>
		public void LeaveRoom() => _myRoom = 0;

		/// <returns>False when it has to be done again.</returns>
		public bool FinishRoom(double quality, IHotelListener listener)
		{
			var room = RoomOf(_myRoom);
			_myRoom = 0;
			if (room == null) return false;
			if (quality < GoodEnough) return false;
			if (room.Cleaning != Cleaning.Ready) Clean(room, listener);
			if (GuestIn(room.Number) == null) room.Care |= quality >= 0.8;
			return true;
		}

		// ---- Breakfast ----

		/// <summary>So many people can have breakfast in the morning.</summary>
		public int PeopleInRooms
		{
			get
			{
				var people = 0;
				foreach (var booking in State.Bookings)
					if (booking.Stage == Stage.Staying) people += booking.People;
				return people;
			}
		}

		public int FinishBreakfast(double quality)
		{
			var made = Math.Min(MostPortions - State.Portions, quality >= GoodEnough ? PortionsOfADish : PortionsOfADish / 2);
			State.Portions += made;
			return made;
		}

		// ---- Repairs ----

		public Room TakeBrokenRoom()
		{
			_myRepair = 0;
			var room = State.Rooms.Find(r => r.Broken != null);
			if (room != null) _myRepair = room.Number;
			return room;
		}

		public void LeaveRepair() => _myRepair = 0;

		public bool FinishRepair(double quality, IHotelListener listener)
		{
			var room = RoomOf(_myRepair);
			_myRepair = 0;
			if (room?.Broken == null || quality < GoodEnough) return false;
			Repaired(room, listener);
			return true;
		}

		/// <summary>A room nobody has looked at for a week.</summary>
		public Room RoomToCheck => State.Rooms.Find(room => room.Broken == null && !WasChecked(room) && GuestIn(room.Number) == null);

		bool WasChecked(Room room) => room.CheckedDay > 0 && Day < room.CheckedDay + CheckedDays;

		/// <returns>False when the inspection was poor, or something broke in the room while it was looked at.</returns>
		public bool FinishCheck(Room room, double quality)
		{
			if (room.Broken != null || quality < GoodEnough) return false;
			room.CheckedDay = Day;
			return true;
		}

		// ---- Walks, books and posts: once a day each ----

		public bool CanWalk => State.WalkDay != Day && PeopleInRooms > 0;
		public bool CanKeepBooks => State.BooksDay != Day && State.Days.Count > 0;
		public bool CanPost => State.PostDay != Day;

		/// <returns>What the guests paid; 0 when the walk went badly.</returns>
		public double FinishWalk(double quality)
		{
			if (!CanWalk || quality < GoodEnough) return 0;
			var money = WalkMoney;
			State.WalkDay = Day;
			State.Cash += money;
			State.Today.Walks += money;
			return money;
		}

		public void FinishBooks(double quality)
		{
			if (quality >= GoodEnough) State.BooksDay = Day;
		}

		public void FinishPost(double quality)
		{
			if (quality >= GoodEnough) State.PostDay = Day;
		}

		// ---- Learning ----

		public int Learned(Skill skill) => State.Learned.TryGetValue(skill.Id, out var count) ? count : 0;

		/// <returns>True when nobody has to help with it from now on.</returns>
		public bool Learn(Skill skill, double quality)
		{
			var before = Learned(skill);
			if (quality < 0.7 || before >= skill.Needed) return false;
			State.Learned[skill.Id] = before + 1;
			return before + 1 == skill.Needed;
		}

		/// <summary>The player goes away: everything in their hands is for the others again.</summary>
		public void HandsOff()
		{
			LeaveGuest();
			LeaveRoom();
			LeaveRepair();
		}
	}
}
