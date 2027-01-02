using System;
using System.Collections.Generic;
using ITKamianets.Engine.SimUi;

namespace WebArtWork.Hotel
{
	/// <summary>A real product that the player uses in the game. Id and plans go into the save: never rename them.</summary>
	public abstract class GameSoftware : IProgramLook
	{
		public abstract string Id { get; }
		public abstract string Name { get; }
		public abstract string Kind { get; }
		public abstract string About { get; }
		/// <summary>The real site, with https.</summary>
		public abstract string Site { get; }
		public virtual string Logo => Id;
		/// <summary>The colours of its own site.</summary>
		public abstract CrmTheme Theme { get; }
		public string Address => new Uri(Site).Host;
	}

	/// <summary>What a plan can open. The rules ask for a part, never for a product.</summary>
	[Flags]
	public enum Parts
	{
		None = 0,
		/// <summary>One calendar of bookings: no room is sold twice.</summary>
		Calendar = 1,
		/// <summary>Requests from the website of the hotel come in.</summary>
		Requests = 2,
		/// <summary>Booking platforms fill the calendar by themselves.</summary>
		Channels = 4,
		/// <summary>A housekeeper sees at once which room is next.</summary>
		Housekeeping = 8,
		/// <summary>Messages before the arrival and after the stay.</summary>
		Messages = 16,
		Payments = 32,
		/// <summary>Prices follow the demand, and the numbers show why.</summary>
		Analytics = 64,
	}

	public sealed class Plan
	{
		public string Id, Name, Adds;
		public int MonthFee;
		/// <summary>The most rooms and people of the plan.</summary>
		public int Rooms, People;
		public Parts Parts;
		public bool Has(Parts part) => (Parts & part) == part;
	}

	/// <summary>The program that runs the hotel.</summary>
	public abstract class HotelSoftware : GameSoftware
	{
		/// <summary>From the cheapest to the dearest. The first one is free.</summary>
		public abstract IReadOnlyList<Plan> Plans { get; }
	}

	/// <summary>All software of the game.</summary>
	public static class SoftwareLibrary
	{
		public static readonly HotelSoftware Hotel = new HotelUpwork();
		public static readonly GameSoftware Hiring = new EduDbSoftware();
		public static readonly GameSoftware Interiors = new VRoomSoftware();
		/// <summary>In the order they stand on the tablet.</summary>
		public static readonly IReadOnlyList<GameSoftware> All = new[] { Hotel, Hiring, Interiors };

		public static Plan Plan(string id)
		{
			if (id == null) return null;
			var plans = Hotel.Plans;
			for (var i = 0; i < plans.Count; i++)
				if (plans[i].Id == id) return plans[i];
			return null;
		}
	}
}
