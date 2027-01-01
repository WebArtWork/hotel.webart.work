using System;
using System.Collections.Generic;
using ITKamianets.Engine.Character;
using ITKamianets.Engine.CharacterView;
using ITKamianets.Engine.Input;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.TopDown;
using ITKamianets.Engine.Work;
using UnityEngine;

namespace WebArtWork.Hotel
{
	/// <summary>What the player did in one shift.</summary>
	public sealed class ShiftSummary
	{
		public string RoleId;
		public int Tasks;
		public double Quality;
		public List<Skill> Mastered;
	}

	/// <summary>
	/// The player inside the hotel: changes between the view from above and first person, finds what the player looks at and passes
	/// presses to the <see cref="HotelJob"/>. Walking and looking are the Character View constructor's.
	/// </summary>
	public sealed class RolePlay : MonoBehaviour
	{
		const float LookAngle = 24f;
		/// <summary>So near nobody is walked through with open eyes.</summary>
		public const float NearPerson = 0.62f;

		public HotelGame Game;
		public CharacterMotor Motor;
		public CharacterViewCamera View;
		public OverheadCamera Overhead;
		public Camera Lens;
		/// <summary>In the order of <see cref="Item"/>.</summary>
		public GameObject[] Items = new GameObject[0];

		public HotelJob Job { get; private set; }
		public string RoleId { get; private set; }
		public bool Playing => Job != null;
		public bool IsOwner => RoleId == RoleIds.Owner;
		/// <summary>A menu is open over the shift.</summary>
		public bool Paused { get; set; }
		/// <summary>The player looks at the phone or the tablet: nobody walks, but the hotel goes on.</summary>
		public bool OnDevice { get; set; }
		public bool CanTakeDevice => Playing && !Paused && !Job.Running && !Job.Asking;
		/// <summary>The place that is worked at when the player presses now.</summary>
		public WorkPlace? Focus { get; private set; }
		/// <summary>The place of the step, wherever the player is.</summary>
		public WorkPlace? Target => Playing && Job.Step is JobStep step ? PlaceOf(step) : (WorkPlace?)null;
		public int Floor => Motor.transform.position.y > HotelPlan.FloorHeight * 0.5f ? 1 : 0;
		/// <summary>Nothing was done for a while: the player may have forgotten what comes next.</summary>
		public bool Stuck => Playing && Job.Step != null && !Job.Running && !Job.Asking && _idle > (Job.Help == Help.Alone ? 15f : 8f);
		/// <summary>The next place is marked.</summary>
		public bool Guided => Playing && (Job.Help == Help.Tell || Stuck);

		/// <summary>What the player thinks: the next step while they are new, or why there is nothing to do. The devices only show the business.</summary>
		public (string Title, string Text)? Thought
		{
			get
			{
				if (!Playing || Paused || OnDevice || Job.Asking || Job.Running) return null;
				if (Job.Step == null) return string.IsNullOrEmpty(Job.Waiting) ? ((string, string)?)null : (Say.It("You think"), Job.Waiting);
				return Guided ? (Job.Step.Text, Job.Step.Tip) : ((string, string)?)null;
			}
		}

		public event Action Started;
		public event Action<ShiftSummary> Ended;

		float _overheadView, _overheadNear, _idle;
		bool _held;
		JobStep _idleStep;

		WorkPlace PlaceOf(JobStep step) => WorkPlaces.Of(step.Spot, step.Index, Game.Hotel.RoomOf(step.Index)?.Design != null);

		public void Begin(string roleId)
		{
			if (Playing) End();
			RoleId = roleId;
			Job = new HotelJob(Game.Hotel, Game, roleId, unchecked((int)(Game.Hotel.State.Tick * 397 + Game.Hotel.State.Seed))) { IsAtDesk = Game.People.IsAtDesk };
			_idle = 0f;
			(_overheadView, _overheadNear) = (Lens.fieldOfView, Lens.nearClipPlane);
			Overhead.enabled = false;
			Lens.nearClipPlane = 0.05f;
			Game.Building.GoInside(true);
			Motor.gameObject.SetActive(true);
			var start = StartOf(roleId);
			Motor.Teleport(start.Stand, 0f);
			View.Target = Motor;
			View.enabled = true;
			LookAt(start.At);
			Paused = OnDevice = false;
			Started?.Invoke();
			Show();
		}

