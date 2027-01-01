using System.Collections.Generic;
using ITKamianets.Engine.People;
using ITKamianets.Engine.SimUi;
using UnityEngine;

namespace WebArtWork.Hotel
{
	/// <summary>Everybody who is seen. It only looks at the hotel: a person who walks slowly changes nothing in the rules.</summary>
	public sealed class PeopleView : MonoBehaviour
	{
		sealed class Actor
		{
			public PersonView Person;
			public Spot Spot;
			public bool Walks;
			/// <summary>Not to be seen where they are: far down the street, or asleep.</summary>
			public bool Away;

			public void Put(Spot spot)
			{
				Spot = spot;
				Walks = false;
				Person.Place(spot.At, spot.Yaw);
			}

			public void Go(Spot spot)
			{
				if (Walks || (spot.At - Spot.At).sqrMagnitude < 0.01f) return;
				var way = HotelPlan.Way(Spot, spot);
				Spot = spot;
				Walks = true;
				Person.Working = false;
				Person.Walk(() =>
				{
					Walks = false;
					Person.Face(spot.Yaw);
				}, way);
			}
		}

		sealed class Party
		{
			public long Id;
			public readonly List<Actor> People = new List<Actor>();
			public bool WasAtDesk;
			public bool Leaves;
		}

		public static readonly Dictionary<string, Color> Uniforms = new Dictionary<string, Color>
		{
			[RoleIds.Receptionist] = CrmTheme.Hex(0x876A35), [RoleIds.Housekeeper] = CrmTheme.Hex(0x5E7865), [RoleIds.Cook] = CrmTheme.Hex(0xE9E0CF),
			[RoleIds.Manager] = CrmTheme.Hex(0x36465C), [RoleIds.Maintenance] = CrmTheme.Hex(0xC9673F), [RoleIds.Owner] = CrmTheme.Hex(0x2B2A2E),
			[RoleIds.Guide] = CrmTheme.Hex(0x3F7F8C), [RoleIds.Accountant] = CrmTheme.Hex(0x5B5F66), [RoleIds.Marketing] = CrmTheme.Hex(0x8A4A7A),
		};

		HotelGame _game;
		readonly Dictionary<string, Actor> _staff = new Dictionary<string, Actor>();
		readonly List<Party> _parties = new List<Party>();
		readonly List<string> _gone = new List<string>();
		readonly List<NameTag> _tags = new List<NameTag>();

		public IReadOnlyList<NameTag> Tags => _tags;

		public void Begin(HotelGame game) => _game = game;

		Actor Make(int look, bool staff, Color work)
		{
			var person = Instantiate(_game.PersonPrefab, transform);
			person.Dress(_game.Basis, look, staff, work);
			person.Speed = 3.1f;
			return new Actor { Person = person };
		}

		/// <summary>After time away everybody stands where they belong at once.</summary>
		public void Clear()
		{
			foreach (var party in _parties)
				foreach (var actor in party.People) Destroy(actor.Person.gameObject);
			_parties.Clear();
			foreach (var actor in _staff.Values) Destroy(actor.Person.gameObject);
			_staff.Clear();
			_tags.Clear();
		}

		public void Show()
		{
			_tags.Clear();
			Guests();
			Staff();
			foreach (var party in _parties)
				foreach (var actor in party.People) Hide(actor);
			foreach (var actor in _staff.Values) Hide(actor);
		}

		void Hide(Actor actor) => actor.Person.Hide(actor.Away && !actor.Walks || !_game.Building.Sees(actor.Person.transform.position) || _game.Play.Playing && (actor.Person.transform.position - _game.Play.Motor.transform.position).magnitude < RolePlay.NearPerson);

		/// <summary>The first person of a party, for whoever wants to look at them.</summary>
		public PersonView Of(long booking)
		{
			var party = _parties.Find(p => p.Id == booking);
			return party == null || party.People.Count == 0 ? null : party.People[0].Person;
		}

