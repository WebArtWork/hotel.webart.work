using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using ITKamianets.Engine.VRoom;
using UnityEngine;
using ITKamianets.Engine.Software;

namespace WebArtWork.Hotel
{
	/// <summary>
	/// The hotel that somebody drew in VRoom, read by the id of one project: its ground floor and its second floor take the place of
	/// the walls and the furniture. Its roof and its stair are not drawn: the stair of the hotel stays where it is.
	/// </summary>
	public sealed class HotelDesigns : MonoBehaviour
	{
		/// <summary>Tests answer instead of the network.</summary>
		public static Func<string, string, Task<VRoomClient.Answer>> Ask;

		HotelGame _game;
		VRoomClient _client;
		readonly VRoomRoom[] _rooms = new VRoomRoom[HotelPlan.Floors];
		string _shown, _loading;
		(string Id, string Text) _problem;
		/// <summary>What of the building is switched off while a design stands there.</summary>
		readonly List<Renderer> _hidden = new List<Renderer>();
		readonly List<Collider> _open = new List<Collider>();
		readonly List<(Transform Thing, Vector3 At, Quaternion Turn)> _moved = new List<(Transform, Vector3, Quaternion)>();

		public event Action Changed;

		public void Begin(HotelGame game)
		{
			_game = game;
			_client = new VRoomClient(Path.Combine(HotelGame.SaveDirectory ?? Application.persistentDataPath, SoftwareLibrary.Interiors.Id), Ask);
			Array.Clear(HotelPlan.Designs, 0, HotelPlan.Designs.Length);
		}

		void OnDestroy() => Array.Clear(HotelPlan.Designs, 0, HotelPlan.Designs.Length);

		public bool IsLoading => _loading != null;
		public bool IsShown(int floor) => HotelPlan.Designs[floor] != null;
		public string Problem => _problem.Id != null && _problem.Id == _game.Hotel.State.Design ? _problem.Text : null;

		/// <summary>Takes a link or an id from the user. A text is the reason why not.</summary>
		public string Use(string text)
		{
			var id = VRoomProject.FindId(text);
			if (id == null) return "There is no project id in this text";
			_problem = default;
			return _game.Hotel.SetDesign(id);
		}

		/// <summary>Brings the scene to what the hotel has: loads what is missing and takes away what is not used any more.</summary>
		public void Show()
		{
			var design = _game.Hotel.State.Design;
			if (_shown != null && _shown != design) Remove();
			if (design == null || _shown == design || _loading != null || _problem.Id == design) return;
			Load(design);
		}

		void Update()
		{
			var building = _game.Building;
			for (var floor = 0; floor < HotelPlan.Floors; floor++)
			{
				var room = _rooms[floor];
				if (room == null || !IsShown(floor)) continue;
				var seen = building.IsInside || building.Floor == floor;
				var holder = room.transform.parent.gameObject;
				if (holder.activeSelf != seen) holder.SetActive(seen);
				if (room.Inside != building.IsInside) room.Inside = building.IsInside;
			}
		}

		async void Load(string id)
		{
			_loading = id;
			string problem;
			try { problem = await Read(id); }
			catch (Exception error)
			{
				Debug.LogException(error);
				problem = "This room cannot be read";
			}
			if (this == null) return;
			_loading = null;
			if (problem != null) _problem = (id, problem);
			Changed?.Invoke();
		}

