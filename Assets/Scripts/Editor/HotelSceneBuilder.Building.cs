using System.Collections.Generic;
using ITKamianets.Engine.Graybox.EditorTools;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.SimUi;
using ITKamianets.Engine.Street;
using ITKamianets.Engine.Street.EditorTools;
using UnityEngine;

namespace WebArtWork.Hotel.EditorTools
{
	/// <summary>
	/// The house. Walls towards the camera are only a low edge on the floor that is looked at, inner walls reach to the shoulder. When the
	/// upper floor is shown, the lower one gets its whole front, and the other way around the upper floor is not there at all.
	/// </summary>
	public static partial class HotelSceneBuilder
	{
		const float W = HotelPlan.HalfWidth, F = HotelPlan.Front, B = HotelPlan.Back, H = HotelPlan.FloorHeight, Thick = 0.24f, Edge = 0.34f, Inner = HotelPlan.InnerWall;
		static readonly Color Plaster = CrmTheme.Hex(0xF2E8D8), Wall = CrmTheme.Hex(0xE9E2D6), Gold = CrmTheme.Hex(0xC5A15A), Ink = CrmTheme.Hex(0x2B2C30), Linen = CrmTheme.Hex(0xFBF8F2),
			Walnut = CrmTheme.Hex(0x7A5236), Oak = CrmTheme.Hex(0xB98A5C), Green = CrmTheme.Hex(0x4E6B57), Stone = CrmTheme.Hex(0xCFC8BC), Glass = CrmTheme.Hex(0xBBD6E0), Water = CrmTheme.Hex(0xE8F1F3);

		static HotelBuilding Building(Transform world, List<Light> lamps)
		{
			var house = ShapeKit.Group(world, "Hotel", default, 0f, "buildings/hotel");
			var building = house.gameObject.AddComponent<HotelBuilding>();
			var rooms = new List<RoomView>();
			building.Ready = ShapeKit.Glow(CrmTheme.Hex(0x5FA777), 0.5f);
			building.Dirty = ShapeKit.Glow(CrmTheme.Hex(0xE0A23B), 0.6f);
			building.Cleaning = ShapeKit.Glow(CrmTheme.Hex(0x4C8FC7), 0.6f);
			building.Broken = ShapeKit.Glow(CrmTheme.Hex(0xC2452F), 0.7f);
			building.Unused = ShapeKit.Paint(CrmTheme.Hex(0x9A9BA3));

			var low = ShapeKit.Group(house, "Floor 1");
			var high = ShapeKit.Group(house, "Floor 2", new Vector3(0f, H, 0f));
			// Floors: the lower one in one piece, the upper one with a hole for the stair.
			Ground(low, "Lobby", -W, W, F, HotelPlan.CorridorTo, FloorKind.Terrazzo, CrmTheme.Hex(0xE3DACB), CrmTheme.Hex(0xB9A98F));
			Ground(low, "Rooms", -W, -W + 13.5f, HotelPlan.CorridorTo, B, FloorKind.Planks, Oak, CrmTheme.Hex(0xA87A4E));
			Ground(low, "Stairs", -W + 13.5f, W, HotelPlan.CorridorTo, B, FloorKind.Terrazzo, CrmTheme.Hex(0xE3DACB), CrmTheme.Hex(0xB9A98F));
			Slab(high, -W, W, F, HotelPlan.CorridorTo);
			Slab(high, -W, -W + 13.5f, HotelPlan.CorridorTo, B);
			Ground(high, "Front", -W, W, F, HotelPlan.CorridorFrom, FloorKind.Planks, Oak, CrmTheme.Hex(0xA87A4E));
			Ground(high, "Corridor", -W, W, HotelPlan.CorridorFrom, HotelPlan.CorridorTo, FloorKind.Planks, CrmTheme.Hex(0x6E4B57), CrmTheme.Hex(0x64434E));
			Ground(high, "Back", -W, -W + 13.5f, HotelPlan.CorridorTo, B, FloorKind.Planks, Oak, CrmTheme.Hex(0xA87A4E));

			foreach (var floor in new[] { low, high }) Outer(floor, floor == low);
			var front = Facade(house);
			InsideParts.Clear();
			foreach (var place in Catalog.Rooms) rooms.Add(Room(place.Floor == 0 ? low : high, place));
			Lobby(low);
			Stairs(low, high);
			WorkTools(low, high);
			foreach (var (x, z) in new[] { (-6.5f, -2.5f), (0f, -2.5f), (6f, -2.5f), (6.8f, 4f) }) lamps.Add(Lamp(low, x, z, 7.5f));
			foreach (var x in new[] { -6f, 0f, 6f }) lamps.Add(Lamp(high, x, HotelPlan.Corridor, 6f));

			building.Rooms = rooms.ToArray();
			building.LowerOnly = new[] { Find(low, "Edge").gameObject };
			building.UpperOnly = new[] { high.gameObject, front };
			building.Inside = Inside(house);
			building.InsideParts = InsideParts.ToArray();
			return building;
		}

