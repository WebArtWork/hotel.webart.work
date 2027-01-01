using System.Collections.Generic;
using ITKamianets.Engine.Business;
using ITKamianets.Engine.Service;

namespace WebArtWork.Hotel
{
	/// <summary>Cleaning only. Whether somebody lives in the room follows from the bookings, and whether it is broken from <see cref="Room.Broken"/>.</summary>
	public enum Cleaning { Ready, Dirty, InWork }

	/// <summary>One room that was furnished. Rooms that were not are not in the save.</summary>
	public sealed class Room
	{
		/// <summary>The number on the door. The place, floor and kind are in <see cref="Catalog.Rooms"/>.</summary>
		public int Number;
		public Cleaning Cleaning;
		/// <summary>Work that is left, in ticks of an average person.</summary>
		public double WorkLeft;
		/// <summary>The day somebody who stays was last cleaned for.</summary>
		public long ServedDay;
		/// <summary>What does not work (<see cref="BreakIds"/>); null when all does.</summary>
		public string Broken;
		public double RepairLeft;
		/// <summary>A master from outside comes on this tick; 0 when none was called.</summary>
		public long MasterAt;
		/// <summary>The id of a VRoom project that furnishes this room; null for the furniture of the game.</summary>
		public string Design;

		/// <summary>Somebody looked after the details: the next guest finds the room worth its price.</summary>
		public bool Care;
		/// <summary>The day somebody checked that everything works; 0 when nobody did.</summary>
		public long CheckedDay;

		public bool ShouldSerializeCare() => Care;
		public bool ShouldSerializeCheckedDay() => CheckedDay != 0;
		public bool ShouldSerializeWorkLeft() => WorkLeft != 0;
		public bool ShouldSerializeBroken() => Broken != null;
		public bool ShouldSerializeRepairLeft() => RepairLeft != 0;
		public bool ShouldSerializeDesign() => Design != null;
		public bool ShouldSerializeMasterAt() => MasterAt != 0;
	}

	public enum Stage { Booked, Waiting, Staying, Leaving, Left, Cancelled, NoShow, TurnedAway }

	/// <summary>One stay, from the booking to the review.</summary>
	public sealed class Booking
	{
		public long Id;
		public string Name;
		public int Room;
		public string Channel;
		public int People;
		/// <summary>The day of arrival; the stay ends on the morning of <c>From + Nights</c>.</summary>
		public long From;
		public int Nights;
		/// <summary>For the whole stay.</summary>
		public double Price;
		public double Paid;
		public Stage Stage;
		/// <summary>When the guest comes, and when they stood at the desk.</summary>
		public long ArriveAt;
		public long LeaveAt;
		public long Since;
		public int Patience;
		/// <summary>How long they waited, 0 to 1 of their patience.</summary>
		public double Waited;
		/// <summary>Mornings with breakfast, and nights in which something was broken or nobody cleaned.</summary>
		public int Breakfasts;
		public int BadNights;
		public int Services;
		/// <summary>The details of the room were looked after before they came.</summary>
		public bool Care;
		public bool ShouldSerializeCare() => Care;
		/// <summary>Who checked them in, for the review.</summary>
		public string StaffId;

		public long To => From + Nights;
		public bool ShouldSerializeTo() => false;
		/// <summary>The room is theirs, now or later.</summary>
		public bool Holds => Stage <= Stage.Leaving;
		public bool ShouldSerializeHolds() => false;
		public bool ShouldSerializeWaited() => Waited != 0;
		public bool ShouldSerializeBreakfasts() => Breakfasts != 0;
		public bool ShouldSerializeBadNights() => BadNights != 0;
		public bool ShouldSerializeServices() => Services != 0;
		public bool ShouldSerializeStaffId() => StaffId != null;
	}

	public sealed class Employee
	{
		public string Id;
		public string Name;
		public string RoleId;
		/// <summary>0.8 to 1.25.</summary>
		public double Skill;
		/// <summary>For one shift of eight hours.</summary>
		public int Wage;
		public int Look;
		public long HiredDay;
		/// <summary>The shifts of the week, see <see cref="WeekPlan"/>.</summary>
		public int Week;
	}