		async Task<string> Read(string id)
		{
			var (project, failed) = await _client.Project(id, false);
			switch (failed)
			{
				case VRoomProblem.None: break;
				case VRoomProblem.NotFound: return "VRoom has no project with this id";
				case VRoomProblem.Private: return "This project is private: share it by link in VRoom";
				case VRoomProblem.Offline: return "VRoom does not answer. Check the internet and try again.";
				default: return "This room cannot be read";
			}
			var (placed, problem) = FloorPlan.Fit(project);
			if (problem != null) return problem;
			var catalog = await _client.Catalog(false);
			var floors = new List<VRoomProject> { placed };
			if (placed.Upper != null) floors.Add(placed.Upper);
			// Each floor is built by itself, at the height of the hotel and with its stair.
			placed.Upper = null;
			var rooms = new VRoomRoom[floors.Count];
			var plans = new FloorPlan[floors.Count];
			for (var floor = 0; floor < floors.Count; floor++)
			{
				await FinishCatalog.Prepare(VRoomRoom.FinishesOf(floors[floor]));
				if (this == null || _game.Hotel.State.Design != id) return Drop(rooms, null);

				var holder = new GameObject("Design floor " + (floor + 1));
				holder.transform.SetParent(_game.Building.transform, false);
				var room = rooms[floor] = VRoomRoom.Build(floors[floor], catalog, holder.transform, new Vector2(0.47f, 0.88f), (piece, model) => Vector3.one * 0.6f);
				// Under the ground until all is ready: what is switched off cannot load.
				holder.transform.position = Vector3.down * 200f;
				await room.Furnish(_client.Model, catalog, Application.isMobilePlatform);
				if (this == null) return null;
				if (holder == null || _game.Hotel.State.Design != id) return Drop(rooms, null);
				var (plan, lacks) = FloorPlan.Read(room, floor);
				if (lacks != null) return Drop(rooms, lacks);
				plans[floor] = plan;
			}
			// Both floors or neither: a hotel is not left half drawn.
			for (var floor = 0; floor < floors.Count; floor++)
			{
				_rooms[floor] = rooms[floor];
				rooms[floor].transform.parent.position = new Vector3(0f, floor * HotelPlan.FloorHeight + 0.015f, 0f);
				HotelPlan.Designs[floor] = plans[floor];
				Collide(rooms[floor], plans[floor]);
			}
			_shown = id;
			for (var floor = 0; floor < floors.Count; floor++) TakeAway(floor, plans[floor]);
			// Where people stood and walked was in the walls before.
			_game.People.Clear();
			return null;
		}

		static string Drop(VRoomRoom[] rooms, string problem)
		{
			foreach (var room in rooms)
				if (room != null) Destroy(room.transform.parent.gameObject);
			return problem;
		}

		/// <summary>What one bumps into while working.</summary>
		static void Collide(VRoomRoom room, FloorPlan plan)
		{
			void Box(string name, Vector3 middle, Vector3 size, float yaw)
			{
				var box = new GameObject(name).AddComponent<BoxCollider>();
				box.transform.SetParent(room.transform, false);
				box.transform.localPosition = middle;
				box.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
				box.size = size;
			}
			foreach (var wall in plan.Project.Walls)
				foreach (var (from, to) in FloorPlan.Solid(wall))
				{
					var along = to - from;
					var middle = (from + to) / 2f;
					Box("Wall", new Vector3(middle.x, 1.4f, middle.y), new Vector3(wall.Thickness, 2.8f, along.magnitude), Mathf.Atan2(along.x, along.y) * Mathf.Rad2Deg);
				}
			foreach (var thing in room.Things) Box("Piece", new Vector3(thing.Piece.X, thing.Piece.Y + thing.Size.y / 2f, thing.Piece.Z), thing.Size, thing.Piece.Angle);
		}