		static Transform Find(Transform parent, string name) => parent.Find(name);

		static void Ground(Transform parent, string name, float left, float right, float front, float back, FloorKind kind, Color first, Color second)
		{
			var floor = GrayboxBuilder.Prim(PrimitiveType.Quad, "Ground" + name, parent, new Vector3((left + right) / 2f, 0.006f, (front + back) / 2f), new Vector3(right - left, back - front, 1f), ShapeKit.Floor(name, kind, first, second, right - left, back - front));
			floor.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
		}

		static void Slab(Transform parent, float left, float right, float front, float back) =>
			ShapeKit.Soft(parent, "Slab", new Vector3((left + right) / 2f, -0.1f, (front + back) / 2f), new Vector3(right - left, 0.2f, back - front), Wall, 0.02f);

		static void Box(Transform parent, string name, float x, float y, float z, float width, float height, float depth, Color colour, float radius = 0.03f) =>
			ShapeKit.Soft(parent, name, new Vector3(x, y + height / 2f, z), new Vector3(width, height, depth), colour, radius);

		static void Outer(Transform floor, bool ground)
		{
			Box(floor, "WallBack", 0f, 0f, B + Thick / 2f, W * 2f + Thick * 2f, H - 0.02f, Thick, Plaster);
			Box(floor, "WallRight", W + Thick / 2f, 0f, (F + B) / 2f, Thick, H - 0.02f, B - F, Wall);
			// Windows in the wall at the back.
			for (var i = 0; i < 3; i++) Window(floor, -W + (i + 0.5f) * HotelPlan.RoomWidth, 1.05f, B - 0.01f, 1.7f, 1.35f);
			Window(floor, 6.75f, 1.05f, B - 0.01f, 1.7f, 1.35f);
			var edge = ShapeKit.Group(floor, "Edge");
			Box(edge, "EdgeLeft", -W - Thick / 2f, 0f, (F + B) / 2f, Thick, Edge, B - F, Wall);
			if (ground)
			{
				Box(edge, "EdgeFront", -3.75f - 0.05f, 0f, F - Thick / 2f, 10.9f, Edge, Thick, Plaster);
				Box(edge, "EdgeFront", 6.4f, 0f, F - Thick / 2f, 5.7f, Edge, Thick, Plaster);
			}
			else Box(edge, "EdgeFront", 0f, 0f, F - Thick / 2f, W * 2f + Thick * 2f, Edge, Thick, Plaster);
		}

		static void Window(Transform parent, float x, float y, float z, float width, float height)
		{
			Box(parent, "Frame", x, y - 0.06f, z, width + 0.14f, height + 0.12f, 0.06f, Linen, 0.02f);
			Box(parent, "Pane", x, y, z - 0.03f, width, height, 0.03f, Glass, 0.01f);
			Box(parent, "Bar", x, y, z - 0.05f, 0.05f, height, 0.03f, Linen, 0.01f);
			foreach (var side in new[] { -1f, 1f }) Box(parent, "Curtain", x + side * (width / 2f + 0.12f), y - 0.5f, z - 0.09f, 0.34f, height + 0.75f, 0.08f, CrmTheme.Hex(0xD9CBB0), 0.04f);
		}

