using System.Collections.Generic;

namespace WebArtWork.Hotel
{
	/// <summary>Ids of places, styles and equipment. They go into the save: never rename one.</summary>
	public static class PlaceIds
	{
		public const string Quiet = "quiet-street", Station = "station", Centre = "old-town";
	}

	public static class StyleIds
	{
		public const string Classic = "classic", Loft = "loft", Carpathian = "carpathian";
	}

	public static class EquipmentIds
	{
		public const string Generator = "generator", Boiler = "boiler", Washer = "washer", Kitchen = "kitchen", Locks = "locks";
	}

	/// <summary>Where the hotel stands.</summary>
	public sealed class HotelPlace
	{
		public string Id, Name, About;
		/// <summary>For the building, a day.</summary>
		public double Rent;
		/// <summary>People who ask for a room, and what they pay, against a quiet street.</summary>
		public double Demand = 1, Wallet = 1;
		public int Price;
	}

	/// <summary>How the rooms look.</summary>
	public sealed class InteriorStyle
	{
		public string Id, Name, Look;
		public int Price;
		public double Appeal = 1;
	}

	public sealed class Equipment
	{
		public string Id, Name, About;
		public int Price;
	}

	/// <summary>The place, the style, the equipment and the power cuts. Random numbers 180 to 199 belong to this file.</summary>
	public sealed partial class Hotel
	{
		public const int MovePrice = 40000;
		/// <summary>Fuel of the generator for a day with a power cut.</summary>
		public const double Fuel = 600;

		public static readonly IReadOnlyList<HotelPlace> Places = new[]
		{
			new HotelPlace { Id = PlaceIds.Quiet, Name = "Quiet street", About = "Calm and cheap. Guests who know you come back.", Rent = Catalog.Rent },
			new HotelPlace { Id = PlaceIds.Station, Name = "By the station", About = "Many travellers who come for one night and count money.", Rent = 3900, Demand = 1.2, Wallet = 0.95, Price = MovePrice },
			new HotelPlace { Id = PlaceIds.Centre, Name = "Old town", About = "Tourists all year who pay more, and a high rent.", Rent = 5600, Demand = 1.28, Wallet = 1.15, Price = MovePrice },
		};

		public static readonly IReadOnlyList<InteriorStyle> Styles = new[]
		{
			new InteriorStyle { Id = StyleIds.Classic, Name = "Classic", Look = "Warm wood and deep green." },
			new InteriorStyle { Id = StyleIds.Loft, Name = "Loft", Look = "Dark wood, graphite and rust.", Price = 60000, Appeal = 1.05 },
			new InteriorStyle { Id = StyleIds.Carpathian, Name = "Carpathian", Look = "Light wood and red woven cloth.", Price = 110000, Appeal = 1.1 },
		};

		public static readonly IReadOnlyList<Equipment> Devices = new[]
		{
			new Equipment { Id = EquipmentIds.Generator, Name = "Generator", About = "Light and hot water in a power cut. Fuel costs money.", Price = 45000 },
			new Equipment { Id = EquipmentIds.Boiler, Name = "New boiler", About = "Heating breaks much more rarely.", Price = 38000 },
			new Equipment { Id = EquipmentIds.Washer, Name = "Washing machine", About = "Linen costs half as much.", Price = 32000 },
			new Equipment { Id = EquipmentIds.Kitchen, Name = "Kitchen equipment", About = "Food for breakfast costs a fifth less.", Price = 28000 },
			new Equipment { Id = EquipmentIds.Locks, Name = "Electronic locks", About = "Locks do not break any more.", Price = 22000 },
		};

		/// <summary>The chance of a power cut on a day, from January.</summary>
		static readonly double[] CutChances = { 0.16, 0.14, 0.08, 0.04, 0.02, 0.04, 0.05, 0.04, 0.03, 0.07, 0.12, 0.16 };

		public HotelPlace Place
		{
			get
			{
				foreach (var place in Places)
					if (place.Id == State.PlaceId) return place;
				return Places[0];
			}
		}

		public InteriorStyle Style
		{
			get
			{
				foreach (var style in Styles)
					if (style.Id == State.StyleId) return style;
				return Styles[0];
			}
		}

		public bool Owns(InteriorStyle style) => style.Price == 0 || State.OwnedStyles.Contains(style.Id);
		public bool Owns(string equipment) => State.Equipment.Contains(equipment);

		public string WhyNotStyle(InteriorStyle style)
		{
			if (style == Style) return "In use";
			return !Owns(style) && State.Cash < style.Price ? "Not enough money" : null;
		}

		public string UseStyle(string id)
		{
			foreach (var style in Styles)
			{
				if (style.Id != id) continue;
				if (WhyNotStyle(style) is string problem) return problem;
				if (!Owns(style))
				{
					State.Cash -= style.Price;
					State.OwnedStyles.Add(style.Id);
				}
				State.StyleId = style.Id;
				return null;
			}
			return null;
		}

		public string WhyNotBuy(Equipment device)
		{
			if (Owns(device.Id)) return "Bought";
			return State.Cash < device.Price ? "Not enough money" : null;
		}

		public string Buy(string id)
		{
			foreach (var device in Devices)
			{
				if (device.Id != id) continue;
				if (WhyNotBuy(device) is string problem) return problem;
				State.Cash -= device.Price;
				State.Equipment.Add(device.Id);
				return null;
			}
			return null;
		}

		public string WhyNotMove(HotelPlace place)
		{
			if (place == Place) return "You are here";
			if (State.Open) return "Close the hotel first";
			return State.Cash < MovePrice ? "Not enough money" : null;
		}

		/// <summary>The furniture comes along. The bookings do not: guests asked for the old address.</summary>
		public string Move(string id)
		{
			foreach (var place in Places)
			{
				if (place.Id != id) continue;
				if (WhyNotMove(place) is string problem) return problem;
				State.Cash -= MovePrice;
				State.PlaceId = place.Id;
				foreach (var booking in State.Bookings)
					if (booking.Holds) booking.Stage = booking.Stage >= Stage.Staying ? Stage.Left : Stage.Cancelled;
				State.AtDesk = 0;
				State.DeskLeft = 0;
				SeeWhoIsHere();
				return null;
			}
			return null;
		}

		public void SetPowerCuts(bool on) => State.PowerCuts = on;

		/// <summary>Whether the day has a power cut. The first days of a hotel have none.</summary>
		public bool PowerCutOn(long day) => State.PowerCuts && day > 5 && Luck(day, 180) < CutChances[DateOn(day).Month - 1];
	}
}
