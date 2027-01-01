using System;
using System.Collections.Generic;

namespace WebArtWork.Hotel
{
	/// <summary>Ids go into the save: never rename one.</summary>
	public static class RoleIds
	{
		public const string Owner = "owner", Receptionist = "receptionist", Housekeeper = "housekeeper", Cook = "cook", Manager = "booking-manager", Maintenance = "maintenance", Guide = "guide", Accountant = "accountant", Marketing = "marketing";
	}

	public static class KindIds
	{
		public const string Standard = "standard", Comfort = "comfort", Family = "family";
	}

	public static class ChannelIds
	{
		public const string Phone = "phone", Street = "street", Website = "website", Platform = "platform";
	}

	public static class BreakIds
	{
		public const string Tap = "tap", Heating = "heating", Lock = "lock", Shower = "shower";
		public static readonly string[] All = { Tap, Heating, Lock, Shower };
	}

	/// <summary>What guests write about.</summary>
	public static class ReasonIds
	{
		public const string Fast = "fast", Wait = "wait", Clean = "clean", Dirty = "dirty", Breakfast = "breakfast", NoBreakfast = "no-breakfast", Works = "works", Broken = "broken", Price = "price", Dear = "dear", NoRoom = "no-room";
	}

	public sealed class Role
	{
		public string Id, Name, Duties, Effect;
		/// <summary>For a shift of eight hours.</summary>
		public int Wage;
		/// <summary>Shifts of the day in which this work is done: 0 is 7:00 to 15:00, 1 to 23:00, 2 the night.</summary>
		public int[] Shifts;
		/// <summary>People that can be hired.</summary>
		public int Limit;
	}

	public sealed class RoomKind
	{
		public string Id, Name;
		public int People, Price, Furnish;
	}

	/// <summary>A room of the building: its door, and what it can become.</summary>
	public readonly struct RoomPlace
	{
		public readonly int Number, Floor;
		public readonly string Kind;
		public RoomPlace(int number, int floor, string kind) { Number = number; Floor = floor; Kind = kind; }
	}

	/// <summary>Every number of the business that is not a law. Sources and what is only a number of the game are in README.md, "Where the numbers come from".</summary>
	public static class Catalog
	{
		public const double StartingCash = 260000;
		/// <summary>The building for a day, and what it uses with nobody in it.</summary>
		public const double Rent = 3000, UtilitiesEmpty = 350, UtilitiesRoom = 110;
		/// <summary>Bed linen, towels and small things after one stay, and for one more night.</summary>
		public const double LaundryStay = 140, LaundryNight = 25;
		public const double BreakfastPrice = 250, BreakfastFood = 105;
		/// <summary>The part of guests who want breakfast.</summary>
		public const double BreakfastWish = 0.7;
		/// <summary>The part of the price that a booking platform keeps.</summary>
		public const double Commission = 0.15;
		public const double MasterPrice = 1400;
		/// <summary>0.5% of the minimum wage of 8,647 for a guest and a night: the most a community may take from guests from Ukraine in 2026.</summary>
		public const double TouristTax = 43.24;

		public static readonly IReadOnlyList<RoomKind> Kinds = new[]
		{
			new RoomKind { Id = KindIds.Standard, Name = "Standard", People = 2, Price = 1900, Furnish = 38000 },
			new RoomKind { Id = KindIds.Comfort, Name = "Comfort", People = 2, Price = 2600, Furnish = 56000 },
			new RoomKind { Id = KindIds.Family, Name = "Family", People = 4, Price = 3400, Furnish = 74000 },
		};

		/// <summary>Ten rooms on two floors.</summary>
		public static readonly IReadOnlyList<RoomPlace> Rooms = new[]
		{
			new RoomPlace(101, 0, KindIds.Standard), new RoomPlace(102, 0, KindIds.Standard), new RoomPlace(103, 0, KindIds.Standard),
			new RoomPlace(201, 1, KindIds.Standard), new RoomPlace(202, 1, KindIds.Standard), new RoomPlace(203, 1, KindIds.Comfort), new RoomPlace(204, 1, KindIds.Comfort),
			new RoomPlace(205, 1, KindIds.Comfort), new RoomPlace(206, 1, KindIds.Family), new RoomPlace(207, 1, KindIds.Family),
		};