		/// <summary>The lower floor from outside, while the upper one is looked at.</summary>
		static GameObject Facade(Transform house)
		{
			var front = ShapeKit.Group(house, "Facade");
			var z = F - Thick / 2f;
			Box(front, "Left", -3.8f, 0f, z, 10.9f, H - 0.2f, Thick, Plaster);
			Box(front, "Right", 6.4f, 0f, z, 5.7f, H - 0.2f, Thick, Plaster);
			Box(front, "Over", 2.6f, 2.35f, z, 1.95f, H - 2.55f, Thick, Plaster);
			Box(front, "Side", -W - Thick / 2f, 0f, (F + B) / 2f, Thick, H - 0.2f, B - F, Wall);
			Box(front, "Door", 2.6f, 0f, z + 0.02f, 1.8f, 2.35f, 0.08f, Glass, 0.02f);
			foreach (var x in new[] { -7f, -4f, -1f, 5.2f, 7.6f })
			{
				Box(front, "Frame", x, 0.85f, z - Thick / 2f, 1.7f, 1.5f, 0.06f, Linen, 0.02f);
				Box(front, "Pane", x, 0.92f, z - Thick / 2f - 0.03f, 1.55f, 1.36f, 0.03f, Glass, 0.01f);
			}
			return front.gameObject;
		}

		// ---- A room ----

		static RoomView Room(Transform floor, RoomPlace place)
		{
			var rect = HotelPlan.RoomRect(place.Number);
			var back = HotelPlan.IsBack(place.Number);
			// Everything in a room is placed from its middle with the window at the end of z, and turned around for a front room.
			var room = ShapeKit.Group(floor, "Room " + place.Number, new Vector3(rect.center.x, 0f, rect.center.y), back ? 0f : 180f, "rooms/" + place.Kind);
			float half = rect.width / 2f, deep = rect.height / 2f;
			var door = back ? -half + 1f : half - 1f;
			var mirror = back ? 1f : -1f;

			Box(room, "WallDoor", mirror * 0.95f, 0f, -deep, rect.width - 1.65f, Inner, 0.12f, Wall);
			Box(room, "WallDoor", -mirror * (half - 0.22f), 0f, -deep, 0.44f, Inner, 0.12f, Wall);
			Box(room, "WallSide", mirror * half, 0f, 0f, 0.12f, Inner, rect.height, Wall);
			var view = new RoomView { Number = place.Number };
			var plate = ShapeKit.Soft(room, "Plate", new Vector3(door + mirror * 0.86f, Inner + 0.2f, -deep), new Vector3(0.62f, 0.4f, 0.09f), Ink, 0.03f);
			view.Plate = plate.GetComponent<Renderer>();
			foreach (var turn in new[] { 0f, 180f })
			{
				var number = GrayboxBuilder.Text(room, "Number", place.Number.ToString(), new Vector3(door + mirror * 0.86f, Inner + 0.2f, -deep + (turn == 0f ? -0.06f : 0.06f)), Quaternion.Euler(0f, turn, 0f), 0.024f, Color.white, ShapeKit.Folder + "/Materials");
				number.name = "Number " + place.Number;
			}

			var full = ShapeKit.Group(room, "Furnished");
			var empty = ShapeKit.Group(room, "Empty");
			view.Furnished = full.gameObject;
			view.Empty = empty.gameObject;
			// Tins of paint, a ladder and sheets: a room that waits for its furniture.
			Box(empty, "Sheet", 0.5f, 0.01f, 0.4f, 2.6f, 0.03f, 2.2f, CrmTheme.Hex(0xDAD7D0), 0.01f);
			foreach (var (x, colour) in new[] { (0f, Gold), (0.35f, Linen), (0.1f, Green) }) ShapeKit.Round(empty, "Paint", new Vector3(0.2f + x, 0.17f, 0.3f + x), 0.26f, 0.28f, colour);
			Box(empty, "Boxes", 1.2f, 0f, 1.1f, 0.8f, 0.6f, 0.6f, CrmTheme.Hex(0xC79A6B));
			Box(empty, "Boxes", 1.1f, 0.6f, 1.1f, 0.5f, 0.4f, 0.5f, CrmTheme.Hex(0xB98A5C));

			// The rooms of the front are mirrored, so the bed always stands far from the door.
			var side = ShapeKit.Group(full, "Set");
			side.localScale = new Vector3(mirror, 1f, 1f);
			view.Set = side.gameObject;
			Furnish(side, place.Kind, half, deep, view);
			Radiator(side, half);
			BathHigh(side, half, deep);
			RoomBlocks(side, place.Kind, half, deep, mirror);
			var lamp = Lamp(room, 0.6f, 0.4f, 4.5f);
			lamp.intensity = 4f;
			lamp.enabled = false;
			view.Lamp = lamp;
			return view;
		}

