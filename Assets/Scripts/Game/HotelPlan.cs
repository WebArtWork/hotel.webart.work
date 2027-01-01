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

		/// <summary>The rectangle of a room on its floor.</summary>
		public static Rect RoomRect(int number)
		{
			var place = Catalog.Place(number);
			var index = number % 100 - 1;
			// On the first floor three rooms are at the back and four at the front.
			var back = place.Floor == 0 || index < 3;
			var x = -HalfWidth + (back ? index : index - 3) * RoomWidth;
			return back ? Rect.MinMaxRect(x, CorridorTo, x + RoomWidth, Back) : Rect.MinMaxRect(x, Front, x + RoomWidth, CorridorFrom);
		}

		/// <summary>The door is towards the front, so the room lies behind the corridor.</summary>
		public static bool IsBack(int number) => RoomRect(number).yMin > Corridor;

		public static float DoorOf(int number) => RoomRect(number).xMin + 1f;

		/// <summary>A spot in a room, from its middle; z goes from the door to the window.</summary>
		public static Spot InRoom(int number, float x, float z, float yaw)
		{
			var rect = RoomRect(number);
			var floor = Catalog.Place(number).Floor;
			var y = Height(floor);
			var side = IsBack(number) ? 1f : -1f;
			var door = DoorOf(number);
			var inside = (side > 0f ? rect.yMin : rect.yMax) + side * 0.7f;
			return new Spot(new Vector3(rect.center.x + x, y, rect.center.y + z * side), side > 0f ? yaw : 180f - yaw, floor, new Vector3(door, y, inside), new Vector3(door, y, Corridor));
		}

		static Spot InLobby(float x, float z, float yaw) =>
			new Spot(new Vector3(x, 0f, z), yaw, 0, new Vector3(LobbyX, 0f, z), new Vector3(LobbyX, 0f, Corridor));

		/// <summary>The line at the desk.</summary>
		public static Spot Line(int index) => index < 4 ? InLobby(-0.6f + index * 0.15f, -1.7f - index * 0.8f, 0f) : InLobby(4.4f + index % 4 * 0.9f, -2.6f - index / 4 * 0.5f, -90f);
		public static readonly Vector3 DeskAt = new Vector3(-0.9f, 0f, -0.65f);
		/// <summary>Behind the desk one comes from the corridor.</summary>
		public static Spot Desk(int index) => new Spot(new Vector3(-0.6f - index * 1.1f, 0f, 0.05f), 180f, 0, new Vector3(-0.6f - index * 1.1f, 0f, Corridor));
		public static Spot Kitchen(int index) => new Spot(new Vector3(-5.4f - index * 1.2f, 0f, -0.35f), 180f, 0, new Vector3(-4f, 0f, -0.35f), new Vector3(-4f, 0f, Corridor));
		public static Spot Office => InLobby(7.7f, -0.9f, 180f);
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
			return new Spot(at, left ? 90f : -90f, 0, new Vector3(at.x, 0f, -1.3f), new Vector3(-4f, 0f, -1.3f), new Vector3(-4f, 0f, Corridor));
		}

		public static Vector3 TableAt(int table) => new Vector3(-7.6f + table % 2 * 2.3f, 0f, -2.35f - table / 2 * 1.5f);

		/// <summary>Out of the door and along the street.</summary>
		public static Spot Street(bool left) => new Spot(new Vector3(left ? -19f : 19f, 0f, -6.6f), 0f, 0, new Vector3(DoorX, 0f, -6.6f), new Vector3(DoorX, 0f, Corridor));

		/// <summary>The points from one spot to another.</summary>
		public static Vector3[] Way(Spot from, Spot to)
		{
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
	}
}
