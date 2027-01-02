using System.Collections.Generic;
using UnityEngine;

namespace WebArtWork.Hotel
{
	/// <summary>A spot where somebody stands, and the way from it to the corridor of its floor.</summary>
	public readonly struct Spot
	{
		public readonly Vector3 At;
		public readonly float Yaw;
		public readonly int Floor;
		/// <summary>From the spot to the corridor.</summary>
		public readonly Vector3[] Out;

		public Spot(Vector3 at, float yaw, int floor, params Vector3[] way) { At = at; Yaw = yaw; Floor = floor; Out = way; }
	}

	/// <summary>
	/// Where everything in the building is, in metres; x to the right, z to the back. The scene is built from these numbers and people
	/// walk by them. Both floors have a corridor from side to side; the stair stands at the back on the right.
	/// </summary>
	public static class HotelPlan
	{
		public const float HalfWidth = 9f, Front = -5f, Back = 6.5f, FloorHeight = 3.1f;
		/// <summary>The corridor, and its middle where people walk.</summary>
		public const float CorridorFrom = 0.4f, CorridorTo = 2f, Corridor = 1.2f;
		public const float RoomWidth = 4.5f;
		/// <summary>Walls between the rooms are low, so the camera sees into every room.</summary>
		public const float InnerWall = 1.15f;
		/// <summary>The stair goes up from the back to the front.</summary>
		public const float StairX = 6.9f, StairHalf = 0.75f, StairLow = 5.7f, StairHigh = 2f;
		public const int Floors = 2;
		const float PassX = 8.4f, LobbyX = 2.6f, DoorX = 2.6f;

		static float Height(int floor) => floor * FloorHeight;

		/// <summary>The floors that somebody drew in VRoom; null where the hotel has its own walls.</summary>
		public static readonly FloorPlan[] Designs = new FloorPlan[Floors];

		static Vector3 Up(Vector2 point, int floor) => new Vector3(point.x, Height(floor), point.y);

		/// <summary>A place moved to the free floor of the design that stands there.</summary>
		public static Vector3 Free(Vector3 at, Rect? area = null)
		{
			var floor = at.y > FloorHeight * 0.5f ? 1 : 0;
			return Designs[floor] is FloorPlan design ? Up(design.Stand(new Vector2(at.x, at.z), area), floor) : at;
		}

		/// <summary>The rectangle of a room on its floor.</summary>
		public static Rect RoomRect(int number)
		{
			var place = Catalog.Place(number);
			var index = number % 100 - 1;
			if (Designs[place.Floor] is FloorPlan design) return design.Rooms[index];
			// On the first floor three rooms are at the back and four at the front.
			var back = place.Floor == 0 || index < 3;
			var x = -HalfWidth + (back ? index : index - 3) * RoomWidth;
			return back ? Rect.MinMaxRect(x, CorridorTo, x + RoomWidth, Back) : Rect.MinMaxRect(x, Front, x + RoomWidth, CorridorFrom);
		}

		/// <summary>The door is towards the front, so the room lies behind the corridor.</summary>
		public static bool IsBack(int number) => RoomRect(number).yMin > Corridor;

		public static float DoorOf(int number) => Designs[Catalog.Place(number).Floor] is FloorPlan design ? design.Doors[number % 100 - 1].x : RoomRect(number).xMin + 1f;

		/// <summary>A spot in a room, from its middle; z goes from the door to the window.</summary>
		public static Spot InRoom(int number, float x, float z, float yaw)
		{
			var rect = RoomRect(number);
			var floor = Catalog.Place(number).Floor;
			var y = Height(floor);
			var side = IsBack(number) ? 1f : -1f;
			var door = DoorOf(number);
			var inside = (side > 0f ? rect.yMin : rect.yMax) + side * 0.7f;
			if (Designs[floor] != null) return new Spot(Free(new Vector3(rect.center.x + x * 0.6f, y, rect.center.y + z * 0.6f * side), rect), side > 0f ? yaw : 180f - yaw, floor);
			return new Spot(new Vector3(rect.center.x + x, y, rect.center.y + z * side), side > 0f ? yaw : 180f - yaw, floor, new Vector3(door, y, inside), new Vector3(door, y, Corridor));
		}