		static void Furnish(Transform set, string kind, float half, float deep, RoomView view)
		{
			var comfort = kind == KindIds.Comfort;
			var family = kind == KindIds.Family;
			var blanket = family ? CrmTheme.Hex(0x5E7F9E) : comfort ? CrmTheme.Hex(0x6E4B57) : Green;
			var wood = comfort ? Walnut : Oak;
			// Rug, bed with its head at the outer wall of the side.
			Box(set, "Rug", 0.55f, 0.008f, 0.35f, 2.9f, 0.025f, 2.5f, Color.Lerp(blanket, Linen, 0.62f), 0.01f);
			var sleepers = ShapeKit.Group(set, "Sleepers");
			var mess = ShapeKit.Group(set, "Mess");
			view.Sleepers = sleepers.gameObject;
			view.Mess = mess.gameObject;
			if (family)
			{
				Bed(set, sleepers, half - 1.1f, 1.15f, 1.6f, wood, blanket, 2);
				Bed(set, sleepers, half - 1.1f, -0.75f, 0.95f, wood, Gold, 1);
			}
			else
			{
				Bed(set, sleepers, half - 1.1f, 0.5f, comfort ? 1.8f : 1.5f, wood, blanket, 2);
				foreach (var z in new[] { -0.65f, 1.65f }) NightTable(set, half - 0.32f, z, wood);
			}
			Box(mess, "Towels", 0.1f, 0.02f, 0.3f, 0.5f, 0.16f, 0.4f, Linen, 0.07f);
			Box(mess, "Towels", -0.2f, 0.02f, 0.7f, 0.35f, 0.1f, 0.3f, CrmTheme.Hex(0xE8DCC6), 0.05f);
			Box(mess, "Sheets", half - 1.3f, 0.6f, 0.5f, 0.9f, 0.2f, 0.8f, Linen, 0.09f);

			// A bathroom behind a low wall in the corner at the door's side.
			Box(set, "BathFloor", -half + 0.95f, 0.006f, deep - 0.85f, 1.8f, 0.02f, 1.6f, Water, 0.005f);
			Box(set, "BathWall", -half + 1.88f, 0f, deep - 0.85f, 0.1f, Inner, 1.7f, Wall);
			Box(set, "BathWall", -half + 1.35f, 0f, deep - 1.7f, 1.1f, Inner, 0.1f, Wall);
			Box(set, "Shower", -half + 0.5f, 0.02f, deep - 0.45f, 0.85f, 0.1f, 0.85f, Linen, 0.03f);
			Box(set, "ShowerGlass", -half + 0.95f, 0.1f, deep - 0.45f, 0.04f, 1.5f, 0.85f, Glass, 0.01f);
			Box(set, "Toilet", -half + 1.5f, 0f, deep - 0.35f, 0.36f, 0.42f, 0.5f, Linen, 0.1f);
			Box(set, "Sink", -half + 1.6f, 0.5f, deep - 1.25f, 0.4f, 0.3f, 0.5f, Linen, 0.07f);

			// Wardrobe, table with a chair, a television.
			Box(set, "Wardrobe", 0.1f, 0f, -deep + 0.36f, 1.2f, 1.9f, 0.5f, wood);
			Box(set, "WardrobeLine", 0.1f, 0.1f, -deep + 0.62f, 0.03f, 1.7f, 0.02f, Ink, 0.005f);
			Box(set, "Desk", 0.35f, 0.68f, deep - 0.36f, 1.2f, 0.06f, 0.5f, wood);
			foreach (var x in new[] { -0.17f, 0.87f }) Box(set, "DeskLeg", x, 0f, deep - 0.36f, 0.06f, 0.68f, 0.44f, wood, 0.01f);
			Box(set, "Chair", 0.35f, 0f, deep - 0.86f, 0.42f, 0.45f, 0.42f, comfort ? blanket : Linen, 0.08f);
			if (comfort)
			{
				Armchair(set, 1.55f, deep - 0.55f, 215f, Gold);
				Box(set, "Picture", half - 0.09f, 1.2f, 0.5f, 0.04f, 0.6f, 1f, Gold, 0.01f);
			}
			Plant(set, -half + 2.2f, deep - 0.35f, 0.75f);
		}

