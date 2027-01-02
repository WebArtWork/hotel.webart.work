using System.Collections.Generic;
using ITKamianets.Engine.SimUi;
using ITKamianets.Engine.Software;

namespace WebArtWork.Hotel
{
	/// <summary>Hotel Upwork by Web Art Work. Name, words, plans, prices and colours are those of https://hotelup.work (read on 2026-12-31).</summary>
	public sealed class HotelUpwork : HotelSoftware
	{
		public override string Id => "hotel-upwork";
		public override string Name => "Hotel Upwork";
		public override string Kind => "The whole hotel in one simple system";
		public override string About => "Bookings, guests, payments, cleaning and messages for independent hotels.";
		public override string Site => "https://hotelup.work";

		public override IReadOnlyList<SoftwarePlan> Plans { get; } = new[]
		{
			new SoftwarePlan { Id = "start", Name = "Start", MonthFee = 0, Size = 10, People = 3, Adds = "Booking calendar, requests from the website, team", Parts = (int)(Parts.Calendar | Parts.Requests) },
			new SoftwarePlan { Id = "pro", Name = "Pro", MonthFee = 799, Size = 30, People = 15, Adds = "Adds the overview, guests, payments, cleaning, messages and booking platforms", Parts = (int)(Parts.Calendar | Parts.Requests | Parts.Channels | Parts.Housekeeping | Parts.Messages | Parts.Payments) },
			new SoftwarePlan { Id = "enterprise", Name = "Enterprise", MonthFee = 1299, Size = 1000, People = 1000, Adds = "Adds sales analytics, automations and Hotel AI", Parts = (int)(Parts.Calendar | Parts.Requests | Parts.Channels | Parts.Housekeeping | Parts.Messages | Parts.Payments | Parts.Analytics) },
		};

		// The gold of the site with the darker gold of its letters for buttons, so white letters stay readable.
		public override CrmTheme Theme { get; } = new CrmTheme
		{
			Primary = CrmTheme.Hex(0x876A35), PrimaryDark = CrmTheme.Hex(0x6E5529), Pale = CrmTheme.Hex(0xF6F0E3),
			Back = CrmTheme.Hex(0xF3F3F4), Soft = CrmTheme.Hex(0xFAFAFA), Border = CrmTheme.Hex(0xDEDFE1), Off = CrmTheme.Hex(0xEEEEF0),
			Ink = CrmTheme.Hex(0x202124), Muted = CrmTheme.Hex(0x707174), Danger = CrmTheme.Hex(0xA24B3F), DangerPale = CrmTheme.Hex(0xF9ECEA),
		};
	}
}
