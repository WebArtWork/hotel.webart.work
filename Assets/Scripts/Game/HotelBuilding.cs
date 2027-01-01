using System;
using UnityEngine;

namespace WebArtWork.Hotel
{
	/// <summary>One room in the scene: what is in it, and the plate that shows how it is.</summary>
	[Serializable]
	public sealed class RoomView
	{
		public int Number;
		/// <summary>Furniture; an empty room has the other one.</summary>
		public GameObject Furnished, Empty;
		/// <summary>Bumps under the blanket.</summary>
		public GameObject Sleepers;
		/// <summary>A pile of towels and a crumpled bed.</summary>
		public GameObject Mess;
		public Renderer Plate;
		public Light Lamp;
		/// <summary>The furniture of the game, which a design of VRoom takes the place of.</summary>
		public GameObject Set;
	}

	/// <summary>The building: two floors of which one is looked at.</summary>
	public sealed class HotelBuilding : MonoBehaviour
	{
		/// <summary>Shown only for the lower or only for the upper floor.</summary>
		public GameObject[] LowerOnly = new GameObject[0], UpperOnly = new GameObject[0];
		public RoomView[] Rooms = new RoomView[0];
		public Material Ready, Dirty, Cleaning, Broken, Unused;

		/// <summary>High walls, doors and ceilings, which only somebody inside needs, and everything to bump into.</summary>
		public GameObject Inside;
		/// <summary>The same inside of the furniture of a room, which goes when a design of VRoom comes.</summary>
		public GameObject[] InsideParts = new GameObject[0];

		public int Floor { get; private set; }
		public bool IsInside { get; private set; }

		public void Look(int floor)
		{
			Floor = floor;
			// Whoever is inside needs both floors: the upper one is the ceiling.
			foreach (var thing in LowerOnly) thing.SetActive(floor == 0 && !IsInside);
			foreach (var thing in UpperOnly) thing.SetActive(floor == 1 || IsInside);
		}

		public void GoInside(bool inside)
		{
			IsInside = inside;
			Inside.SetActive(inside);
			foreach (var part in InsideParts) part.SetActive(inside);
			Look(Floor);
		}

		/// <summary>Whether somebody at this height can be seen from above.</summary>
		public bool Sees(Vector3 at) => IsInside || (Floor == 1 ? at.y > HotelPlan.FloorHeight * 0.5f || at.z < HotelPlan.Front - 0.2f : at.y < HotelPlan.FloorHeight * 0.6f);

		public RoomView Find(int number) => Array.Find(Rooms, room => room.Number == number);

		public void Show(Hotel hotel)
		{
			var hour = hotel.ClockHours;
			var night = hour >= 23 || hour < 7;
			foreach (var view in Rooms)
			{
				var room = hotel.RoomOf(view.Number);
				var guest = room == null ? null : hotel.GuestIn(view.Number);
				Set(view.Furnished, room != null);
				Set(view.Empty, room == null);
				Set(view.Sleepers, guest != null && night);
				Set(view.Mess, room != null && room.Cleaning != WebArtWork.Hotel.Cleaning.Ready && guest == null);
				var look = room == null ? Unused : room.Broken != null ? Broken : room.Cleaning == WebArtWork.Hotel.Cleaning.Dirty ? Dirty : room.Cleaning == WebArtWork.Hotel.Cleaning.InWork ? Cleaning : Ready;
				if (view.Plate.sharedMaterial != look) view.Plate.sharedMaterial = look;
				// Light in the window tells that somebody is at home.
				view.Lamp.enabled = IsInside && room != null && (hour >= 18 || hour < 8) || guest != null && (hour >= 18 && hour < 23 || hour >= 7 && hour < 8);
			}
		}

		static void Set(GameObject thing, bool on)
		{
			if (thing.activeSelf != on) thing.SetActive(on);
		}
	}
}