		/// <summary>The words are those of https://edudb.webart.work/business/hotel.</summary>
		public static readonly IReadOnlyList<Role> Roles = new[]
		{
			new Role { Id = RoleIds.Receptionist, Name = "Receptionist", Wage = 1000, Shifts = new[] { 0, 1, 2 }, Limit = 5, Duties = "Meets guests, gives keys, takes payments", Effect = "Guests get their key quickly, and the phone is answered" },
			new Role { Id = RoleIds.Housekeeper, Name = "Housekeeper", Wage = 850, Shifts = new[] { 0, 1 }, Limit = 4, Duties = "Cleans rooms and changes the linen", Effect = "Rooms are ready before the next guest comes" },
			new Role { Id = RoleIds.Cook, Name = "Cook", Wage = 950, Shifts = new[] { 0 }, Limit = 2, Duties = "Makes breakfast from 7:00 to 10:00", Effect = "Breakfast earns money and good reviews" },
			new Role { Id = RoleIds.Manager, Name = "Booking manager", Wage = 1150, Shifts = new[] { 0 }, Limit = 1, Duties = "Answers requests and looks after prices", Effect = "More guests book directly, without a commission" },
			new Role { Id = RoleIds.Maintenance, Name = "Maintenance worker", Wage = 900, Shifts = new[] { 0 }, Limit = 1, Duties = "Repairs what breaks and checks the rooms", Effect = "Less breaks, and no master from outside is needed" },
			new Role { Id = RoleIds.Guide, Name = "Guide", Wage = 900, Shifts = new[] { 0 }, Limit = 1, Duties = "Shows guests the town and tells its history", Effect = "Guests pay for walks" },
			new Role { Id = RoleIds.Accountant, Name = "Accountant", Wage = 500, Shifts = new[] { 0 }, Limit = 1, Duties = "Counts money, pays bills and taxes", Effect = "Light, water, linen and food cost less" },
			new Role { Id = RoleIds.Marketing, Name = "Marketing specialist", Wage = 700, Shifts = new[] { 0 }, Limit = 1, Duties = "Writes about the hotel and watches what brings guests", Effect = "More people ask for a room" },
		};

		public static readonly double[] PriceFactors = { 0.85, 1, 1.18 };
		public static readonly string[] PriceNames = { "Low", "Normal", "High" };

		/// <summary>From January. Demand against an average month; a game number.</summary>
		public static readonly double[] Months = { 0.95, 0.85, 0.85, 0.95, 1.10, 1.15, 1.25, 1.30, 1.05, 0.90, 0.75, 0.95 };
		/// <summary>From Monday, for the day of arrival.</summary>
		public static readonly double[] Weekdays = { 0.90, 0.90, 0.95, 1.0, 1.35, 1.15, 0.75 };

		/// <summary>Invented names: none of these is a real person.</summary>
		public static readonly string[] FirstNames =
		{
			"Olena", "Andrii", "Iryna", "Taras", "Sofiia", "Maksym", "Nadiia", "Bohdan", "Yuliia", "Denys", "Kateryna", "Ostap",
			"Mariia", "Roman", "Daryna", "Ihor", "Oksana", "Nazar", "Solomiia", "Petro", "Vira", "Artem", "Zlata", "Yurii",
		};

		public static readonly string[] GuestNames =
		{
			"Alina", "Anton", "Halyna", "Valentyn", "Diana", "Viktor", "Yeva", "Hlib", "Zoriana", "Danylo", "Inna", "Yevhen",
			"Karyna", "Zakhar", "Larysa", "Illia", "Liubov", "Kyrylo", "Marta", "Lev", "Myroslava", "Lukian", "Nina", "Mykola",
			"Olha", "Matvii", "Polina", "Oleh", "Ruslana", "Pavlo", "Svitlana", "Rostyslav", "Tamara", "Semen", "Uliana", "Stepan",
		};

		public static Role Role(string id)
		{
			foreach (var role in Roles)
				if (role.Id == id) return role;
			return null;
		}

		public static RoomKind Kind(string id)
		{
			foreach (var kind in Kinds)
				if (kind.Id == id) return kind;
			throw new KeyNotFoundException(id);
		}

		public static RoomPlace Place(int number)
		{
			foreach (var place in Rooms)
				if (place.Number == number) return place;
			throw new ArgumentOutOfRangeException(nameof(number));
		}

		public static RoomKind KindOf(int number) => Kind(Place(number).Kind);
	}
}
