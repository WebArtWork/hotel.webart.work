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

		/// <param name="designed">The room has an interior from VRoom: nobody knows where its bed stands, so everything is done from the door.</param>
		public static WorkPlace Of(Place id, int index = 0, bool designed = false)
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
				default: return InRoom(id, index, designed);
			}
		}

		static WorkPlace Near(Place id, Vector3 at, Vector3 stand, float reach = 1f) => new WorkPlace(id, 0, at, stand, reach);

		static WorkPlace InRoom(Place id, int number, bool designed)
		{
			var rect = HotelPlan.RoomRect(number);
			float half = rect.width / 2f, deep = rect.height / 2f;
			Vector3 Spot(float x, float y, float z) => HotelPlan.InRoom(number, x, z, 0f).At + Vector3.up * y;
			if (designed) return new WorkPlace(id, number, Spot(-half + 1.1f, 1.15f, -deep + 0.3f), Spot(-half + 1.1f, 0f, -deep - 0.5f), 1.2f);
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
