using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using ITKamianets.Engine.VRoom;
using UnityEngine;

namespace WebArtWork.Hotel
{
	/// <summary>
	/// Rooms that somebody drew in VRoom. A design is read by its id, turned with its door to the corridor and put in the place of the
	/// furniture of the game, if it is not bigger than the room. Loading it again does exactly the same.
	/// </summary>
	public sealed class RoomDesigns : MonoBehaviour
	{
		/// <summary>A wall may stand a little in the wall of the hotel.</summary>
		const float Spare = 0.2f;

		/// <summary>Tests answer instead of the network.</summary>
		public static Func<string, string, Task<VRoomClient.Answer>> Ask;

		HotelGame _game;
		VRoomClient _client;
		readonly Dictionary<int, (string Id, GameObject Room)> _shown = new Dictionary<int, (string, GameObject)>();
		readonly Dictionary<int, string> _loading = new Dictionary<int, string>();
		/// <summary>What went wrong with a room, in English.</summary>
		readonly Dictionary<int, (string Id, string Text)> _problems = new Dictionary<int, (string, string)>();

		public event Action Changed;

		public void Begin(HotelGame game)
		{
			_game = game;
			_client = new VRoomClient(Path.Combine(HotelGame.SaveDirectory ?? Application.persistentDataPath, SoftwareLibrary.Interiors.Id), Ask);
		}

		public bool IsLoading(int number) => _loading.ContainsKey(number);
		public string ProblemOf(int number) => _problems.TryGetValue(number, out var problem) ? problem.Text : null;
		public bool IsShown(int number) => _shown.ContainsKey(number);

		/// <summary>Takes a link or an id from the player. A text is the reason why not.</summary>
		public string Use(int number, string text)
		{
			var id = VRoomProject.FindId(text);
			if (id == null) return "There is no project id in this text";
			_problems.Remove(number);
			return _game.Hotel.SetDesign(number, id);
		}

		/// <summary>Brings the scene to what the hotel has: loads what is missing and takes away what is not used any more.</summary>
		public void Show()
		{
			foreach (var view in _game.Building.Rooms)
			{
				var design = _game.Hotel.RoomOf(view.Number)?.Design;
				if (_shown.TryGetValue(view.Number, out var shown) && shown.Id != design)
				{
					Destroy(shown.Room);
					_shown.Remove(view.Number);
				}
				var own = design == null || !_shown.ContainsKey(view.Number);
				if (view.Set.activeSelf != own) view.Set.SetActive(own);
				if (design == null || _shown.ContainsKey(view.Number) || _loading.ContainsKey(view.Number)) continue;
				if (_problems.TryGetValue(view.Number, out var problem) && problem.Id == design) continue;
				Load(view, design);
			}
		}

		async void Load(RoomView view, string id)
		{
			_loading[view.Number] = id;
			string problem;
			try { problem = await Read(view, id); }
			catch (Exception error)
			{
				Debug.LogException(error);
				problem = "This room cannot be read";
			}
			if (this == null) return;
			_loading.Remove(view.Number);
			if (problem != null) _problems[view.Number] = (id, problem);
			Changed?.Invoke();
		}

		async Task<string> Read(RoomView view, string id)
		{
			var (project, problem) = await _client.Project(id, false);
			switch (problem)
			{
				case VRoomProblem.None: break;
				case VRoomProblem.NotFound: return "VRoom has no project with this id";
				case VRoomProblem.Private: return "This project is private: share it by link in VRoom";
				case VRoomProblem.Offline: return "VRoom does not answer. Check the internet and try again.";
				default: return "This room cannot be read";
			}
			if (VRoomGeometry.Outline(project).Count < 3) return "There is no room in this project yet";
			if (!VRoomGeometry.Entrance(project, out _, out _)) return "The room needs a door in an outside wall";
			var rect = HotelPlan.RoomRect(view.Number);
			var placed = VRoomGeometry.FaceStreet(project, Vector2.zero);
			var size = VRoomGeometry.Bounds(placed);
			if (size.width > rect.width + Spare || size.height > rect.height + Spare) return "This design is bigger than the room";
			placed = placed.Placed(0f, -size.center.x, -rect.height / 2f - size.yMin);

			// The hotel is open from above: the walls of a design end where the walls between the rooms do.
			foreach (var wall in placed.Walls)
			{
				wall.Height = Mathf.Min(wall.Height, HotelPlan.InnerWall);
				wall.Openings = wall.Openings.FindAll(opening => opening.Sill < wall.Height);
			}

			var catalog = await _client.Catalog(false);
			await FinishCatalog.Prepare(VRoomRoom.FinishesOf(placed));
			if (this == null || _game.Hotel.RoomOf(view.Number)?.Design != id) return null;
			// The rooms at the front are turned around, so the camera looks at them from the other side.
			var look = HotelPlan.IsBack(view.Number) ? 1f : -1f;
			var holder = new GameObject("Design " + view.Number);
			holder.transform.SetParent(view.Furnished.transform, false);
			var room = VRoomRoom.Build(placed, catalog, holder.transform, new Vector2(0.47f, 0.88f) * look, (piece, model) => Vector3.one * 0.6f);
			_shown[view.Number] = (id, holder);
			await room.Furnish(_client.Model, catalog, Application.isMobilePlatform);
			return null;
		}
	}
}
