using System;
using System.Collections.Generic;
using System.Linq;
using ITKamianets.Engine.Work;
using Newtonsoft.Json;
using NUnit.Framework;
using UnityEngine;

namespace WebArtWork.Hotel.Tests
{
	/// <summary>Work that the player does with their own hands.</summary>
	public sealed class HandsTests
	{
		static readonly int Day = (int)Hotel.Clock.DayTicks;

		static Hotel New(params string[] team)
		{
			var hotel = new Hotel(new HotelState { StartDate = 20878, Seed = 7, Cash = 2_000_000 });
			foreach (var place in Catalog.Rooms) Assert.IsNull(hotel.Furnish(place.Number));
			Assert.IsNull(hotel.ChoosePlan("pro"));
			foreach (var role in team) Assert.IsNull(hotel.Hire(hotel.Candidates(role)[0]));
			Assert.IsNull(hotel.SetOpen(true));
			return hotel;
		}

		static Booking NextGuest(Hotel hotel)
		{
			for (var i = 0; i < Day * 10; i++)
			{
				hotel.Advance(1);
				if (hotel.TakeGuest() is Booking guest) return guest;
			}
			return null;
		}

		[Test]
		public void Guest_WhoIsServed_IsNotServedTwice_AndDoesNotLeave()
		{
			var hotel = New();
			var guest = NextGuest(hotel);
			Assert.IsNotNull(guest);
			var stage = guest.Stage;
			hotel.Advance(300);
			Assert.AreEqual(stage, guest.Stage, "Somebody else took the guest of the player.");
			Assert.IsTrue(hotel.FinishGuest(1, null));
			Assert.AreNotEqual(stage, guest.Stage);
			Assert.IsNull(hotel.MyGuest);
		}

		[Test]
		public void HandsOff_GivesTheGuestBack()
		{
			var hotel = New();
			var guest = NextGuest(hotel);
			hotel.HandsOff();
			var stage = guest.Stage;
			hotel.Advance(200);
			Assert.AreNotEqual(stage, guest.Stage);
		}

		[Test]
		public void Requests_BringBookings_OnlyWithGoodAnswers_AndNotWithoutEnd()
		{
			var hotel = New();
			var (good, bad) = (0, 0);
			for (var i = 0; i < Hotel.RequestsByHand; i++)
			{
				var request = hotel.NextRequest(ChannelIds.Phone);
				Assert.IsNotNull(request);
				if (request.Room != 0) Assert.IsTrue(hotel.IsFree(request.Room, request.From, request.Nights));
				var booking = hotel.FinishRequest(request, i % 2 == 0 ? 1 : 0.1, null);
				if (booking != null) good++;
				if (i % 2 == 1 && booking != null) bad++;
			}
			Assert.Greater(good, 0);
			Assert.AreEqual(0, bad);
			Assert.IsNull(hotel.NextRequest(ChannelIds.Phone), "A day has only so many requests.");
			hotel.Advance(Day);
			Assert.IsNotNull(hotel.NextRequest(ChannelIds.Phone));
		}

		[Test]
		public void Breakfast_ByHand_IsServedWithoutACook()
		{
			var hotel = New();
			for (var i = 0; i < 4; i++) hotel.FinishBreakfast(1);
			Assert.AreEqual(Hotel.MostPortions, hotel.State.Portions);
			for (var i = 0; i < Day * 8 && hotel.State.Total.Breakfast + hotel.State.Today.Breakfast == 0; i++)
			{
				if (hotel.State.Portions == 0) hotel.FinishBreakfast(1);
				hotel.Advance(1);
			}
			Assert.Greater(hotel.State.Total.Breakfast + hotel.State.Today.Breakfast, 0);
		}

		[Test]
		public void Repair_ByHand_CostsNothing()
		{
			var hotel = New();
			hotel.State.Rooms[2].Broken = BreakIds.Lock;
			var before = hotel.State.Today.Repairs;
			Assert.AreEqual(hotel.State.Rooms[2], hotel.TakeBrokenRoom());
			Assert.IsTrue(hotel.FinishRepair(1, null));
			Assert.IsNull(hotel.State.Rooms[2].Broken);
			Assert.AreEqual(before, hotel.State.Today.Repairs);
		}

		[Test]
		public void CheckedRoom_DoesNotBreak()
		{
			var hotel = New();
			for (var day = 0; day < 40; day++)
			{
				foreach (var room in hotel.State.Rooms) hotel.FinishCheck(room, 1);
				var broken = new Room { Number = 101, Broken = BreakIds.Tap };
				Assert.IsFalse(hotel.FinishCheck(broken, 1), "A room that broke is not checked");
				Assert.AreEqual(0, broken.CheckedDay);
				hotel.Advance(Day);
				Assert.IsTrue(hotel.State.Rooms.All(room => room.Broken == null));
			}
		}