		/// <summary>The guest stands at the desk and does not walk any more.</summary>
		public bool IsAtDesk(long booking)
		{
			var party = _parties.Find(p => p.Id == booking);
			return party != null && party.People.Count > 0 && !party.People[0].Walks && (party.People[0].Spot.At - HotelPlan.Line(0).At).sqrMagnitude < 0.01f;
		}

		// ---- Guests ----

		void Guests()
		{
			var hotel = _game.Hotel;
			// Whoever the player serves stands first.
			var mine = hotel.MyGuest;
			var line = mine == null ? 0 : 1;
			foreach (var booking in hotel.State.Bookings)
			{
				if (booking.Stage != Stage.Waiting && booking.Stage != Stage.Staying && booking.Stage != Stage.Leaving) continue;
				var party = _parties.Find(p => p.Id == booking.Id) ?? Come(booking);
				var atDesk = booking.Stage != Stage.Staying;
				if (atDesk) party.WasAtDesk = false;
				for (var i = 0; i < party.People.Count; i++)
				{
					var actor = party.People[i];
					// Everybody passes the desk before the room, also when the key was given while they were still in the street.
					if (atDesk) actor.Away = false;
					if (atDesk) actor.Go(Beside(HotelPlan.Line(booking == mine ? 0 : line), i));
					else Live(actor, booking, i);
				}
				if (!atDesk) continue;
				if (party.People.Count > 0 && !party.People[0].Walks && booking.Stage == Stage.Waiting) _tags.Add(new NameTag(party.People[0].Person.transform, ITKamianets.Engine.Language.Say.It(booking.Name), hotel.State.Tick - booking.Since > booking.Patience * 0.6));
				if (booking != mine) line++;
			}
			for (var i = _parties.Count - 1; i >= 0; i--)
			{
				var party = _parties[i];
				var booking = hotel.Find(party.Id);
				if (booking != null && (booking.Stage == Stage.Waiting || booking.Stage == Stage.Staying || booking.Stage == Stage.Leaving)) continue;
				var here = false;
				foreach (var actor in party.People)
				{
					var street = HotelPlan.Street(party.Id % 2 == 0);
					actor.Away = true;
					actor.Go(street);
					here |= actor.Walks || (actor.Spot.At - street.At).sqrMagnitude > 0.01f;
				}
				if (here) continue;
				foreach (var actor in party.People) Destroy(actor.Person.gameObject);
				_parties.RemoveAt(i);
			}
		}

		static Spot Beside(Spot spot, int index) => index == 0 ? spot : new Spot(spot.At + new Vector3(index * 0.62f, 0f, -0.12f * index), spot.Yaw, spot.Floor, spot.Out);

		Party Come(Booking booking)
		{
			var party = new Party { Id = booking.Id };
			for (var i = 0; i < Mathf.Min(booking.People, 3); i++)
			{
				var actor = Make((int)(booking.Id * 5 + i * 3) % 97, false, Color.white);
				actor.Put(booking.Stage == Stage.Waiting && _game.Hotel.State.Tick - booking.Since < 5 ? HotelPlan.Street(booking.Id % 2 == 1) : booking.Stage == Stage.Staying ? InRoom(booking, i) : Beside(HotelPlan.Line(0), i));
				party.People.Add(actor);
			}
			_parties.Add(party);
			return party;
		}

		/// <summary>On the free floor between the bed and the door: not on the bed and not behind the wall of the bathroom.</summary>
		static Spot InRoom(Booking booking, int index) => HotelPlan.InRoom(booking.Room, index == 0 ? -0.3f : index == 1 ? -0.75f : -1.25f, index == 1 ? -0.75f : -0.15f, index == 1 ? 60f : 180f);

		/// <summary>A day of a guest: breakfast, the town, the room, sleep.</summary>
		void Live(Actor actor, Booking booking, int index)
		{
			var hotel = _game.Hotel;
			var hour = hotel.ClockHours;
			var morning = hotel.Day > booking.From;
			var mood = (int)((booking.Id * 7 + hotel.Day * 3) % 10);
			actor.Away = false;
			if (morning && hour >= 8 && hour < 9.5 && hotel.Here(RoleIds.Cook) > 0 && mood < 7) actor.Go(HotelPlan.Table((int)(booking.Id * 2 % 6) + index));
			else if (hour >= (morning ? 10 : 16) + mood * 0.1 && hour < 18 + mood * 0.35 && mood < 8)
			{
				actor.Away = true;
				actor.Go(HotelPlan.Street(booking.Id % 2 == 0));
			}
			else
			{
				// Asleep: the blanket shows it.
				actor.Away = hour >= 23 || hour < 7;
				actor.Go(InRoom(booking, index));
			}
		}

