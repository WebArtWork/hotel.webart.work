using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ITKamianets.Engine.Business;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.Language.EditorTools;
using Newtonsoft.Json;
using NUnit.Framework;
using ITKamianets.Engine.Team;

namespace WebArtWork.Hotel.Tests
{
	public sealed class HotelTests
	{
		static readonly int Day = (int)Hotel.Clock.DayTicks;

		static Hotel New(int rooms, string plan, params string[] team)
		{
			// 1 March 2027. Money for everything, so a test looks at the business and not at the start.
			var hotel = new Hotel(new HotelState { StartDate = 20878, Seed = 7, Cash = 2_000_000 });
			for (var i = 0; i < rooms; i++) Assert.IsNull(hotel.Furnish(Catalog.Rooms[i].Number));
			if (plan != null) Assert.IsNull(hotel.ChoosePlan(plan));
			foreach (var role in team) Assert.IsNull(hotel.Hire(hotel.Candidates(role)[0]));
			Assert.IsNull(hotel.SetOpen(true));
			return hotel;
		}

		static readonly string[] Everybody = { RoleIds.Receptionist, RoleIds.Receptionist, RoleIds.Housekeeper, RoleIds.Housekeeper, RoleIds.Cook, RoleIds.Manager, RoleIds.Maintenance };

		/// <summary>What the hotel earns a day once it is known.</summary>
		static double Profit(Hotel hotel, int days = 120)
		{
			hotel.Advance(Day * 60L);
			var before = hotel.State.Total.Profit;
			hotel.Advance(Day * (long)days);
			return (hotel.State.Total.Profit - before) / days;
		}

		/// <summary>The most important rule: time away gives exactly what time watched gives.</summary>
		[Test]
		public void TimeAway_EqualsTimeWatched()
		{
			var (watched, away) = (New(10, "pro", Everybody), New(10, "pro", Everybody));
			var ticks = Day * 9 + 137;
			for (var i = 0; i < ticks; i++) watched.Advance(1);
			away.Advance(ticks);
			Assert.AreEqual(JsonConvert.SerializeObject(watched.State), JsonConvert.SerializeObject(away.State));
			Assert.AreEqual(9, away.State.Days.Count);
			Assert.AreEqual(1, away.State.Days[0].Day);
		}

		[Test]
		public void PlaceStyleAndEquipment_ChangeTheBusiness()
		{
			var plain = New(10, "pro", Everybody);
			var better = New(10, "pro", Everybody);
			Assert.IsNull(better.UseStyle(StyleIds.Carpathian));
			Assert.Greater(better.RequestsNow, plain.RequestsNow);
			Assert.AreEqual("In use", better.UseStyle(StyleIds.Carpathian));
			Assert.IsNull(better.UseStyle(StyleIds.Classic));
			var cash = better.State.Cash;
			Assert.IsNull(better.UseStyle(StyleIds.Carpathian), "A style that was bought costs nothing again.");
			Assert.AreEqual(cash, better.State.Cash);

			foreach (var device in Hotel.Devices) Assert.IsNull(better.Buy(device.Id));
			Assert.AreEqual("Bought", better.Buy(EquipmentIds.Generator));

			Assert.AreEqual("Close the hotel first", better.Move(PlaceIds.Centre));
			better.Advance(Day * 4);
			better.SetOpen(false);
			var price = better.PriceOf(101, better.Day);
			Assert.IsNull(better.Move(PlaceIds.Centre));
			Assert.Greater(better.PriceOf(101, better.Day), price);
			Assert.IsFalse(better.State.Bookings.Any(b => b.Holds), "A move ends the bookings.");
			Assert.AreEqual(0, better.Occupied);
			Assert.IsNull(better.SetOpen(true));
			better.Advance(Day * 10);
			Assert.Greater(better.State.Total.Rent, plain.State.Total.Rent);
		}

		[Test]
		public void PowerCuts_HappenInWinter_AndCanBeSwitchedOff()
		{
			var hotel = New(3, null);
			var cuts = Enumerable.Range(6, 365).Count(day => hotel.PowerCutOn(day));
			Assert.That(cuts, Is.InRange(10, 70));
			hotel.SetPowerCuts(false);
			Assert.IsFalse(Enumerable.Range(6, 365).Any(day => hotel.PowerCutOn(day)));
		}

		[Test]
		public void Guide_Accountant_AndMarketing_Matter()
		{
			var plain = New(10, "pro", RoleIds.Receptionist);
			var more = New(10, "pro", RoleIds.Receptionist, RoleIds.Guide, RoleIds.Accountant, RoleIds.Marketing);
			Assert.Greater(more.RequestsNow, plain.RequestsNow);
			plain.Advance(Day * 20L);
			more.Advance(Day * 20L);
			Assert.Greater(more.State.Total.Walks, 0);
			Assert.Less(more.State.Total.Utilities / more.State.Total.Occupied, plain.State.Total.Utilities / plain.State.Total.Occupied);

			var byHand = New(10, "pro");
			byHand.Advance(Day * 8L);
			Assert.IsTrue(byHand.CanWalk && byHand.CanKeepBooks && byHand.CanPost);
			Assert.Greater(byHand.FinishWalk(1), 0);
			byHand.FinishBooks(1);
			byHand.FinishPost(1);
			Assert.IsFalse(byHand.CanWalk || byHand.CanKeepBooks || byHand.CanPost, "Once a day each.");
		}