	/// <summary>What one day earned and cost.</summary>
	public sealed class Ledger
	{
		public long Day;
		public int Arrivals, Departures, Occupied, Rooms, Lost;
		public double Sales, Breakfast, Walks, Commission, Wages, Rent, Utilities, Laundry, Food, Software, Taxes, Repairs;

		public double Income => Sales + Breakfast + Walks;
		public double Costs => Commission + Wages + Rent + Utilities + Laundry + Food + Software + Taxes + Repairs;
		public double Profit => Income - Costs;
		public bool ShouldSerializeIncome() => false;
		public bool ShouldSerializeCosts() => false;
		public bool ShouldSerializeProfit() => false;

		/// <summary>A finished day keeps two digits: seventeen of them only fill the save.</summary>
		public void Round()
		{
			Commission = System.Math.Round(Commission, 2);
			Wages = System.Math.Round(Wages, 2);
			Software = System.Math.Round(Software, 2);
			Taxes = System.Math.Round(Taxes, 2);
		}

		public void Add(Ledger d)
		{
			Arrivals += d.Arrivals; Departures += d.Departures; Occupied += d.Occupied; Rooms += d.Rooms; Lost += d.Lost;
			Sales += d.Sales; Breakfast += d.Breakfast; Walks += d.Walks; Commission += d.Commission; Wages += d.Wages; Rent += d.Rent; Utilities += d.Utilities;
			Laundry += d.Laundry; Food += d.Food; Software += d.Software; Taxes += d.Taxes; Repairs += d.Repairs;
		}
	}

	/// <summary>The whole hotel, exactly as it is saved. The names of the fields are the names in the save: never rename one.</summary>
	public sealed class HotelState
	{
		public double Cash = Catalog.StartingCash;
		/// <summary>The date of day 1, in days since 1 January 1970.</summary>
		public long StartDate;
		public long Seed = 1;
		public bool Open;
		/// <summary>Why the hotel was closed by the game; null otherwise.</summary>
		public string ClosedReason;
		public long Tick;
		public long CalculatedToMs;

		public List<Room> Rooms = new List<Room>();
		/// <summary>Everybody who is here or will come, and the latest who left.</summary>
		public List<Booking> Bookings = new List<Booking>();
		public long LastBooking;
		public long LastRequest;
		public double RequestPart;
		/// <summary>The guest at the desk and the work that is left with them.</summary>
		public long AtDesk;
		public double DeskLeft;

		/// <summary>How long the owner worked with their hands today.</summary>
		public int OwnerTicks;

		/// <summary>Breakfasts that the player has prepared for the next morning.</summary>
		public int Portions;
		/// <summary>Requests the player has answered: all of them, and those of one day.</summary>
		public long HandRequests;
		public long HandDay;
		public int HandToday;
		/// <summary>Good tasks by the id of the skill.</summary>
		public Dictionary<string, int> Learned = new Dictionary<string, int>();

		public List<Employee> Team = new List<Employee>();
		/// <summary>The player changed the plan of the week, so it is not made again.</summary>
		public bool OwnPlan;

		/// <summary>The plan of the program; null before one was chosen. The day the paid month ends.</summary>
		public string ProgramPlan;
		public string NextPlan;
		public long ProgramUntil;

		/// <summary>0 low, 1 normal, 2 high.</summary>
		public int PriceLevel = 1;
		/// <summary>1 to 5.</summary>
		public double Rating = 3.6;
		public ReviewBook Reviews = new ReviewBook();
		public double YearSales;
		public int Year;

		/// <summary>Where the hotel stands and how its rooms look; null for the first ones.</summary>
		public string PlaceId, StyleId;
		public List<string> OwnedStyles = new List<string>();
		public List<string> Equipment = new List<string>();
		public bool PowerCuts = true;
		/// <summary>The last day somebody did by hand a walk, the books or a post.</summary>
		public long WalkDay, BooksDay, PostDay;

		public Ledger Today = new Ledger();
		public Ledger Total = new Ledger();
		public List<Ledger> Days = new List<Ledger>();
	}
}