		// ---- The team ----

		void Staff()
		{
			var hotel = _game.Hotel;
			var next = hotel.NextToClean();
			var cleaning = next != null && next.Cleaning == Cleaning.InWork ? next : null;
			_gone.Clear();
			_gone.AddRange(_staff.Keys);
			var desk = 0;
			var kitchen = 0;
			var cleaners = 0;
			foreach (var employee in hotel.PeopleHere)
			{
				var actor = Worker(employee.Id, employee.Look, employee.RoleId);
				_tags.Add(new NameTag(actor.Person.transform, ITKamianets.Engine.Language.Say.It(employee.Name)));
				switch (employee.RoleId)
				{
					case RoleIds.Receptionist: Do(actor, HotelPlan.Desk(desk++), hotel.State.AtDesk != 0); break;
					case RoleIds.Cook: Do(actor, HotelPlan.Kitchen(kitchen++), hotel.ClockHours < 11); break;
					case RoleIds.Manager: Do(actor, HotelPlan.Office, hotel.State.Open); break;
					case RoleIds.Housekeeper:
						if (cleaning != null) Do(actor, HotelPlan.InRoom(cleaning.Number, -0.9f - cleaners * 0.5f, 0.3f + cleaners, 90f), true);
						else Do(actor, HotelPlan.Waiting(cleaners), false);
						cleaners++;
						break;
					case RoleIds.Guide: Do(actor, HotelPlan.Others(0), false); break;
					case RoleIds.Accountant: Do(actor, HotelPlan.Others(1), false); break;
					case RoleIds.Marketing: Do(actor, HotelPlan.Others(2), false); break;
					default:
						var broken = hotel.State.Rooms.Find(room => room.Broken != null);
						if (broken != null) Do(actor, HotelPlan.InRoom(broken.Number, -1.6f, -0.9f, -90f), true);
						else Do(actor, HotelPlan.Waiting(3), false);
						break;
				}
			}
			var owner = Worker(RoleIds.Owner, 11, RoleIds.Owner);
			if (_game.Play.IsOwner)
			{
				// The player is the owner: nobody meets themselves, and nobody looks for a way for them.
				if (owner.Walks) owner.Put(HotelPlan.Owner);
			}
			else if (hotel.OwnerAtDesk) Do(owner, HotelPlan.Desk(0), true);
			else if (cleaning != null && hotel.Here(RoleIds.Housekeeper) == 0 && !hotel.OwnerIsTired) Do(owner, HotelPlan.InRoom(cleaning.Number, -0.9f, 0.3f, 90f), true);
			else Do(owner, HotelPlan.Owner, false);
			owner.Person.Tired = hotel.OwnerIsTired;
			owner.Away = _game.Play.IsOwner;

			foreach (var id in _gone)
			{
				var actor = _staff[id];
				var street = HotelPlan.Street(true);
				actor.Away = true;
				actor.Go(street);
				if (actor.Walks || (actor.Spot.At - street.At).sqrMagnitude > 0.01f) continue;
				Destroy(actor.Person.gameObject);
				_staff.Remove(id);
			}
		}

		Actor Worker(string id, int look, string role)
		{
			_gone.Remove(id);
			if (_staff.TryGetValue(id, out var actor))
			{
				actor.Away = false;
				return actor;
			}
			actor = _staff[id] = Make(look, true, Uniforms[role]);
			actor.Put(role == RoleIds.Owner ? HotelPlan.Owner : HotelPlan.Street(true));
			return actor;
		}

		static void Do(Actor actor, Spot spot, bool works)
		{
			actor.Go(spot);
			actor.Person.Working = works && !actor.Walks;
		}
	}
}
