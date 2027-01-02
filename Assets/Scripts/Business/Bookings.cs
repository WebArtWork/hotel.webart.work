using System;
using System.Collections.Generic;
using ITKamianets.Engine.Business;
using ITKamianets.Engine.Service;

namespace WebArtWork.Hotel
{
	/// <summary>Who wants a room, who comes, and what they say after the stay. Random numbers 100 to 139 belong to this file.</summary>
	public sealed partial class Hotel
	{
		/// <summary>Requests of a normal day in a hotel with a good rating.</summary>
		const double RequestsADay = 12.5;
		/// <summary>Without a calendar somebody writes bookings on paper.</summary>
		const double PaperMistake = 0.10;
		const double ReviewChance = 0.4;
		public const int CalendarDays = 14;

		/// <summary>Demand of a day against an average one.</summary>
		public double Season(long day) => Catalog.Months[DateOn(day).Month - 1] * Catalog.Weekdays[WeekdayOf(day)];

		/// <summary>Requests a day now, before anybody looks at the dates.</summary>
		public double RequestsNow
		{
			get
			{
				var name = Math.Max(0, (State.Rating - 1) / 4);
				// Only a hotel with a good name can ask for more.
				var price = State.PriceLevel == 0 ? 1.18 : State.PriceLevel == 2 ? Math.Max(0.45, Math.Min(0.92, 0.45 + 0.47 * (State.Rating - 3) / 1.7)) : 1.0;
				var known = 0.12 + Math.Pow(name, 1.8);
				return RequestsADay * price * known * ChannelsOpen * Place.Demand * Style.Appeal * Advertised;
			}
		}

		/// <summary>A specialist writes about the hotel every day; a post made by hand works for three days.</summary>
		double Advertised => Count(RoleIds.Marketing) > 0 || State.PostDay > 0 && Day < State.PostDay + 3 ? 1.12 : 1;

		/// <summary>The phone and the street are always there. The website needs the program, platforms its Pro plan.</summary>
		double ChannelsOpen => 0.34 + (Has(Parts.Requests) ? 0.26 : 0) + (Has(Parts.Channels) ? 0.48 : 0) + (Count(RoleIds.Manager) > 0 ? 0.20 : 0) + (Here(RoleIds.Receptionist) > 0 ? 0.12 : 0);

		string ChannelOf(long number)
		{
			var at = Luck(number, 100) * ChannelsOpen;
			if (at < 0.10) return ChannelIds.Street;
			if (at < 0.34) return ChannelIds.Phone;
			if (at < 0.34 + (Has(Parts.Requests) ? 0.26 : 0)) return ChannelIds.Website;
			// The receptionist and the manager answer quickly, so these book directly.
			return at < ChannelsOpen - (Has(Parts.Channels) ? 0.48 : 0) ? ChannelIds.Phone : ChannelIds.Platform;
		}

		void Requests(IHotelListener listener)
		{
			// People book from 8:00 to 23:00.
			var hour = ClockHours;
			if (hour < 8 || hour >= 23) return;
			var s = State;
			s.RequestPart += RequestsNow / (15.0 * Clock.HourTicks);
			while (s.RequestPart >= 1)
			{
				s.RequestPart -= 1;
				Ask(++s.LastRequest, listener);
			}
		}

		void Ask(long number, IHotelListener listener)
		{
			var channel = ChannelOf(number);
			// Most people look for the next days; who stands in the door wants tonight.
			var ahead = channel == ChannelIds.Street ? 0 : (int)(Math.Pow(Luck(number, 101), 1.8) * (CalendarDays - 3)) + (ClockHours > 18 ? 1 : 0);
			var from = Day + ahead;
			// A day that few people want gets fewer of them.
			if (Luck(number, 102) * 1.6 > Season(from)) return;
			var nights = 1 + (int)(Luck(number, 103) * Luck(number, 104) * 5);
			var people = Luck(number, 105) < 0.22 ? 1 : Luck(number, 105) < 0.80 ? 2 : Luck(number, 105) < 0.92 ? 3 : 4;
			var room = FreeRoom(number, from, nights, people, false);
			if (room == 0)
			{
				State.Today.Lost++;
				return;
			}
			Book(number, channel, Catalog.GuestNames[(int)(Luck(number, 106) * Catalog.GuestNames.Length)], room, from, nights, people, listener);
		}

		Booking Book(long number, string channel, string name, int room, long from, int nights, int people, IHotelListener listener, double quote = 0)
		{
			var booking = new Booking
			{
				Id = ++State.LastBooking, Name = name, Room = room, Channel = channel, People = people, From = from, Nights = nights,
				Price = quote > 0 ? quote : TotalOf(room, from, nights),
			};
			var arrives = channel == ChannelIds.Street ? State.Tick + 1 : Clock.TickOn(from, 14) + (long)(Math.Pow(Luck(number, 107), 1.3) * Clock.HourTicks * 10);
			booking.ArriveAt = Math.Max(arrives, State.Tick + Ticks(60));
			if (channel == ChannelIds.Street) booking.ArriveAt = State.Tick + 1;
			booking.LeaveAt = Clock.TickOn(from + nights, 8) + (long)(Luck(number, 108) * Clock.HourTicks * 3);
			// Without a message before the arrival more people forget to say that they do not come.
			if (channel != ChannelIds.Street && Luck(number, 109) < (Has(Parts.Messages) ? 0.02 : 0.07)) booking.ArriveAt = long.MaxValue;
			State.Bookings.Add(booking);
			listener?.Booked(booking);
			return booking;
		}