		[Test]
		public void Save_ComesBack_AndGoesOnTheSame()
		{
			var folder = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
			try
			{
				var hotel = New(10, "pro", Everybody);
				hotel.SetDesign("abc");
				hotel.Advance(Day * 5 + 300);
				Assert.IsTrue(new HotelSave(folder).Write(hotel.State));
				var back = new Hotel(new HotelSave(folder).LoadOrNew());
				Assert.AreEqual(JsonConvert.SerializeObject(hotel.State), JsonConvert.SerializeObject(back.State));
				Assert.AreEqual("abc", back.State.Design);
				hotel.Advance(Day * 3);
				back.Advance(Day * 3);
				Assert.AreEqual(JsonConvert.SerializeObject(hotel.State), JsonConvert.SerializeObject(back.State));
			}
			finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
		}

		[Test]
		public void Calendar_NeverSellsARoomTwice()
		{
			var hotel = New(10, "pro", Everybody);
			for (var tick = 0; tick < Day * 40; tick += 60)
			{
				hotel.Advance(60);
				foreach (var room in hotel.State.Rooms)
				{
					var nights = new HashSet<long>();
					foreach (var booking in hotel.State.Bookings)
						if (booking.Room == room.Number && booking.Holds)
							for (var night = booking.From; night < booking.To; night++) Assert.IsTrue(nights.Add(night), "Room " + room.Number + " on day " + night);
				}
			}
		}

		[Test]
		public void Paper_SellsARoomTwice()
		{
			var hotel = New(3, null);
			var twice = 0;
			for (var tick = 0; tick < Day * 60; tick += 60)
			{
				hotel.Advance(60);
				var all = hotel.State.Bookings;
				for (var i = 0; i < all.Count; i++)
					for (var j = i + 1; j < all.Count; j++)
						if (all[i].Room == all[j].Room && all[i].Holds && all[j].Holds && all[i].From < all[j].To && all[j].From < all[i].To) twice++;
			}
			Assert.Greater(twice, 0);
		}

		[Test]
		public void Rooms_AreCleaned_BeforeSomebodyMovesIn()
		{
			var hotel = New(10, "pro", Everybody);
			for (var tick = 0; tick < Day * 20; tick++)
			{
				hotel.Advance(1);
				foreach (var booking in hotel.State.Bookings)
					if (booking.Stage == Stage.Staying && booking.From == hotel.Day) Assert.AreNotEqual(Cleaning.Dirty, hotel.RoomOf(booking.Room).Cleaning);
			}
			Assert.Greater(hotel.State.Total.Arrivals, 20);
		}

		[Test]
		public void Owner_GetsTired_AndTheTeamHelps()
		{
			var alone = New(10, "pro");
			var tired = false;
			for (var tick = 0; tick < Day * 30; tick++)
			{
				alone.Advance(1);
				tired |= alone.OwnerIsTired;
				Assert.LessOrEqual(alone.State.OwnerTicks, Hotel.OwnerHours * Hotel.Clock.HourTicks + 1);
			}
			Assert.IsTrue(tired);
			var team = New(10, "pro", Everybody);
			team.Advance(Day * 30);
			Assert.Greater(team.State.Rating, alone.State.Rating);
		}

		/// <summary>The owner alone earns something, so a player can always recover, and a good team earns more.</summary>
		[Test]
		public void GoodTeam_EarnsMore_ThanTheOwnerAlone()
		{
			var alone = Profit(New(10, "pro"));
			var small = Profit(New(3, "start"));
			var team = Profit(New(10, "pro", RoleIds.Receptionist, RoleIds.Receptionist, RoleIds.Housekeeper, RoleIds.Housekeeper, RoleIds.Cook));
			TestContext.WriteLine("alone " + alone + ", three rooms " + small + ", team " + team);
			Assert.Greater(small, 0);
			Assert.Greater(alone, 0);
			Assert.Greater(team, alone);
		}

		[Test]
		public void Plans_AreWorthTheirPrice()
		{
			var team = new[] { RoleIds.Receptionist, RoleIds.Housekeeper, RoleIds.Cook };
			var (paper, start, pro, best) = (Profit(New(10, null, team)), Profit(New(10, "start", team)), Profit(New(10, "pro", team)), Profit(New(10, "enterprise", team)));
			TestContext.WriteLine("paper " + paper + ", start " + start + ", pro " + pro + ", enterprise " + best);
			Assert.Greater(start, paper);
			Assert.Greater(pro, start);
			Assert.Greater(best, pro);
		}