		static WorkPlace StartOf(string roleId)
		{
			switch (roleId)
			{
				case RoleIds.Receptionist: return WorkPlaces.Of(Place.Computer);
				case RoleIds.Housekeeper: return WorkPlaces.Of(Place.Linen);
				case RoleIds.Cook: return WorkPlaces.Of(Place.Buffet);
				case RoleIds.Manager: return WorkPlaces.Of(Place.Office);
				case RoleIds.Maintenance: return WorkPlaces.Of(Place.Tools);
				case RoleIds.Guide:
				case RoleIds.Accountant:
				case RoleIds.Marketing: return WorkPlaces.Of(Place.Office);
				// The owner comes in from the street and sees the desk.
				default: return new WorkPlace(Place.Guest, 0, HotelPlan.DeskAt + Vector3.up * 1.2f, new Vector3(2.4f, 0f, -3.6f));
			}
		}

		public void End()
		{
			if (!Playing) return;
			var summary = new ShiftSummary { RoleId = RoleId, Tasks = Job.Done, Quality = Job.AverageQuality, Mastered = Job.Mastered };
			Game.Hotel.HandsOff();
			Job = null;
			RoleId = null;
			Focus = null;
			Paused = OnDevice = false;
			View.enabled = false;
			Motor.gameObject.SetActive(false);
			Game.Building.GoInside(false);
			foreach (var item in Items)
				if (item != null) item.SetActive(false);
			EngineInput.Default.PlayerEnabled = true;
			(Lens.fieldOfView, Lens.nearClipPlane) = (_overheadView, _overheadNear);
			Overhead.enabled = true;
			Overhead.Snap();
			Ended?.Invoke(summary);
		}

		// ---- The hands of the player ----

		/// <summary>One press on what the player looks at, or stops the running needle.</summary>
		public void Act()
		{
			if (!Playing || Job.Step == null) return;
			_idle = 0f;
			if (Job.Running || Focus != null) Job.Press(Job.Step.Spot);
		}

		/// <summary>Keeps the button down for this frame; the real buttons do the same.</summary>
		public void HoldNow() => _held = true;

		/// <summary>Puts the player in front of a place, looking at it.</summary>
		public void GoTo(WorkPlace place)
		{
			Motor.Teleport(place.Stand, 0f);
			LookAt(place.At);
		}

		public void LookAt(Vector3 point)
		{
			var turn = Quaternion.LookRotation(point - (Motor.transform.position + Vector3.up * Motor.Settings.StandingEyeHeight)).eulerAngles;
			View.SetLook(turn.y, Mathf.DeltaAngle(0f, turn.x));
		}

		void Update()
		{
			if (!Playing) return;
			if (!Paused)
			{
				Job.Update(Time.deltaTime);
				if (_idleStep != Job.Step) _idle = 0f;
				_idleStep = Job.Step;
				_idle += Time.deltaTime;
			}
			var input = EngineInput.Default;
			var walking = !Paused && !OnDevice && !Job.Asking;
			var pressed = false;
			if (input.PlayerEnabled != walking) input.PlayerEnabled = walking;
			else if (walking)
			{
				pressed = input.Player.Interact.WasPressedThisFrame() || input.Player.Primary.WasPressedThisFrame();
				_held |= input.Player.Interact.IsPressed() || input.Player.Primary.IsPressed();
			}
			Focus = walking && Target is WorkPlace target && IsSeen(target) ? target : (WorkPlace?)null;
			if (pressed) Act();
			if (_held && Focus != null && Job.Step?.Kind == StepKind.Hold)
			{
				Job.Hold(Time.deltaTime);
				_idle = 0f;
			}
			_held = false;
			// Nobody falls out of the world for ever.
			if (Motor.transform.position.y < -3f) GoTo(StartOf(RoleId));
			Show();
		}

		bool IsSeen(WorkPlace place)
		{
			var away = place.Stand - Motor.transform.position;
			return Mathf.Abs(away.y) < 1f && new Vector2(away.x, away.z).magnitude <= place.Reach && Vector3.Angle(Lens.transform.forward, place.At - Lens.transform.position) < LookAngle;
		}

		void Show()
		{
			var hand = Job.Step?.Hand ?? Item.None;
			for (var i = 0; i < Items.Length; i++)
				if (Items[i] != null && Items[i].activeSelf != (i == (int)hand)) Items[i].SetActive(i == (int)hand);
		}
	}
}
