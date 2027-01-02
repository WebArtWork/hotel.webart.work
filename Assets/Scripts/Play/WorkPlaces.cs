using System;
using UnityEngine;

namespace WebArtWork.Hotel
{
	/// <summary>Where something is done. Places in a room have the number of the room as their index, the cart the floor.</summary>
	public enum Place { Guest, Computer, Terminal, Keys, Phone, Linen, Bed, Bath, Wardrobe, Floor, Radiator, Shower, Door, Tools, Fridge, Table, Stove, Coffee, Buffet, Office }

	/// <summary>A place to work at: what is looked at, and where one stands.</summary>
	public readonly struct WorkPlace
	{
		public readonly Place Id;
		public readonly int Index;
		public readonly Vector3 At, Stand;
		/// <summary>How far from <see cref="Stand"/> it still works, in metres.</summary>
		public readonly float Reach;

		public WorkPlace(Place id, int index, Vector3 at, Vector3 stand, float reach = 1f) { Id = id; Index = index; At = at; Stand = stand; Reach = reach; }

		public int FloorOf => Stand.y > HotelPlan.FloorHeight * 0.5f ? 1 : 0;
	}

	/// <summary>All places of work, from the same numbers the scene is built from.</summary>
	public static class WorkPlaces
	{
		/// <summary>The side of the corridor wall where the cart with linen stands, and the cupboard with tools at the stair.</summary>
		public static readonly Vector3 CartAt = new Vector3(3.4f, 0f, 1.68f), ToolsAt = new Vector3(4.85f, 0f, 3.6f), KeysAt = new Vector3(-0.8f, 0.86f, 1.9f), StoveAt = new Vector3(-4.55f, 0.98f, -0.95f);

		/// <summary>The place, moved to where the design of its floor has such a piece, or else to free floor.</summary>
		public static WorkPlace Of(Place id, int index = 0)
		{
			var usual = Usual(id, index);
			var floor = usual.FloorOf;
			if (!(HotelPlan.Designs[floor] is FloorPlan design)) return usual;
			var room = usual.Index > 100 ? (Rect?)HotelPlan.RoomRect(usual.Index) : null;
			var height = floor * HotelPlan.FloorHeight;
			// The guest stands before the drawn desk, so the one who serves stands behind it.
			if (id == Place.Guest && design.Find(Thing.Desk, null).Count > 0)
			{
				var behind = Of(Place.Computer).Stand;
				var guest = HotelPlan.Line(0).At + Vector3.up * 1.5f;
				var far = Vector2.Distance(new Vector2(behind.x, behind.z), new Vector2(guest.x, guest.z));
				return new WorkPlace(id, usual.Index, guest, behind, Mathf.Max(usual.Reach, far + 0.4f));
			}
			if (id == Place.Door && room != null)
			{
				var door = design.Doors[usual.Index % 100 - 1];
				var outward = (door - design.Rooms[usual.Index % 100 - 1].center).normalized;
				var before = design.Stand(door + outward * 0.6f);
				return new WorkPlace(id, usual.Index, new Vector3(door.x, height + 1.05f, door.y), new Vector3(before.x, height, before.y), Mathf.Max(usual.Reach, Vector2.Distance(before, door) + 0.4f));
			}
			var kind = KindOf(id);
			var found = kind == Thing.Decoration ? null : design.Find(kind, room);
			if (found != null && found.Count > 0)
			{
				var (at, front, size, top) = found[0];
				var depth = Mathf.Abs(front.x) > 0.7f ? size.x : size.y;
				// Guests stand before a reception desk, the team behind it; the three things on it lie side by side.
				var side = kind == Thing.Desk ? -1f : 1f;
				var aside = id == Place.Terminal ? -0.5f : id == Place.Phone ? 0.7f : 0f;
				var point = at + new Vector2(front.y, -front.x) * aside;
				var stand = design.Stand(point + front * side * (depth / 2f + 0.4f), room);
				var reach = Mathf.Max(usual.Reach, Vector2.Distance(stand, point) + 0.4f);
				return new WorkPlace(id, usual.Index, new Vector3(point.x, height + (kind == Thing.Desk ? top + usual.At.y - DeskTop : Mathf.Clamp(top, 0.3f, 1.4f)), point.y), new Vector3(stand.x, height, stand.y), reach);
			}
			var free = HotelPlan.Free(usual.Stand, room);
			return new WorkPlace(id, usual.Index, usual.At + (free - usual.Stand), free, usual.Reach);
		}

		/// <summary>The top of the desk of the hotel, which the things on it stand on.</summary>
		const float DeskTop = 1.09f;

