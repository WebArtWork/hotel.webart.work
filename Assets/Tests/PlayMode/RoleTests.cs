#if UNITY_EDITOR
// AutoWorker, which these tests work with, is only there in the Editor.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ITKamianets.Engine.Character;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.Work;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace WebArtWork.Hotel.Tests
{
	/// <summary>Working in a role in the real scene, in first person.</summary>
	public sealed partial class GameTests
	{
		static readonly string[] AllRoles = { RoleIds.Owner, RoleIds.Receptionist, RoleIds.Housekeeper, RoleIds.Cook, RoleIds.Manager, RoleIds.Maintenance, RoleIds.Guide, RoleIds.Accountant, RoleIds.Marketing };

		/// <summary>How many tasks a role has in one shift at least: the walk, the books and the post are once a day.</summary>
		static int Tasks(string role) => role == RoleIds.Owner ? 6 : role == RoleIds.Guide || role == RoleIds.Accountant || role == RoleIds.Marketing ? 1 : 3;

		/// <summary>Every task of a role once: its texts fit, its questions stand on the screen, and it has an end.</summary>
		[UnityTest]
		public IEnumerator Role_IsWorked([ValueSource(nameof(AllRoles))] string role, [Values(Language.English, Language.Ukrainian)] Language language)
		{
			_game.ChooseLanguage(language);
			yield return Grown(6);
			foreach (var employee in _game.Hotel.State.Team.ToList()) _game.Hotel.LetGo(employee.Id);
			_game.Hotel.State.Rooms[1].Broken = BreakIds.Tap;
			_game.Hotel.State.Rooms[4].Cleaning = Cleaning.Dirty;
			_game.Hotel.State.Rooms[4].WorkLeft = 30;
			yield return Press("Work");
			CheckTexts("Work", language);
			if (role == RoleIds.Owner) yield return Shot("70-work-" + language);
			yield return Press("Begin " + role);
			Assert.IsTrue(_game.Play.Playing);
			Assert.IsFalse(_game.Play.Overhead.enabled);
			var seen = new HashSet<string>();
			var time = Time.timeScale;
			Time.timeScale = 8f;
			object before = null;
			for (var frame = 0; frame < 2500 && _game.Play.Job.Done < Tasks(role); frame++)
			{
				_now += 120;
				yield return null;
				var step = _game.Play.Job.Step;
				if (step != null && _game.Play.Job.Asking && step != before)
				{
					yield return null;
					before = step;
					if (seen.Add("? " + step.Text))
					{
						CheckTexts(role + ", " + step.Text, language);
						yield return Shot("71-" + role + "-" + seen.Count.ToString("00") + "-ask-" + language);
					}
				}
				else if (step != null && _game.Play.Focus != null && !_game.Play.Job.Running && seen.Add(step.Text))
				{
					yield return null;
					CheckTexts(role + ", " + step.Text, language);
					yield return Shot("71-" + role + "-" + seen.Count.ToString("00") + "-" + step.Spot + "-" + language);
				}
				AutoWorker.Work(_game.Play);
			}
			Time.timeScale = time;
			Assert.GreaterOrEqual(_game.Play.Job.Done, Tasks(role), role + " did too little: " + _game.Play.Job.Waiting + " " + _game.Play.Job.Step?.Text);
			for (var i = 0; i < 400 && !_game.Play.CanTakeDevice; i++)
			{
				AutoWorker.Work(_game.Play);
				yield return null;
			}
			yield return Press("TakeDevice");
			foreach (var app in RoleDevices.AppsOf(role))
			{
				yield return Press("App " + app);
				Assert.AreEqual(app, _screens.App);
				CheckTexts(role + ", " + app, language);
				yield return Shot("72-" + role + "-" + app + "-" + language);
			}
			Assert.AreEqual(role == RoleIds.Owner, Find("Program edudb") != null, "Only the owner has every program.");
			_screens.OpenApp(null);
			yield return null;
			yield return Press("EndWork");
			Assert.IsFalse(_game.Play.Playing);
			Assert.IsTrue(_game.Play.Overhead.enabled);
			CheckTexts("Summary", language);
			yield return Shot("73-" + role + "-" + language);
			yield return Press("Close");
			Assert.IsNotNull(Find("Work"));
		}

		/// <summary>The most important work: a guest comes in and gets a key, another one gives it back.</summary>
		[UnityTest]
		public IEnumerator Receptionist_ServesGuests([Values(Language.English, Language.Ukrainian)] Language language)
		{
			_game.ChooseLanguage(language);
			yield return Grown(6);
			foreach (var employee in _game.Hotel.State.Team.ToList()) _game.Hotel.LetGo(employee.Id);
			_game.Work(RoleIds.Receptionist);
			Time.timeScale = 8f;
			var seen = new HashSet<string>();
			var hotel = _game.Hotel;
			for (var frame = 0; frame < 6000 && (hotel.Learned(Skills.CheckIn) < 2 || hotel.Learned(Skills.CheckOut) < 1); frame++)
			{
				var job = _game.Play.Job;
				var desk = job.Skill == Skills.CheckIn || job.Skill == Skills.CheckOut;
				_now += desk ? 120 : 1500;
				yield return null;
				var step = job.Step;
				if (desk && step != null && !job.Running && (job.Asking || _game.Play.Focus != null) && seen.Add(job.Asking + step.Kind.ToString() + step.Text))
				{
					yield return null;
					yield return null;
					CheckTexts(step.Text, language);
					if (step.Spot == Place.Guest && hotel.MyGuest != null)
					{
						// Nobody talks to an empty hall: the guest stands there and is in the picture.
						var person = _game.People.Of(hotel.MyGuest.Id);
						yield return Shot("75-guest-" + language);
						Assert.IsTrue(person.GetComponentsInChildren<Renderer>().Any(r => r.enabled && r.isVisible), "The guest is not seen: " + step.Text + ", at " + person.transform.position + ", body " + person.Body.gameObject.activeSelf + ", unseen " + person.Unseen + ", at the desk " + _game.People.IsAtDesk(hotel.MyGuest.Id));
					}
					yield return Shot("74-desk-" + seen.Count.ToString("00") + "-" + step.Kind + "-" + language);
				}
				AutoWorker.Work(_game.Play);
			}
			Time.timeScale = 1f;
			Assert.GreaterOrEqual(hotel.Learned(Skills.CheckIn), 2);
			Assert.GreaterOrEqual(hotel.Learned(Skills.CheckOut), 1);
			_game.FinishWork();
		}

		/// <summary>Walks with the real body through the real walls.</summary>
		IEnumerator Walk(params Vector3[] way)
		{
			var motor = _game.Play.Motor;
			foreach (var to in way)
			{
				var left = 0f;
				for (var i = 0; i < 900; i++)
				{
					var away = to - motor.transform.position;
					left = new Vector2(away.x, away.z).magnitude;
					if (left < 0.12f) break;
					away.y = 0f;
					motor.SetCommand(new CharacterCommand { Move = away.normalized });
					yield return null;
				}
				Assert.Less(left, 0.15f, "Stuck at " + motor.transform.position + " on the way to " + to);
			}
		}

		[UnityTest]
		public IEnumerator EveryPlace_CanBeReachedOnFoot()
		{
			yield return Grown(1);
			_game.Work(RoleIds.Owner);
			yield return null;
			UnityEngine.Object.FindFirstObjectByType<ITKamianets.Engine.CharacterView.CharacterViewControls>().enabled = false;
			Time.timeScale = 3f;
			const float corridor = 1.1f;
			foreach (var id in new[] { Place.Computer, Place.Keys, Place.Linen, Place.Buffet, Place.Fridge, Place.Stove, Place.Office, Place.Tools }) Free(WorkPlaces.Of(id));
			yield return Walk(new Vector3(2.4f, 0f, -2f), new Vector3(2.4f, 0f, corridor), WorkPlaces.Of(Place.Keys).Stand, new Vector3(0.8f, 0f, 0.7f));
			yield return Walk(new Vector3(-0.3f, 0f, 0.35f), WorkPlaces.Of(Place.Computer).Stand, WorkPlaces.Of(Place.Phone).Stand, new Vector3(-3.4f, 0f, 0.6f), WorkPlaces.Of(Place.Stove).Stand, WorkPlaces.Of(Place.Coffee).Stand, WorkPlaces.Of(Place.Buffet).Stand, WorkPlaces.Of(Place.Table).Stand, WorkPlaces.Of(Place.Fridge).Stand);
			yield return Walk(new Vector3(-7.7f, 0f, corridor));
			foreach (var number in new[] { 101, 102, 103 }) yield return Visit(number);
			yield return Walk(WorkPlaces.Of(Place.Linen).Stand, new Vector3(5.5f, 0f, corridor), WorkPlaces.Of(Place.Office).Stand, new Vector3(5.5f, 0f, corridor), WorkPlaces.Of(Place.Tools).Stand, new Vector3(5.6f, 0f, 6.1f), new Vector3(HotelPlan.StairX, 0f, 6.1f));
			yield return Walk(new Vector3(HotelPlan.StairX, 0f, corridor));
			Assert.AreEqual(1, _game.Play.Floor, "The stairs lead up.");
			foreach (var number in new[] { 201, 202, 203, 204, 205, 206, 207 }) yield return Visit(number);
			var linen = WorkPlaces.Of(Place.Linen, 1).Stand;
			yield return Walk(new Vector3(linen.x, linen.y, corridor), linen, new Vector3(linen.x, linen.y, corridor));
			yield return Walk(new Vector3(HotelPlan.StairX, 0f, corridor), new Vector3(HotelPlan.StairX, 0f, 6.1f));
			Assert.AreEqual(0, _game.Play.Floor, "And down.");
			Time.timeScale = 1f;
			_game.FinishWork();
		}

		IEnumerator Visit(int number)
		{
			const float corridor = 1.1f;
			var door = WorkPlaces.Of(Place.Door, number).Stand;
			door.z = corridor;
			var rect = HotelPlan.RoomRect(number);
			var half = rect.width / 2f;
			var inside = HotelPlan.InRoom(number, -half + 1.1f, -rect.height / 2f + 0.75f, 0f).At;
			yield return Walk(new Vector3(door.x, 0f, corridor), inside);
			foreach (var id in new[] { Place.Wardrobe, Place.Floor, Place.Radiator, Place.Bed }) yield return Walk(WorkPlaces.Of(id, number).Stand);
			yield return Walk(HotelPlan.InRoom(number, -half + 0.45f, rect.height / 2f - 2.1f, 0f).At, WorkPlaces.Of(Place.Bath, number).Stand, WorkPlaces.Of(Place.Shower, number).Stand);
			yield return Walk(HotelPlan.InRoom(number, -half + 0.45f, rect.height / 2f - 2.1f, 0f).At, inside, new Vector3(door.x, 0f, corridor));
		}

		static void Free(WorkPlace place)
		{
			Physics.SyncTransforms();
			var from = place.Stand + Vector3.up * 0.35f;
			var hit = Physics.OverlapCapsule(from, place.Stand + Vector3.up * 1.4f, 0.22f).FirstOrDefault(c => c.GetComponentInParent<CharacterMotor>() == null);
			Assert.IsNull(hit, place.Id + " stands in something at " + (hit == null ? Vector3.zero : hit.bounds.center));
		}

		[UnityTest]
		public IEnumerator Pause_AndClosedHotel_WhileWorking()
		{
			yield return Grown(1);
			_game.Do(hotel => hotel.SetOpen(false));
			_game.Work(RoleIds.Receptionist);
			yield return null;
			yield return null;
			Assert.IsNull(_game.Play.Job.Step);
			StringAssert.Contains("closed", _game.Play.Job.Waiting);
			_game.Play.Paused = true;
			yield return null;
			yield return null;
			yield return Press("KeepWorking");
			Assert.IsFalse(_game.Play.Paused);
			_game.Work(RoleIds.Owner);
			yield return null;
			yield return Press("OpenDoors");
			Assert.IsTrue(_game.Hotel.State.Open);
			_game.FinishWork();
		}
	}
}
#endif