		/// <summary>A bed with the pillows at x + 1.</summary>
		static void Bed(Transform parent, Transform sleepers, float x, float z, float width, Color wood, Color blanket, int people)
		{
			Box(parent, "BedFrame", x, 0.08f, z, 2.08f, 0.24f, width + 0.08f, wood, 0.04f);
			Box(parent, "Headboard", x + 1.02f, 0.05f, z, 0.1f, 1.02f, width + 0.16f, wood, 0.04f);
			Box(parent, "Mattress", x, 0.3f, z, 1.98f, 0.22f, width, Linen, 0.08f);
			Box(parent, "Blanket", x - 0.32f, 0.36f, z, 1.36f, 0.21f, width + 0.06f, blanket, 0.08f);
			for (var i = 0; i < people; i++)
			{
				var at = people == 1 ? z : z + (i - 0.5f) * width * 0.5f;
				Box(parent, "Pillow", x + 0.7f, 0.5f, at, 0.4f, 0.15f, Mathf.Min(0.62f, width * 0.42f), Color.white, 0.07f);
				Box(sleepers, "Bump", x - 0.2f, 0.46f, at, 1.3f, 0.24f, 0.42f, Color.Lerp(blanket, Linen, 0.12f), 0.11f);
				ShapeKit.Ball(sleepers, "Head", new Vector3(x + 0.62f, 0.7f, at), new Vector3(0.27f, 0.25f, 0.25f), CrmTheme.Hex(i == 0 ? 0x3A2A22 : 0xB98343));
			}
		}

		static void NightTable(Transform parent, float x, float z, Color wood)
		{
			Box(parent, "NightTable", x, 0f, z, 0.42f, 0.46f, 0.4f, wood);
			ShapeKit.Round(parent, "LampFoot", new Vector3(x, 0.56f, z), 0.06f, 0.2f, Gold);
			ShapeKit.Round(parent, "LampShade", new Vector3(x, 0.74f, z), 0.24f, 0.2f, CrmTheme.Hex(0xF6E3B8));
		}

		static void Armchair(Transform parent, float x, float z, float yaw, Color colour)
		{
			var chair = ShapeKit.Group(parent, "Armchair", new Vector3(x, 0f, z), yaw);
			Box(chair, "Seat", 0f, 0.08f, 0f, 0.7f, 0.36f, 0.66f, colour, 0.1f);
			Box(chair, "Back", 0f, 0.3f, -0.28f, 0.7f, 0.55f, 0.18f, colour, 0.08f);
			foreach (var side in new[] { -1f, 1f }) Box(chair, "Arm", side * 0.33f, 0.2f, 0f, 0.14f, 0.42f, 0.62f, colour, 0.06f);
		}

		static void Plant(Transform parent, float x, float z, float size)
		{
			var plant = ShapeKit.Group(parent, "Plant", new Vector3(x, 0f, z), 0f, "props/plant");
			ShapeKit.Round(plant, "Pot", new Vector3(0f, 0.18f * size, 0f), 0.38f * size, 0.36f * size, Stone);
			foreach (var (px, py, pz, s) in new[] { (0f, 0.72f, 0f, 0.62f), (0.16f, 0.98f, 0.06f, 0.42f), (-0.14f, 1.02f, -0.08f, 0.38f) })
				ShapeKit.Ball(plant, "Leaves", new Vector3(px, py, pz) * size, Vector3.one * s * size, s > 0.5f ? StreetColours.LeafDark : StreetColours.Leaf);
		}