		[Test]
		public void BadCleaning_HasToBeDoneAgain()
		{
			var hotel = New();
			hotel.State.Rooms[0].Cleaning = Cleaning.Dirty;
			hotel.State.Rooms[0].WorkLeft = 30;
			Assert.AreEqual(hotel.State.Rooms[0], hotel.TakeDirtyRoom());
			Assert.IsFalse(hotel.FinishRoom(0.2, null));
			Assert.AreNotEqual(Cleaning.Ready, hotel.State.Rooms[0].Cleaning);
			hotel.TakeDirtyRoom();
			Assert.IsTrue(hotel.FinishRoom(1, null));
			Assert.AreEqual(Cleaning.Ready, hotel.State.Rooms[0].Cleaning);
			Assert.IsTrue(hotel.State.Rooms[0].Care);
		}

		/// <summary>Plays a role by the rules, without the scene.</summary>
		static HotelJob Play(Hotel hotel, string role, int ticks, bool right, Action<HotelJob> look = null)
		{
			var job = new HotelJob(hotel, null, role, 5);
			for (var i = 0; i < ticks; i++)
			{
				if (i % 5 == 0) hotel.Advance(1);
				job.Update(0.2);
				var step = job.Step;
				if (step == null) continue;
				look?.Invoke(job);
				if (job.Asking)
				{
					if (step.Kind == StepKind.Ask) job.Answer(right ? step.Question.Right : (step.Question.Right + 1) % step.Question.Options.Length);
					else
					{
						if (right)
							foreach (var note in HotelJob.Notes)
								while (note <= step.Change - job.Paid) job.Pay(note);
						else job.Pay(10);
						job.GiveChange();
					}
				}
				else if (job.Running) { if (step.Kind != StepKind.Wait && job.Progress >= (step.From + step.To) / 2) job.Press(step.Spot); }
				else if (step.Kind == StepKind.Hold) job.Hold(0.5);
				else if (step.Kind != StepKind.Watch) job.Press(step.Spot);
			}
			hotel.HandsOff();
			return job;
		}

		[Test]
		public void EveryRole_HasWork_AndItsQuestionsHaveDifferentAnswers([Values(RoleIds.Owner, RoleIds.Receptionist, RoleIds.Housekeeper, RoleIds.Cook, RoleIds.Manager, RoleIds.Maintenance)] string role)
		{
			var hotel = New();
			hotel.Advance(Day * 6);
			hotel.State.Rooms[1].Broken = BreakIds.Tap;
			var kinds = new HashSet<string>();
			var job = Play(hotel, role, 12000, true, j =>
			{
				if (j.Skill != null) kinds.Add(j.Skill.Id);
				if (j.Step.Kind == StepKind.Ask) CollectionAssert.AllItemsAreUnique(j.Step.Question.Options);
				// Every place can be found.
				WorkPlaces.Of(j.Step.Spot, j.Step.Index);
			});
			TestContext.WriteLine(role + ": " + job.Done + " tasks, " + string.Join(", ", kinds));
			Assert.Greater(job.Done, 2);
			Assert.Greater(job.AverageQuality, 0.8);
			Assert.IsTrue(role != RoleIds.Owner || kinds.Count >= 7, string.Join(", ", kinds));
			JsonConvert.DeserializeObject<HotelState>(JsonConvert.SerializeObject(hotel.State));
		}

		/// <summary>Working with your own hands never makes it worse than only managing.</summary>
		[Test]
		public void WorkingWell_IsBetter_ThanWorkingBadly()
		{
			var (good, bad) = (New(), New());
			Play(good, RoleIds.Owner, Day * 15, true);
			Play(bad, RoleIds.Owner, Day * 15, false);
			TestContext.WriteLine("good " + good.State.Cash + " " + good.State.Rating + ", bad " + bad.State.Cash + " " + bad.State.Rating);
			Assert.Greater(good.State.Cash, bad.State.Cash);
			Assert.GreaterOrEqual(good.State.Rating, bad.State.Rating);
		}

		/// <summary>Nobody stands inside of furniture or walls to work.</summary>
		[Test]
		public void Places_InARoom_AreInsideOfIt()
		{
			foreach (var room in Catalog.Rooms)
				foreach (var id in new[] { Place.Bed, Place.Bath, Place.Shower, Place.Wardrobe, Place.Floor, Place.Radiator })
				{
					var place = WorkPlaces.Of(id, room.Number);
					var rect = HotelPlan.RoomRect(room.Number);
					Assert.IsTrue(rect.Contains(new Vector2(place.Stand.x, place.Stand.z)), room.Number + " " + id);
					Assert.AreEqual(room.Floor, place.FloorOf);
				}
		}
	}
}
