using System;
using System.Collections.Generic;
using ITKamianets.Engine.Business;
using ITKamianets.Engine.Service;
using ITKamianets.Engine.Team;

namespace WebArtWork.Hotel
{
	/// <summary>
	/// What the team does: the desk, cleaning and repairs. Where nobody of the role is at work the owner does it, one thing at a time and
	/// more slowly. Random numbers 140 to 159 belong to this file.
	/// </summary>
	public sealed partial class Hotel
	{
		/// <summary>Minutes of an average person. Cleaning: see the sources in README.md.</summary>
		const double CheckInMinutes = 8, CheckOutMinutes = 5, CleanMinutes = 35, ServiceMinutes = 20, RepairMinutes = 60;
		const double OwnerWorks = 0.7, OwnerAtNight = 0.25;
		/// <summary>The owner also calls, buys and counts. For the desk and the rooms so many hours of a day are left.</summary>
		public const double OwnerHours = 5;
		/// <summary>Without a board the housekeeper asks which room is next.</summary>
		const double AskMinutes = 15;
		const double BreakChance = 0.014;
		/// <summary>So long a master from outside needs to come.</summary>
		const int MasterTicks = 8 * 30;
		readonly List<Employee> _here = new List<Employee>();
		/// <summary>The owner has two hands: what is left of them in this tick.</summary>
		double _owner;

		void SeeWhoIsHere()
		{
			_here.Clear();
			var slot = WeekPlan.Slot(WeekdayOf(Day), Shift, Clock.Shifts);
			foreach (var employee in State.Team)
				if (employee.HiredDay <= Day && WeekPlan.Works(employee.Week, slot)) _here.Add(employee);
		}

		public IReadOnlyList<Employee> PeopleHere => _here;

		public int Here(string roleId)
		{
			var count = 0;
			for (var i = 0; i < _here.Count; i++)
				if (_here[i].RoleId == roleId) count++;
			return count;
		}

		public int Count(string roleId)
		{
			var count = 0;
			for (var i = 0; i < State.Team.Count; i++)
				if (State.Team[i].RoleId == roleId) count++;
			return count;
		}

		double Skill(string roleId)
		{
			var sum = 0.0;
			for (var i = 0; i < _here.Count; i++)
				if (_here[i].RoleId == roleId) sum += _here[i].Skill;
			return sum;
		}

		/// <summary>The work of a role in this tick; the owner helps out when nobody is here.</summary>
		double Work(string roleId)
		{
			var team = Skill(roleId);
			if (team > 0) return team;
			return OwnerDoes();
		}

		double OwnerDoes()
		{
			var owner = _owner;
			_owner = 0;
			if (owner > 0) State.OwnerTicks++;
			return owner;
		}

		/// <summary>The owner has no more strength today: what is left waits for the team, or for tomorrow.</summary>
		public bool OwnerIsTired => State.OwnerTicks >= OwnerHours * Clock.HourTicks;

		/// <summary>Whether the guest at the desk is served by the owner.</summary>
		public bool OwnerAtDesk => State.AtDesk != 0 && Here(RoleIds.Receptionist) == 0;

		void Desk(IHotelListener listener)
		{
			_owner = OwnerIsTired ? 0 : Shift == 2 ? OwnerAtNight : OwnerWorks;
			var s = State;
			if (s.AtDesk == 0)
			{
				var next = NextAtDesk();
				if (next != null)
				{
					s.AtDesk = next.Id;
					s.DeskLeft = Ticks(next.Stage == Stage.Leaving ? CheckOutMinutes : CheckInMinutes);
				}
			}
			var booking = s.AtDesk == 0 ? null : Find(s.AtDesk);
			if (booking == null) s.AtDesk = 0;
			else
			{
				s.DeskLeft -= Work(RoleIds.Receptionist);
				if (s.DeskLeft <= 0)
				{
					s.AtDesk = 0;
					if (booking.Stage == Stage.Leaving) CheckOut(booking, listener);
					// Somebody may have moved into the room by hand in the meantime: then the guest stays in the line.
					else if (CanMoveIn(booking)) CheckIn(booking, listener);
				}
			}
			// Nobody gets angry while they are served.
			if (MyGuest is Booking mine) mine.Since = s.Tick;
			for (var i = 0; i < s.Bookings.Count; i++)
			{
				var waiting = s.Bookings[i];
				if (waiting.Stage != Stage.Waiting || waiting.Id == _myGuest || waiting.Id == s.AtDesk || s.Tick - waiting.Since < waiting.Patience) continue;
				TurnAway(waiting, listener);
			}
		}

		/// <summary>The first in the line who can be served: guests who leave, and arrivals whose room is ready.</summary>
		Booking NextAtDesk()
		{
			Booking next = null;
			foreach (var booking in State.Bookings)
			{
				if (booking.Stage != Stage.Leaving && booking.Stage != Stage.Waiting || booking.Id == _myGuest) continue;
				if (booking.Stage == Stage.Waiting && !CanMoveIn(booking)) continue;
				if (next == null || booking.Since < next.Since) next = booking;
			}
			return next;
		}

		/// <summary>The room is ready, or another one that is as good.</summary>
		bool CanMoveIn(Booking booking)
		{
			var own = RoomOf(booking.Room);
			if (own != null && IsReady(own)) return true;
			var kind = Catalog.KindOf(booking.Room);
			foreach (var room in State.Rooms)
			{
				var other = Catalog.KindOf(room.Number);
				if (room.Number == booking.Room || !IsReady(room) || other.People < booking.People || other.Price < kind.Price || !IsFree(room.Number, booking.From, booking.Nights)) continue;
				booking.Room = room.Number;
				return true;
			}
			return false;
		}