		// ---- The lower floor ----

		static void Lobby(Transform low)
		{
			var lobby = ShapeKit.Group(low, "Lobby");
			// Reception with a tablet and a board of keys.
			var desk = HotelPlan.DeskAt;
			Box(lobby, "Desk", desk.x, 0f, desk.z, 3.2f, 1.02f, 0.62f, Walnut, 0.05f);
			Box(lobby, "DeskTop", desk.x, 1.02f, desk.z, 3.4f, 0.07f, 0.76f, CrmTheme.Hex(0xEFE7DA), 0.03f);
			Box(lobby, "DeskLine", desk.x, 0.45f, desk.z - 0.32f, 3f, 0.05f, 0.02f, Gold, 0.01f);
			var tablet = ShapeKit.Group(lobby, "Tablet", new Vector3(desk.x + 0.5f, 1.1f, desk.z + 0.05f), 180f);
			tablet.localRotation = Quaternion.Euler(-60f, 0f, 0f);
			Box(tablet, "Case", 0f, 0f, 0f, 0.42f, 0.28f, 0.02f, Ink, 0.01f);
			ShapeKit.Round(lobby, "Bell", new Vector3(desk.x - 0.7f, 1.13f, desk.z - 0.15f), 0.13f, 0.08f, Gold);
			var sign = GrayboxBuilder.Text(lobby, "Reception", "RECEPTION", new Vector3(desk.x, 0.72f, desk.z - 0.325f), Quaternion.identity, 0.032f, CrmTheme.Hex(0xF4EBD9), ShapeKit.Folder + "/Materials").gameObject.AddComponent<SignText>();
			sign.English = "RECEPTION";
			// The runner from the door, sofa and armchairs.
			Box(lobby, "Runner", 2.6f, 0.012f, -2.3f, 1.7f, 0.02f, 5.2f, CrmTheme.Hex(0x7A3F3A), 0.005f);
			Box(lobby, "LobbyRug", 6.3f, 0.012f, -3.1f, 4f, 0.02f, 2.7f, CrmTheme.Hex(0xD9CBB0), 0.005f);
			Box(lobby, "Sofa", 6.4f, 0.08f, -2f, 2.3f, 0.38f, 0.8f, Green, 0.1f);
			Box(lobby, "SofaBack", 6.4f, 0.3f, -1.68f, 2.3f, 0.6f, 0.2f, Green, 0.08f);
			Armchair(lobby, 4.7f, -3.5f, 70f, Gold);
			Armchair(lobby, 8.2f, -3.6f, -70f, Gold);
			ShapeKit.Round(lobby, "Table", new Vector3(6.4f, 0.2f, -3.2f), 0.9f, 0.38f, Walnut);
			// The desk of the booking manager.
			Box(lobby, "Office", 7.7f, 0.7f, -0.45f, 1.5f, 0.06f, 0.6f, Oak);
			foreach (var x in new[] { 7.02f, 8.38f }) Box(lobby, "OfficeLeg", x, 0f, -0.45f, 0.06f, 0.7f, 0.55f, Oak, 0.01f);
			Box(lobby, "Laptop", 7.7f, 0.76f, -0.45f, 0.42f, 0.03f, 0.3f, Ink, 0.01f);
			foreach (var (x, z) in new[] { (1.25f, -4.5f), (4f, -4.5f), (8.5f, 1.5f), (4.9f, 2.5f), (-3.4f, -4.5f) }) Plant(lobby, x, z, 1.1f);

			// Breakfast room: a low wall, three tables, the counter of the cook.
			Box(lobby, "Divider", -3.05f, 0f, -3.45f, 0.12f, 0.95f, 3.1f, Wall);
			Box(lobby, "BreakfastRug", -6.4f, 0.01f, -3f, 4.6f, 0.015f, 3.3f, CrmTheme.Hex(0xC9D3C4), 0.005f);
			for (var i = 0; i < 3; i++)
			{
				var at = HotelPlan.TableAt(i);
				ShapeKit.Round(lobby, "BreakfastTable", at + Vector3.up * 0.73f, 0.86f, 0.05f, Linen);
				ShapeKit.Round(lobby, "TableFoot", at + Vector3.up * 0.36f, 0.12f, 0.7f, Ink);
				ShapeKit.Round(lobby, "Vase", at + Vector3.up * 0.84f, 0.09f, 0.16f, Gold);
				foreach (var side in new[] { -1f, 1f }) Box(lobby, "Chair", at.x + side * 0.75f, 0f, at.z, 0.42f, 0.44f, 0.42f, Oak, 0.07f);
			}
			Box(lobby, "Buffet", -6.4f, 0f, -0.95f, 4.2f, 0.92f, 0.6f, Oak);
			Box(lobby, "BuffetTop", -6.4f, 0.92f, -0.95f, 4.3f, 0.06f, 0.7f, Linen);
			foreach (var (x, colour) in new[] { (-8f, CrmTheme.Hex(0xE0A23B)), (-7.4f, CrmTheme.Hex(0xC2452F)), (-6.8f, CrmTheme.Hex(0x5FA777)), (-5f, CrmTheme.Hex(0xC79A6B)) })
			{
				ShapeKit.Round(lobby, "Dish", new Vector3(x, 1f, -0.98f), 0.42f, 0.04f, Color.white);
				ShapeKit.Ball(lobby, "Food", new Vector3(x, 1.05f, -0.98f), new Vector3(0.3f, 0.16f, 0.3f), colour);
			}
			Box(lobby, "CoffeeMachine", -5.8f, 0.98f, -0.92f, 0.5f, 0.42f, 0.42f, Ink, 0.05f);
			Box(lobby, "Fridge", -8.6f, 0f, 0.1f, 0.65f, 1.7f, 0.6f, Stone, 0.04f);
			// The name over the door hangs on the back wall of the stair, where the camera sees it.
			var name = GrayboxBuilder.Text(lobby, "Name", "HOTEL", new Vector3(6.75f, 2.72f, B - 0.03f), Quaternion.identity, 0.05f, Gold, ShapeKit.Folder + "/Materials").gameObject.AddComponent<SignText>();
			name.English = "HOTEL";
		}

