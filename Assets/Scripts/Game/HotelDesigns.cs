using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using ITKamianets.Engine.VRoom;
using UnityEngine;

namespace WebArtWork.Hotel
{
	/// <summary>
	/// A floor that somebody drew in VRoom, read by the id of its project. It takes the place of the walls and the furniture of the
	/// floor. The roof of the project, its stair and its upper floors are not read: each floor of the hotel is a project of its own.
	/// </summary>
	public sealed class HotelDesigns : MonoBehaviour
	{
		/// <summary>Tests answer instead of the network.</summary>
		public static Func<string, string, Task<VRoomClient.Answer>> Ask;

		HotelGame _game;
		VRoomClient _client;
		readonly (string Id, VRoomRoom Room)[] _shown = new (string, VRoomRoom)[HotelPlan.Floors];
		readonly string[] _loading = new string[HotelPlan.Floors];
		readonly (string Id, string Text)[] _problems = new (string, string)[HotelPlan.Floors];
		/// <summary>What of the building is switched off while a design stands there.</summary>
		readonly List<Renderer>[] _hidden = { new List<Renderer>(), new List<Renderer>() };
		readonly List<Collider>[] _open = { new List<Collider>(), new List<Collider>() };
		readonly List<(Transform Thing, Vector3 At, Quaternion Turn)> _moved = new List<(Transform, Vector3, Quaternion)>();

		public event Action Changed;

		public void Begin(HotelGame game)
		{
			_game = game;
			_client = new VRoomClient(Path.Combine(HotelGame.SaveDirectory ?? Application.persistentDataPath, SoftwareLibrary.Interiors.Id), Ask);
			Array.Clear(HotelPlan.Designs, 0, HotelPlan.Designs.Length);
		}

		void OnDestroy() => Array.Clear(HotelPlan.Designs, 0, HotelPlan.Designs.Length);

		public bool IsLoading(int floor) => _loading[floor] != null;
		public bool IsShown(int floor) => HotelPlan.Designs[floor] != null;
		public string ProblemOf(int floor) => _problems[floor].Id != null && _problems[floor].Id == _game.Hotel.DesignOf(floor) ? _problems[floor].Text : null;

		/// <summary>Takes a link or an id from the user. A text is the reason why not.</summary>
		public string Use(int floor, string text)
		{
			var id = VRoomProject.FindId(text);
			if (id == null) return "There is no project id in this text";
			_problems[floor] = default;
			return _game.Hotel.SetDesign(floor, id);
		}

		/// <summary>Brings the scene to what the hotel has: loads what is missing and takes away what is not used any more.</summary>
		public void Show()
		{
			for (var floor = 0; floor < HotelPlan.Floors; floor++)
			{
				var design = _game.Hotel.DesignOf(floor);
				if (_shown[floor].Room != null && _shown[floor].Id != design) Remove(floor);
				if (design == null || _shown[floor].Id == design || _loading[floor] != null || _problems[floor].Id == design) continue;
				Load(floor, design);
			}
		}

		void Update()
		{
			var building = _game.Building;
			for (var floor = 0; floor < HotelPlan.Floors; floor++)
			{
				var room = _shown[floor].Room;
				if (room == null || !IsShown(floor)) continue;
				var seen = building.IsInside || building.Floor == floor;
				var holder = room.transform.parent.gameObject;
				if (holder.activeSelf != seen) holder.SetActive(seen);
				if (room.Inside != building.IsInside) room.Inside = building.IsInside;
			}
		}

		async void Load(int floor, string id)
		{
			_loading[floor] = id;
			string problem;
			try { problem = await Read(floor, id); }
			catch (Exception error)
			{
				Debug.LogException(error);
				problem = "This room cannot be read";
			}
			if (this == null) return;
			_loading[floor] = null;
			if (problem != null) _problems[floor] = (id, problem);
			Changed?.Invoke();
		}

		async Task<string> Read(int floor, string id)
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
			var (placed, problem) = FloorPlan.Fit(project, floor);
			if (problem != null) return problem;
			var catalog = await _client.Catalog(false);
			await FinishCatalog.Prepare(VRoomRoom.FinishesOf(placed));
			if (this == null || _game.Hotel.DesignOf(floor) != id) return null;

			var holder = new GameObject("Design floor " + (floor + 1));
			holder.transform.SetParent(_game.Building.transform, false);
			var room = VRoomRoom.Build(placed, catalog, holder.transform, new Vector2(0.47f, 0.88f), (piece, model) => Vector3.one * 0.6f);
			// Under the ground until it is ready: what is switched off cannot load.
			holder.transform.position = Vector3.down * 200f;
			await room.Furnish(_client.Model, catalog, Application.isMobilePlatform);
			if (this == null || holder == null) return null;
			if (_game.Hotel.DesignOf(floor) != id)
			{
				Destroy(holder);
				return null;
			}
			var (plan, lacks) = FloorPlan.Read(room, floor);
			if (lacks != null)
			{
				Destroy(holder);
				return lacks;
			}
			holder.transform.position = new Vector3(0f, floor * HotelPlan.FloorHeight + 0.015f, 0f);
			HotelPlan.Designs[floor] = plan;
			_shown[floor] = (id, room);
			Collide(room, plan);
			TakeAway(floor, plan);
			return null;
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
					_hidden[floor].Add(shape);
				}
			}
			if (floor == 0)
				foreach (var shape in house.Find("Facade").GetComponentsInChildren<Renderer>(true))
				{
					shape.enabled = false;
					_hidden[floor].Add(shape);
				}
			// The walls for somebody inside: those of this floor, not the stair.
			foreach (var box in _game.Building.Inside.GetComponentsInChildren<Collider>(true))
			{
				var at = box.transform.position.y;
				if (box.name.StartsWith("Stair", StringComparison.Ordinal) || (floor == 0 ? at > HotelPlan.FloorHeight : at < HotelPlan.FloorHeight) || at < 0.05f) continue;
				if (box.enabled) { box.enabled = false; _open[floor].Add(box); }
				if (box.TryGetComponent<Renderer>(out var shape) && shape.enabled) { shape.enabled = false; _hidden[floor].Add(shape); }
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

		void Remove(int floor)
		{
			Destroy(_shown[floor].Room.transform.parent.gameObject);
			_shown[floor] = default;
			HotelPlan.Designs[floor] = null;
			foreach (var shape in _hidden[floor])
				if (shape != null) shape.enabled = true;
			foreach (var box in _open[floor])
				if (box != null) box.enabled = true;
			_hidden[floor].Clear();
			_open[floor].Clear();
			for (var i = _moved.Count - 1; i >= 0; i--)
			{
				var (thing, at, turn) = _moved[i];
				if ((at.y > HotelPlan.FloorHeight * 0.9f ? 1 : 0) != floor) continue;
				thing.SetPositionAndRotation(at, turn);
				_moved.RemoveAt(i);
			}
		}
	}
}