		static Thing KindOf(Place id)
		{
			switch (id)
			{
				case Place.Computer:
				case Place.Terminal:
				case Place.Phone: return Thing.Desk;
				case Place.Keys: return Thing.Keys;
				case Place.Linen: return Thing.Linen;
				case Place.Tools: return Thing.Tools;
				case Place.Fridge: return Thing.Fridge;
				case Place.Table: return Thing.Table;
				case Place.Stove: return Thing.Stove;
				case Place.Coffee:
				case Place.Buffet: return Thing.Buffet;
				case Place.Office: return Thing.Office;
				case Place.Bed: return Thing.Bed;
				case Place.Bath: return Thing.Bath;
				case Place.Shower: return Thing.Shower;
				case Place.Wardrobe: return Thing.Wardrobe;
				case Place.Radiator: return Thing.Radiator;
				default: return Thing.Decoration;
			}
		}

		/// <summary>Where the place is in the walls of the hotel.</summary>
		public static WorkPlace Usual(Place id, int index = 0)
		{
			var behind = new Vector3(0f, 0f, 0.1f);
			switch (id)
			{
				case Place.Guest: return Near(id, HotelPlan.Line(0).At + Vector3.up * 1.5f, new Vector3(-0.9f, 0f, behind.z), 1.3f);
				case Place.Computer: return Near(id, new Vector3(-1.5f, 1.28f, -0.6f), new Vector3(-1.5f, 0f, behind.z));
				case Place.Terminal: return Near(id, new Vector3(-1f, 1.14f, -0.62f), new Vector3(-1.05f, 0f, behind.z));
				case Place.Phone: return Near(id, new Vector3(-2.2f, 1.14f, -0.62f), new Vector3(-2.15f, 0f, behind.z));
				case Place.Keys: return Near(id, KeysAt, new Vector3(KeysAt.x, 0f, 1.05f));
				case Place.Linen: return new WorkPlace(id, index, CartAt + Vector3.up * (0.85f + index * HotelPlan.FloorHeight), new Vector3(CartAt.x, index * HotelPlan.FloorHeight, 0.95f));
				case Place.Tools: return Near(id, ToolsAt + Vector3.up, ToolsAt + Vector3.right * 0.65f);
				case Place.Fridge: return Near(id, new Vector3(-8.3f, 1.1f, 0.1f), new Vector3(-7.7f, 0f, 0.15f));
				case Place.Table: return Near(id, new Vector3(-7.1f, 1.05f, -0.95f), new Vector3(-7.1f, 0f, -0.25f));
				case Place.Stove: return Near(id, StoveAt + Vector3.up * 0.1f, new Vector3(StoveAt.x, 0f, -0.25f));
				case Place.Coffee: return Near(id, new Vector3(-5.8f, 1.2f, -0.9f), new Vector3(-5.8f, 0f, -0.25f));
				case Place.Buffet: return Near(id, new Vector3(-6.4f, 1.05f, -0.98f), new Vector3(-6.4f, 0f, -0.25f));
				case Place.Office: return Near(id, new Vector3(7.7f, 0.85f, -0.45f), new Vector3(7.7f, 0f, 0.3f));
				default: return InRoom(id, index);
			}
		}

		static WorkPlace Near(Place id, Vector3 at, Vector3 stand, float reach = 1f) => new WorkPlace(id, 0, at, stand, reach);

		static WorkPlace InRoom(Place id, int number)
		{
			var rect = HotelPlan.RoomRect(number);
			float half = rect.width / 2f, deep = rect.height / 2f;
			Vector3 Spot(float x, float y, float z) => HotelPlan.InRoom(number, x, z, 0f).At + Vector3.up * y;
			switch (id)
			{
				case Place.Bed: return new WorkPlace(id, number, Spot(0.7f, 0.6f, 0.4f), Spot(-0.35f, 0f, 0.1f));
				case Place.Bath: return new WorkPlace(id, number, Spot(-half + 1.6f, 0.8f, deep - 1.2f), Spot(-half + 0.55f, 0f, deep - 1.25f));
				case Place.Shower: return new WorkPlace(id, number, Spot(-half + 0.5f, 1.3f, deep - 0.3f), Spot(-half + 0.55f, 0f, deep - 1.3f));
				case Place.Wardrobe: return new WorkPlace(id, number, Spot(0.1f, 1.15f, -deep + 0.62f), Spot(-0.15f, 0f, -deep + 1.2f));
				case Place.Floor: return new WorkPlace(id, number, Spot(-0.75f, 0.05f, 0.1f), Spot(-1.3f, 0f, -0.9f), 1.3f);
				case Place.Radiator: return new WorkPlace(id, number, Spot(-half + 0.12f, 0.45f, -0.6f), Spot(-half + 1f, 0f, -0.6f));
				case Place.Door: return new WorkPlace(id, number, Spot(-half + 1.75f, 1.05f, -deep), Spot(-half + 1.2f, 0f, -deep - 0.6f));
				default: throw new ArgumentOutOfRangeException(nameof(id), id, null);
			}
		}
	}
}
