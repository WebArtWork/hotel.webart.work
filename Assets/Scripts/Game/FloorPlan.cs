using System;
using System.Collections.Generic;
using ITKamianets.Engine.VRoom;
using UnityEngine;

namespace WebArtWork.Hotel
{
	/// <summary>What a piece of furniture of a VRoom project is for the hotel. The words are in VROOM.md.</summary>
	public enum Thing { Decoration, Bed, Wardrobe, Bath, Shower, Radiator, Desk, Buffet, Stove, Fridge, Table, Office, Keys, Linen, Tools }

	/// <summary>
	/// One floor of the hotel as somebody drew it in VRoom: where its bedrooms are, what stands where and how people walk. What the
	/// design does not have stays at the usual place, moved to the nearest free floor.
	/// </summary>
	public sealed class FloorPlan
	{
		/// <summary>A wall of a design may stand a little outside the hotel.</summary>
		const float Spare = 0.2f, Person = 0.17f;

		public int Floor { get; private set; }
		/// <summary>The bedrooms in the order of the room numbers of the floor.</summary>
		public readonly List<Rect> Rooms = new List<Rect>();
		/// <summary>Where one stands behind the door of each bedroom.</summary>
		public readonly List<Vector2> Doors = new List<Vector2>();
		/// <summary>Where the front door is; only the first floor has one.</summary>
		public float DoorX { get; private set; }
		public VRoomProject Project { get; private set; }

		WalkMap _map;
		readonly List<(Thing Kind, Vector2 At, Vector2 Front, Vector2 Size, float Top)> _things = new List<(Thing, Vector2, Vector2, Vector2, float)>();

		/// <summary>
		/// The project moved into the walls of the hotel with both its floors, or why it does not fit, in English. The front door of
		/// the ground floor is turned to the street, and the second floor turns and moves with it.
		/// </summary>
		public static (VRoomProject Project, string Problem) Fit(VRoomProject project)
		{
			if (VRoomGeometry.Outline(project).Count < 3) return (null, "There is no room in this project yet");
			if (!VRoomGeometry.Entrance(project, out _, out _)) return (null, "The room needs a door in an outside wall");
			project = VRoomGeometry.FaceStreet(project, Vector2.zero);
			var size = VRoomGeometry.Bounds(project);
			project = project.Placed(0f, -size.center.x, HotelPlan.Front - size.yMin);
			if (!Inside(project)) return (null, "This design is bigger than the hotel");
			if (project.Upper != null && VRoomGeometry.Outline(project.Upper).Count < 3) project.Upper = null;
			if (project.Upper != null && !Inside(project.Upper)) return (null, "This design is bigger than the hotel");
			return (project, null);
		}

		static bool Inside(VRoomProject project)
		{
			var size = VRoomGeometry.Bounds(project);
			return size.xMin >= -HotelPlan.HalfWidth - Spare && size.xMax <= HotelPlan.HalfWidth + Spare && size.yMin >= HotelPlan.Front - Spare && size.yMax <= HotelPlan.Back + Spare;
		}

		public static Thing KindOf(VRoomThing thing)
		{
			var words = new List<string>();
			if (thing.Model != null)
			{
				foreach (var tag in thing.Model.Tags)
					if (tag.StartsWith("hotel:", StringComparison.OrdinalIgnoreCase) && Enum.TryParse<Thing>(tag.Substring(6), true, out var tagged)) return tagged;
				words.Add(thing.Model.Slug ?? "");
			}
			words.Add(thing.Piece.Title ?? "");
			var name = string.Join(" ", words).ToLowerInvariant();
			bool Has(params string[] any) => Array.Exists(any, name.Contains);
			if (Has("bedside", "tumb", "тумб")) return Thing.Decoration;
			if (Has("reception", "рецепц")) return Thing.Desk;
			if (Has("bed", "lizhko", "ліжко")) return Thing.Bed;
			if (Has("wardrobe", "shafa", "шафа")) return Thing.Wardrobe;
			if (Has("shower", "dush", "душ")) return Thing.Shower;
			if (Has("bath", "toilet", "vanna", "ванна", "унітаз")) return Thing.Bath;
			if (Has("radiator", "batare", "батаре", "радіатор")) return Thing.Radiator;
			if (Has("buffet", "counter", "буфет")) return Thing.Buffet;
			if (Has("stove", "oven", "plyta", "плита")) return Thing.Stove;
			if (Has("fridge", "refrig", "холодильник")) return Thing.Fridge;
			if (Has("office", "desk", "письмов")) return Thing.Office;
			if (Has("table", "stil-", "стіл")) return Thing.Table;
			return Thing.Decoration;
		}