		public double TotalOf(int room, long from, int nights)
		{
			var sum = 0.0;
			for (var i = 0; i < nights; i++) sum += PriceOf(room, from + i);
			return sum;
		}

		/// <summary>The cheapest room that is big enough and free in all nights; 0 when there is none. Big rooms wait for big families.</summary>
		int FreeRoom(long number, long from, int nights, int people, bool byHand)
		{
			var best = 0;
			var bestPrice = double.MaxValue;
			var wantsBetter = Luck(number, 110) < 0.45;
			var paper = !byHand && !Has(Parts.Calendar) && Luck(number, 111) < PaperMistake;
			foreach (var room in State.Rooms)
			{
				var kind = Catalog.KindOf(room.Number);
				if (kind.People < people) continue;
				// A mistake on paper: the room looks free.
				if (!paper && !IsFree(room.Number, from, nights)) continue;
				if (from == Day && room.Broken != null) continue;
				var price = (double)kind.Price;
				if (wantsBetter && kind.Id == KindIds.Comfort) price = 1;
				if (people <= 2 && kind.Id == KindIds.Family) price *= 3;
				if (price >= bestPrice) continue;
				(best, bestPrice) = (room.Number, price);
			}
			return best;
		}

		public bool IsFree(int room, long from, int nights)
		{
			foreach (var booking in State.Bookings)
				if (booking.Room == room && booking.Holds && booking.From < from + nights && from < booking.To) return false;
			return true;
		}

		void Arrivals(IHotelListener listener)
		{
			var all = State.Bookings;
			for (var i = 0; i < all.Count; i++)
			{
				var booking = all[i];
				if (booking.Stage != Stage.Booked || booking.ArriveAt > State.Tick || booking.From > Day) continue;
				booking.Stage = Stage.Waiting;
				booking.Since = State.Tick;
				booking.Patience = WaitingLine.Patience(booking.Id, Ticks(60), Ticks(150));
				State.Today.Arrivals++;
				listener?.Came(booking);
			}
		}

		void Departures()
		{
			foreach (var booking in State.Bookings)
			{
				if (booking.Stage != Stage.Staying || booking.LeaveAt > State.Tick) continue;
				booking.Stage = Stage.Leaving;
				booking.Since = State.Tick;
			}
		}

		void Breakfast()
		{
			// One cook makes breakfast for so many people, and what the player prepared stands there too.
			var places = (Here(RoleIds.Cook) == 0 ? 0 : (int)Math.Round(Skill(RoleIds.Cook) * 22)) + State.Portions;
			State.Portions = 0;
			if (places == 0) return;
			foreach (var booking in State.Bookings)
			{
				if (booking.Stage != Stage.Staying && booking.Stage != Stage.Leaving || booking.From >= Day) continue;
				if (Luck(booking.Id, 112) >= Catalog.BreakfastWish || places < booking.People) continue;
				places -= booking.People;
				booking.Breakfasts++;
				State.Today.Breakfast += Catalog.BreakfastPrice * booking.People;
				State.Today.Food += FoodPrice * booking.People;
				State.Cash += (Catalog.BreakfastPrice - FoodPrice) * booking.People;
			}
		}

		// ---- The review ----

		void Review(Booking booking, IHotelListener listener)
		{
			var turned = booking.Stage == Stage.TurnedAway;
			// With a message after the stay more people write.
			if (!turned && Luck(booking.Id, 120) > ReviewChance + (Has(Parts.Messages) ? 0.2 : 0)) return;
			var seen = Impressions(booking);
			var stars = turned ? 1 : Opinion.Stars(seen, Luck(booking.Id, 121) * 2 - 1);
			var about = seen[Opinion.About(seen, stars)];
			var good = stars >= 4;
			var reason = turned ? ReasonIds.NoRoom : good ? about.Praise : about.Complaint;
			var staff = reason == ReasonIds.Fast || reason == ReasonIds.Wait ? State.Team.Find(e => e.Id == booking.StaffId) : null;
			var review = State.Reviews.Add(new Review { Tick = State.Tick, Stars = stars, Reason = reason, Variant = (int)(booking.Id % 997), Guest = booking.Name, StaffId = staff?.Id, StaffName = staff?.Name, RoleId = staff?.RoleId });
			State.Rating = Math.Max(1, Math.Min(5, State.Rating + (review.Stars - State.Rating) * 0.045));
			listener?.Reviewed(review);
		}

		List<Impression> Impressions(Booking booking)
		{
			var nights = Math.Max(1, booking.Nights);
			var kept = Math.Max(0, 1 - booking.BadNights / (double)nights);
			var room = RoomOf(booking.Room);
			return new List<Impression>
			{
				new Impression { Praise = ReasonIds.Fast, Complaint = ReasonIds.Wait, Score = 1 - booking.Waited, Weight = 0.28 },
				new Impression { Praise = ReasonIds.Clean, Complaint = ReasonIds.Dirty, Score = 0.3 + 0.7 * kept, Weight = 0.28 },
				new Impression { Praise = ReasonIds.Breakfast, Complaint = ReasonIds.NoBreakfast, Score = booking.Breakfasts > 0 ? 1 : 0.35, Weight = 0.16 },
				new Impression { Praise = ReasonIds.Works, Complaint = ReasonIds.Broken, Score = room?.Broken == null ? 0.9 : 0.1, Weight = 0.14 },
				new Impression { Praise = ReasonIds.Price, Complaint = ReasonIds.Dear, Score = Math.Min(1, (State.PriceLevel == 0 ? 0.95 : State.PriceLevel == 1 ? 0.75 : 0.45) + (booking.Care ? 0.2 : 0)), Weight = 0.14 },
			};
		}
	}
}