		static Spot InLobby(float x, float z, float yaw) =>
			Designs[0] != null ? new Spot(Free(new Vector3(x, 0f, z)), yaw, 0) : new Spot(new Vector3(x, 0f, z), yaw, 0, new Vector3(LobbyX, 0f, z), new Vector3(LobbyX, 0f, Corridor));

		/// <summary>Beside a piece of the first floor: in front of it (1) or behind it (-1); null when no design has such a piece.</summary>
		static Spot? By(Thing kind, float side, float away, float aside)
		{
			var found = Designs[0]?.Find(kind);
			if (found == null || found.Count == 0) return null;
			var (at, front, size, _) = found[0];
			var depth = Mathf.Abs(front.x) > 0.7f ? size.x : size.y;
			var point = at + front * side * (depth / 2f + away) + new Vector2(front.y, -front.x) * aside;
			return new Spot(Free(Up(point, 0)), Mathf.Atan2(-front.x * side, -front.y * side) * Mathf.Rad2Deg, 0);
		}

		/// <summary>The line at the desk.</summary>
		public static Spot Line(int index) => By(Thing.Desk, 1f, 0.45f + index % 4 * 0.75f, index / 4 * 0.9f) ?? (index < 4 ? InLobby(-0.6f + index * 0.15f, -1.7f - index * 0.8f, 0f) : InLobby(4.4f + index % 4 * 0.9f, -2.6f - index / 4 * 0.5f, -90f));
		public static readonly Vector3 DeskAt = new Vector3(-0.9f, 0f, -0.65f);
		/// <summary>Behind the desk one comes from the corridor.</summary>
		public static Spot Desk(int index) => By(Thing.Desk, -1f, 0.4f, index * 0.9f) ?? (Designs[0] != null ? InLobby(-0.6f - index * 1.1f, 0.05f, 180f) : new Spot(new Vector3(-0.6f - index * 1.1f, 0f, 0.05f), 180f, 0, new Vector3(-0.6f - index * 1.1f, 0f, Corridor)));
		public static Spot Kitchen(int index) => By(Thing.Stove, 1f, 0.45f, index * 0.9f) ?? (Designs[0] != null ? InLobby(-5.4f - index * 1.2f, -0.35f, 180f) : new Spot(new Vector3(-5.4f - index * 1.2f, 0f, -0.35f), 180f, 0, new Vector3(-4f, 0f, -0.35f), new Vector3(-4f, 0f, Corridor)));
		public static Spot Office => By(Thing.Office, 1f, 0.45f, 0f) ?? InLobby(7.7f, -0.9f, 180f);
		public static Spot Owner => InLobby(1.3f, -0.6f, 180f);
		/// <summary>Where the guide, the accountant and the marketing specialist stand.</summary>
		public static Spot Others(int index) => InLobby(0.6f - index * 0.9f, -3.5f, 180f);
		public static Spot Waiting(int index) => InLobby(5.4f + index * 0.9f, -3.4f, 180f);
		/// <summary>Six seats at three tables.</summary>
		public static Spot Table(int index)
		{
			var table = index / 2 % 3;
			var left = index % 2 == 0;
			var at = TableAt(table) + new Vector3(left ? -0.75f : 0.75f, 0f, 0f);
			if (Designs[0] != null) return new Spot(Free(at), left ? 90f : -90f, 0);
			return new Spot(at, left ? 90f : -90f, 0, new Vector3(at.x, 0f, -1.3f), new Vector3(-4f, 0f, -1.3f), new Vector3(-4f, 0f, Corridor));
		}

		public static Vector3 TableAt(int table)
		{
			var drawn = Designs[0]?.Find(Thing.Table);
			if (drawn != null && drawn.Count > 0) return Up(drawn[table % drawn.Count].At, 0);
			return new Vector3(-7.6f + table % 2 * 2.3f, 0f, -2.35f - table / 2 * 1.5f);
		}

		/// <summary>Out of the door and along the street.</summary>
		public static Spot Street(bool left) => Designs[0] is FloorPlan design
			? new Spot(new Vector3(left ? -19f : 19f, 0f, -6.6f), 0f, 0, new Vector3(design.DoorX, 0f, -6.6f), new Vector3(design.DoorX, 0f, Front + 0.6f))
			: new Spot(new Vector3(left ? -19f : 19f, 0f, -6.6f), 0f, 0, new Vector3(DoorX, 0f, -6.6f), new Vector3(DoorX, 0f, Corridor));