		void CheckIn(Booking booking, IHotelListener listener)
		{
			var s = State;
			booking.Stage = Stage.Staying;
			booking.Waited = Math.Min(1, (s.Tick - booking.Since - Ticks(CheckInMinutes)) / (double)booking.Patience);
			if (booking.Waited < 0) booking.Waited = 0;
			booking.StaffId = _here.Find(e => e.RoleId == RoleIds.Receptionist)?.Id;
			booking.Paid = booking.Price;
			var fee = booking.Channel == ChannelIds.Platform ? booking.Price * Catalog.Commission : 0;
			s.Today.Sales += booking.Price;
			s.Today.Commission += fee;
			s.Cash += booking.Price - fee;
			var ready = RoomOf(booking.Room);
			(booking.Care, ready.Care) = (ready.Care, false);
			listener?.CheckedIn(booking);
		}

		void CheckOut(Booking booking, IHotelListener listener)
		{
			booking.Stage = Stage.Left;
			State.Today.Departures++;
			State.Today.Laundry += Catalog.LaundryStay * LaundryPart;
			var room = RoomOf(booking.Room);
			room.Cleaning = Cleaning.Dirty;
			room.WorkLeft = Ticks(CleanMinutes);
			Review(booking, listener);
			listener?.Left(booking);
		}

		void TurnAway(Booking booking, IHotelListener listener)
		{
			booking.Stage = Stage.TurnedAway;
			State.Today.Lost++;
			Review(booking, listener);
			listener?.TurnedAway(booking);
		}

		// ---- Cleaning ----

		void Housekeeping(IHotelListener listener)
		{
			var team = Skill(RoleIds.Housekeeper);
			var work = team > 0 ? team : _owner;
			if (work <= 0) return;
			var room = NextToClean();
			if (room == null) return;
			if (team <= 0) OwnerDoes();
			if (room.Cleaning != Cleaning.InWork)
			{
				if (room.Cleaning == Cleaning.Ready) room.WorkLeft = Ticks(ServiceMinutes);
				// The owner knows the house, a housekeeper without a board has to ask.
				if (team > 0 && !Has(Parts.Housekeeping)) room.WorkLeft += Ticks(AskMinutes);
				room.Cleaning = Cleaning.InWork;
			}
			room.WorkLeft -= work;
			if (room.WorkLeft > 0) return;
			Clean(room, listener);
		}

		void Clean(Room room, IHotelListener listener)
		{
			room.WorkLeft = 0;
			room.Cleaning = Cleaning.Ready;
			room.ServedDay = Day;
			if (GuestIn(room.Number) is Booking guest) guest.Services++;
			listener?.Cleaned(room);
		}

		/// <summary>What was begun is finished first, then rooms somebody waits for, then those of today, then people who stay.</summary>
		public Room NextToClean()
		{
			Room best = null;
			var bestRank = int.MaxValue;
			foreach (var room in State.Rooms)
			{
				if (room.Number == _myRoom) continue;
				int rank;
				if (room.Cleaning == Cleaning.InWork) rank = 0;
				else if (room.Cleaning == Cleaning.Dirty)
				{
					var next = HolderOf(room.Number, Day);
					rank = next == null ? 4 : next.Stage == Stage.Waiting ? 1 : 2;
				}
				else if (TickOfDay >= ServiceFrom && TickOfDay < ServiceTo && room.ServedDay != Day && GuestIn(room.Number) is Booking guest && guest.From < Day && guest.To > Day) rank = 3;
				else continue;
				if (rank >= bestRank) continue;
				(best, bestRank) = (room, rank);
			}
			return best;
		}

		// ---- Repairs ----

		void Breakdowns(IHotelListener listener)
		{
			// Somebody who checks the rooms finds things before they break.
			var chance = BreakChance * (Count(RoleIds.Maintenance) > 0 ? 0.5 : 1);
			foreach (var room in State.Rooms)
			{
				var number = Day * 1000 + room.Number;
				if (Day <= 3 || room.Broken != null || WasChecked(room) || Luck(number, 140) >= chance) continue;
				var what = BreakIds.All[(int)(Luck(number, 141) * BreakIds.All.Length)];
				if (what == BreakIds.Lock && Owns(EquipmentIds.Locks) || what == BreakIds.Heating && Owns(EquipmentIds.Boiler) && Luck(number, 142) < 0.7) continue;
				room.Broken = what;
				room.RepairLeft = Ticks(RepairMinutes);
				listener?.Broke(room);
			}
		}

		void Repairs(IHotelListener listener)
		{
			var worker = Skill(RoleIds.Maintenance);
			foreach (var room in State.Rooms)
			{
				if (room.Broken == null || room.Number == _myRepair) continue;
				if (room.MasterAt > 0)
				{
					if (State.Tick < room.MasterAt) continue;
					State.Cash -= Catalog.MasterPrice;
					State.Today.Repairs += Catalog.MasterPrice;
				}
				else if (Count(RoleIds.Maintenance) == 0)
				{
					room.MasterAt = State.Tick + MasterTicks;
					continue;
				}
				else
				{
					if (worker <= 0) continue;
					room.RepairLeft -= worker;
					worker = 0;
					if (room.RepairLeft > 0) continue;
				}
				Repaired(room, listener);
			}
		}

		static void Repaired(Room room, IHotelListener listener)
		{
			room.Broken = null;
			room.RepairLeft = 0;
			room.MasterAt = 0;
			listener?.Repaired(room);
		}
	}
}