		/// <summary>The floor of a room that is built and furnished. The problem says what the design lacks.</summary>
		public static (FloorPlan Plan, string Problem) Read(VRoomRoom room, int floor)
		{
			var project = room.Project;
			var plan = new FloorPlan { Floor = floor, Project = project };
			var grid = new RoomGrid(project);
			foreach (var thing in room.Things)
			{
				var turn = Mathf.Abs(Mathf.Sin(thing.Piece.Angle * Mathf.Deg2Rad)) > 0.7f;
				var size = turn ? new Vector2(thing.Size.z, thing.Size.x) : new Vector2(thing.Size.x, thing.Size.z);
				plan._things.Add((KindOf(thing), thing.Floor, thing.Front, size, thing.Top));
			}

			var map = plan._map = new WalkMap(Rect.MinMaxRect(-HotelPlan.HalfWidth - 0.5f, HotelPlan.Front - 0.5f, HotelPlan.HalfWidth + 0.5f, HotelPlan.Back + 0.5f));
			var outline = VRoomGeometry.Outline(project);
			map.BlockWhere(point => !VRoomGeometry.Inside(outline, point));
			foreach (var wall in project.Walls)
				foreach (var (from, to) in Solid(wall)) map.BlockLine(from, to, wall.Thickness / 2f + Person);
			foreach (var thing in room.Things) map.BlockBox(thing.Floor, new Vector2(thing.Size.x, thing.Size.z), thing.Piece.Angle, Person * 0.7f);
			// The stair of the hotel stays where it is.
			map.BlockBox(new Vector2(HotelPlan.StairX, (HotelPlan.StairLow + HotelPlan.StairHigh) / 2f), new Vector2(HotelPlan.StairHalf * 2f, HotelPlan.StairLow - HotelPlan.StairHigh), 0f, Person);

			var start = new Vector2(HotelPlan.StairX, HotelPlan.Corridor);
			if (floor == 0)
			{
				VRoomGeometry.Entrance(project, out var front, out var door);
				plan.DoorX = VRoomGeometry.At(front, door.At).x;
				start = new Vector2(plan.DoorX, HotelPlan.Front + 0.7f);
			}
			map.Reach(map.StandNear(start, 3f) ?? start);

			var regions = new List<int>();
			foreach (var thing in plan._things)
			{
				if (thing.Kind != Thing.Bed) continue;
				var region = grid.RoomAt(thing.At);
				if (region >= 0 && !regions.Contains(region)) regions.Add(region);
			}
			var needed = 0;
			foreach (var place in Catalog.Rooms)
				if (place.Floor == floor) needed++;
			if (regions.Count < needed) return (null, floor == 0 ? "The first floor needs three rooms with a bed, each with its own walls" : "The second floor needs seven rooms with a bed, each with its own walls");

			var found = new List<(Rect Area, Vector2 Door)>();
			foreach (var region in regions)
			{
				var parts = grid.Rectangles(region);
				var area = parts[0];
				foreach (var part in parts) area = Rect.MinMaxRect(Mathf.Min(area.xMin, part.xMin), Mathf.Min(area.yMin, part.yMin), Mathf.Max(area.xMax, part.xMax), Mathf.Max(area.yMax, part.yMax));
				if (!(DoorOf(project, grid, region) is Vector2 inside) || map.StandNear(inside, 0.6f) == null) return (null, "A room with a bed cannot be reached: check its door");
				found.Add((area, inside));
			}
			// As the rooms are numbered: those at the back first, from left to right.
			found.Sort((a, b) =>
			{
				var back = (b.Area.center.y > HotelPlan.Corridor).CompareTo(a.Area.center.y > HotelPlan.Corridor);
				return back != 0 ? back : a.Area.center.x.CompareTo(b.Area.center.x);
			});
			for (var i = 0; i < needed; i++)
			{
				plan.Rooms.Add(found[i].Area);
				plan.Doors.Add(found[i].Door);
			}
			return (plan, null);
		}

		static Vector2? DoorOf(VRoomProject project, RoomGrid grid, int region)
		{
			foreach (var wall in project.Walls)
				foreach (var opening in wall.Openings)
				{
					if (opening.Window) continue;
					var at = VRoomGeometry.At(wall, opening.At);
					var along = (VRoomGeometry.End(wall) - VRoomGeometry.Start(wall)).normalized;
					var across = new Vector2(-along.y, along.x);
					foreach (var side in new[] { 1f, -1f })
						if (grid.RoomAt(at + across * side * 0.45f) == region) return at + across * side * 0.5f;
				}
			return null;
		}

		/// <summary>The parts of a wall between its doors.</summary>
		public static IEnumerable<(Vector2 From, Vector2 To)> Solid(VRoomWall wall)
		{
			var length = VRoomGeometry.Length(wall);
			var doors = wall.Openings.FindAll(opening => !opening.Window);
			doors.Sort((a, b) => a.At.CompareTo(b.At));
			var from = 0f;
			foreach (var door in doors)
			{
				var to = door.At - door.Width / 2f;
				if (to - from > 0.05f) yield return (VRoomGeometry.At(wall, from), VRoomGeometry.At(wall, to));
				from = door.At + door.Width / 2f;
			}
			if (length - from > 0.05f) yield return (VRoomGeometry.At(wall, from), VRoomGeometry.At(wall, length));
		}

		// ---- Where to stand and how to walk ----

		/// <summary>The nearest free floor, inside an area when one is given.</summary>
		public Vector2 Stand(Vector2 point, Rect? area = null)
		{
			if (area is Rect inside && _map.StandWhere(point, 8f, inside.Contains) is Vector2 within) return within;
			return _map.StandNear(point, 8f) ?? point;
		}

		public Vector2[] Way(Vector2 from, Vector2 to) => _map.Way(from, to);

		/// <summary>The pieces of a kind, inside an area when one is given.</summary>
		public List<(Vector2 At, Vector2 Front, Vector2 Size, float Top)> Find(Thing kind, Rect? area = null)
		{
			var found = new List<(Vector2, Vector2, Vector2, float)>();
			foreach (var thing in _things)
				if (thing.Kind == kind && (area == null || area.Value.Contains(thing.At))) found.Add((thing.At, thing.Front, thing.Size, thing.Top));
			return found;
		}
	}
}