		/// <summary>The walls and the furniture of the game go; floors, the stair and what shows the state of a room stay.</summary>
		void TakeAway(int floor, FloorPlan plan)
		{
			var house = _game.Building.transform;
			var storey = house.Find("Floor " + (floor + 1));
			foreach (Transform part in storey)
			{
				if (part.name.StartsWith("Ground", StringComparison.Ordinal) || part.name == "Slab" || part.name.StartsWith("Stair", StringComparison.Ordinal) || part.name == "WorkTools" || part.name == "LinenCart") continue;
				foreach (var shape in part.GetComponentsInChildren<Renderer>(true))
				{
					if (shape.name == "Plate" || shape.name.StartsWith("Number", StringComparison.Ordinal) || !shape.enabled) continue;
					shape.enabled = false;
					_hidden.Add(shape);
				}
				// And what one bumps into there: the furniture and the bathroom walls of the hotel.
				foreach (var box in part.GetComponentsInChildren<Collider>(true))
					if (box.enabled && box.transform.parent.name.StartsWith("Blocks", StringComparison.Ordinal)) { box.enabled = false; _open.Add(box); }
			}
			if (floor == 0)
				foreach (var shape in house.Find("Facade").GetComponentsInChildren<Renderer>(true))
				{
					shape.enabled = false;
					_hidden.Add(shape);
				}
			// What somebody inside sees and bumps into on this floor. The floors, the outer walls and the stair stay.
			var inside = _game.Building.Inside.transform;
			foreach (Transform part in inside)
			{
				if (part.name == "Blocks" || part.name == "Ceiling" || (part.position.y > HotelPlan.FloorHeight - 0.5f ? 1 : 0) != floor) continue;
				foreach (var shape in part.GetComponentsInChildren<Renderer>(true))
					if (shape.enabled) { shape.enabled = false; _hidden.Add(shape); }
			}
			foreach (var box in inside.Find("Blocks").GetComponentsInChildren<Collider>(true))
			{
				var at = box.transform.position.y;
				if (box.name == "Shell" || (floor == 0 ? at > HotelPlan.FloorHeight : at < HotelPlan.FloorHeight)) continue;
				if (box.enabled) { box.enabled = false; _open.Add(box); }
			}
			MoveTools(storey, floor, plan);
			foreach (var view in _game.Building.Rooms)
			{
				var place = Catalog.Place(view.Number);
				if (place.Floor != floor) continue;
				var area = plan.Rooms[view.Number % 100 - 1];
				var door = plan.Doors[view.Number % 100 - 1];
				var at = new Vector3(door.x, floor * HotelPlan.FloorHeight + HotelPlan.InnerWall + 0.2f, door.y);
				var root = view.Plate.transform.parent;
				Move(view.Plate.transform, at);
				foreach (Transform child in root)
					if (child.name == "Number " + view.Number) Move(child, at + Vector3.forward * (child.localRotation.eulerAngles.y > 90f ? 0.06f : -0.06f));
				Move(view.Lamp.transform, new Vector3(area.center.x, view.Lamp.transform.position.y, area.center.y));
			}
		}

		/// <summary>What one works with goes where the design has its place: the computer on its reception desk, the pan on its stove.</summary>
		void MoveTools(Transform storey, int floor, FloorPlan plan)
		{
			void Bring(Transform thing, Place place, int index)
			{
				var (usual, now) = (WorkPlaces.Usual(place, index).At, WorkPlaces.Of(place, index).At);
				var turn = Quaternion.identity;
				var desk = place == Place.Computer || place == Place.Terminal || place == Place.Phone;
				var drawn = desk ? plan.Find(Thing.Desk) : null;
				if (drawn != null && drawn.Count > 0) turn = Quaternion.LookRotation(new Vector3(-drawn[0].Front.x, 0f, -drawn[0].Front.y));
				Move(thing, now + turn * (thing.position - usual));
				thing.rotation = turn * thing.rotation;
			}
			var cart = storey.Find("LinenCart");
			if (cart != null) Bring(cart, Place.Linen, floor);
			var tools = storey.Find("WorkTools");
			if (tools == null) return;
			foreach (Transform thing in tools)
				foreach (var (name, place) in Tools)
				{
					if (!thing.name.StartsWith(name, StringComparison.Ordinal)) continue;
					Bring(thing, place, 0);
					break;
				}
		}

		/// <summary>The names the builder gives these things begin so.</summary>
		static readonly (string Name, Place Place)[] Tools =
		{
			("Screen", Place.Computer), ("Terminal", Place.Terminal), ("Phone", Place.Phone), ("Handset", Place.Phone), ("Key", Place.Keys), ("Tool", Place.Tools),
			("Stove", Place.Stove), ("Coffee", Place.Coffee), ("Fridge", Place.Fridge), ("Laptop", Place.Office),
		};

		void Move(Transform thing, Vector3 to)
		{
			_moved.Add((thing, thing.position, thing.rotation));
			thing.position = to;
		}

		void Remove()
		{
			if (_shown != null && _game.People != null) _game.People.Clear();
			Drop(_rooms, null);
			Array.Clear(_rooms, 0, _rooms.Length);
			Array.Clear(HotelPlan.Designs, 0, HotelPlan.Designs.Length);
			_shown = null;
			foreach (var shape in _hidden)
				if (shape != null) shape.enabled = true;
			foreach (var box in _open)
				if (box != null) box.enabled = true;
			_hidden.Clear();
			_open.Clear();
			for (var i = _moved.Count - 1; i >= 0; i--) _moved[i].Thing.SetPositionAndRotation(_moved[i].At, _moved[i].Turn);
			_moved.Clear();
		}
	}
}