		[Test]
		public void TooManyPeople_TooEarly_CloseTheHotel()
		{
			var hotel = New(3, "pro", Everybody);
			hotel.State.Cash = 60000;
			hotel.Advance(Day * 90);
			Assert.IsFalse(hotel.State.Open);
			Assert.AreEqual(Hotel.OutOfMoney, hotel.State.ClosedReason);
			Assert.IsNotNull(hotel.SetOpen(true));
		}

		[Test]
		public void Plan_LimitsRoomsAndPeople_AndAMonthIsPaidOnce()
		{
			var hotel = New(3, "start", RoleIds.Receptionist, RoleIds.Housekeeper, RoleIds.Cook);
			Assert.IsNotNull(hotel.WhyNotHire(RoleIds.Manager));
			var cash = hotel.State.Cash;
			Assert.IsNull(hotel.ChoosePlan("pro"));
			Assert.AreEqual(cash - 799, hotel.State.Cash);
			Assert.IsNull(hotel.WhyNotHire(RoleIds.Manager));
			// Back to the free plan: the paid month is used first.
			Assert.IsNull(hotel.ChoosePlan("start"));
			Assert.AreEqual("pro", hotel.State.ProgramPlan);
			hotel.Advance(Day * 31);
			Assert.AreEqual("start", hotel.State.ProgramPlan);
		}

		[Test]
		public void Week_GivesFiveShifts_AndNightsToSleep()
		{
			var hotel = New(10, "pro", Everybody);
			foreach (var employee in hotel.State.Team)
			{
				Assert.AreEqual(Hotel.ShiftsAWeek, WeekPlan.Shifts(employee.Week), employee.RoleId);
				for (var slot = 0; slot < Hotel.WeekSlots; slot++)
					Assert.IsFalse(WeekPlan.Works(employee.Week, slot) && WeekPlan.Works(employee.Week, (slot + 1) % Hotel.WeekSlots), employee.RoleId);
			}
			hotel.SetShift(hotel.State.Team[0], 0, true);
			Assert.IsTrue(hotel.State.OwnPlan);
			hotel.PlanByItself();
			Assert.IsFalse(hotel.State.OwnPlan);
		}

		[Test]
		public void BrokenRoom_IsRepaired()
		{
			var hotel = New(1, "pro");
			hotel.State.Rooms[0].Broken = BreakIds.Tap;
			var cash = hotel.State.Today.Repairs;
			hotel.Advance(Day);
			Assert.IsNull(hotel.State.Rooms[0].Broken);
			Assert.AreEqual(Catalog.MasterPrice, hotel.State.Total.Repairs + hotel.State.Today.Repairs - cash);
		}

		[Test]
		public void YearAway_IsQuick()
		{
			var hotel = New(10, "enterprise", Everybody);
			var watch = System.Diagnostics.Stopwatch.StartNew();
			hotel.Advance(Day * 365L);
			TestContext.WriteLine(watch.Elapsed.TotalSeconds);
			Assert.Less(watch.Elapsed.TotalSeconds, 20);
			Assert.Less(JsonConvert.SerializeObject(hotel.State).Length, 200_000);
		}

		[Test]
		public void EverySentence_IsTranslated()
		{
			var files = Directory.GetFiles("Assets/Scripts", "*.cs", SearchOption.AllDirectories).Where(file => !file.Contains("Editor") && !file.EndsWith("GameInfo.cs") && !file.EndsWith("Ukrainian.cs"));
			CollectionAssert.IsEmpty(MissingTexts.In(files, Say.Has).Where(text => text != "Where the numbers come from" && !text.EndsWith(" ")));
		}

		[Test]
		public void EveryName_IsTranslated()
		{
			var names = Catalog.FirstNames.Concat(Catalog.GuestNames).Concat(Catalog.PriceNames).Concat(Catalog.Kinds.Select(k => k.Name)).Concat(Catalog.Roles.Select(r => r.Name)).Concat(Apps.All).Concat(Skills.All.Select(s => s.Name)).Concat(Enum.GetValues(typeof(Place)).Cast<Place>().Select(PlayScreen.Name))
				.Concat(new[] { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun", "Owner", "RECEPTION", "HOTEL", "Tablet", "Settings", "Hire", "Skill", "Week", "Choose", "Close", "Open", "Closed", "Work", "Begin", "Phone", "Perfect!", "Too early", "Too late", "Right!", "No: {0}", "The change was {0}" })
				.Concat(Enum.GetValues(typeof(Stage)).Cast<Stage>().Select(GameTexts.StageOf)).Concat(BreakIds.All.Select(GameTexts.Broken));
			CollectionAssert.IsEmpty(names.Where(name => !Say.Has(name)));
		}
	}
}