		/// <summary>The points from one spot to another.</summary>
		public static Vector3[] Way(Spot from, Spot to)
		{
			if (Designs[from.Floor] != null || Designs[to.Floor] != null) return Drawn(from, to);
			var way = new List<Vector3>(from.Out);
			// What both ways share is not walked twice: from the lobby to the street nobody passes the corridor.
			var shared = 0;
			while (shared < from.Out.Length && shared < to.Out.Length && from.Out[from.Out.Length - 1 - shared] == to.Out[to.Out.Length - 1 - shared]) shared++;
			if (shared > 1) way.RemoveRange(way.Count - shared + 1, shared - 1);
			else if (from.Floor != to.Floor)
			{
				var stair = new[]
				{
					new Vector3(PassX, 0f, Corridor), new Vector3(PassX, 0f, StairLow + 0.4f), new Vector3(StairX, 0f, StairLow + 0.4f), new Vector3(StairX, 0f, StairLow),
					new Vector3(StairX, FloorHeight, StairHigh), new Vector3(StairX, FloorHeight, Corridor),
				};
				if (from.Floor > to.Floor) System.Array.Reverse(stair);
				way.AddRange(stair);
			}
			for (var i = to.Out.Length - 1 - System.Math.Max(0, shared - 1); i >= 0; i--) way.Add(to.Out[i]);
			way.Add(to.At);
			return way.ToArray();
		}

		static bool Outdoors(Spot spot) => spot.At.z < Front - 0.5f;

		/// <summary>The way where a floor is drawn: around its walls and furniture. The stair and the street stay as they are.</summary>
		static Vector3[] Drawn(Spot from, Spot to)
		{
			var way = new List<Vector3>();
			void Across(Vector3 start, Vector3 end, int floor)
			{
				foreach (var point in Designs[floor].Way(new Vector2(start.x, start.z), new Vector2(end.x, end.z))) way.Add(Up(point, floor));
			}
			// From the spot to a point that both kinds of floors know: the corridor before the stair, or the front door.
			// A spot on the street is outside the drawing: the way there goes through the front door.
			void Leave(Spot spot, Vector3 goal)
			{
				if (Designs[spot.Floor] != null && !Outdoors(spot)) Across(spot.At, goal, spot.Floor);
				else
				{
					way.AddRange(spot.Out);
					if (Designs[spot.Floor] != null) Across(spot.Out[spot.Out.Length - 1], goal, spot.Floor);
				}
			}
			void Enter(Spot spot, Vector3 start)
			{
				if (Designs[spot.Floor] != null && !Outdoors(spot)) Across(start, spot.At, spot.Floor);
				else
				{
					if (Designs[spot.Floor] != null) Across(start, spot.Out[spot.Out.Length - 1], spot.Floor);
					for (var i = spot.Out.Length - 1; i >= 0; i--) way.Add(spot.Out[i]);
					way.Add(spot.At);
				}
			}

			if (from.Floor != to.Floor)
			{
				var stair = new[]
				{
					new Vector3(PassX, 0f, Corridor), new Vector3(PassX, 0f, StairLow + 0.4f), new Vector3(StairX, 0f, StairLow + 0.4f), new Vector3(StairX, 0f, StairLow),
					new Vector3(StairX, FloorHeight, StairHigh), new Vector3(StairX, FloorHeight, Corridor),
				};
				if (from.Floor > to.Floor) System.Array.Reverse(stair);
				Leave(from, stair[0]);
				way.AddRange(stair);
				Enter(to, stair[stair.Length - 1]);
			}
			else if (Outdoors(from) || Outdoors(to))
			{
				var street = Outdoors(from) ? from : to;
				var inside = street.Out[street.Out.Length - 1];
				if (Outdoors(from))
				{
					way.AddRange(from.Out);
					Enter(to, inside);
				}
				else
				{
					Leave(from, inside);
					for (var i = to.Out.Length - 1; i >= 0; i--) way.Add(to.Out[i]);
					way.Add(to.At);
				}
			}
			else Across(from.At, to.At, from.Floor);
			return way.ToArray();
		}
	}
}