		static void Stairs(Transform low, Transform high)
		{
			var stairs = ShapeKit.Group(low, "Stairs");
			const int steps = 14;
			var run = (HotelPlan.StairLow - HotelPlan.StairHigh) / steps;
			for (var i = 0; i < steps; i++)
			{
				var top = H * (i + 1) / steps;
				Box(stairs, "Step", HotelPlan.StairX, top - 0.22f, HotelPlan.StairLow - run * (i + 0.5f), HotelPlan.StairHalf * 2f, 0.22f, run + 0.02f, i % 2 == 0 ? Walnut : CrmTheme.Hex(0x845A3C), 0.015f);
			}
			// The rail around the hole upstairs.
			var rail = ShapeKit.Group(high, "Rail");
			const float left = -W + 13.5f;
			Box(rail, "RailTop", left + 0.8f, 0.95f, HotelPlan.CorridorTo, 1.5f, 0.06f, 0.06f, Walnut, 0.02f);
			Box(rail, "RailTop", W - 0.65f, 0.95f, HotelPlan.CorridorTo, 1.3f, 0.06f, 0.06f, Walnut, 0.02f);
			for (var x = left + 0.1f; x < W; x += 0.3f)
				if (x < left + 1.6f || x > W - 1.35f) Box(rail, "Baluster", x, 0f, HotelPlan.CorridorTo, 0.04f, 0.95f, 0.04f, Walnut, 0.01f);
		}

		static Light Lamp(Transform parent, float x, float z, float range)
		{
			var lamp = new GameObject("Lamp", typeof(Light)).GetComponent<Light>();
			lamp.transform.SetParent(parent, false);
			lamp.transform.localPosition = new Vector3(x, 2.5f, z);
			(lamp.type, lamp.range, lamp.color) = (LightType.Point, range, CrmTheme.Hex(0xFFC773));
			return lamp;
		}
	}
}
