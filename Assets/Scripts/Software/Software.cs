using System;
using System.Collections.Generic;
using ITKamianets.Engine.SimUi;
using ITKamianets.Engine.Software;

namespace WebArtWork.Hotel
{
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

	/// <summary>The program that runs the hotel.</summary>
	public abstract class HotelSoftware : ProgramSoftware { }

	/// <summary>All software of the game.</summary>
	public static class SoftwareLibrary
	{
		public static readonly HotelSoftware Hotel = new HotelUpwork();
		public static readonly GameSoftware Hiring = new EduDbSoftware();
		public static readonly GameSoftware Interiors = new VRoomSoftware();
		/// <summary>In the order they stand on the tablet.</summary>
		public static readonly IReadOnlyList<GameSoftware> All = new[] { Hotel, Hiring, Interiors };

		public static SoftwarePlan Plan(string id) => Hotel.Find(id);
	}
}
