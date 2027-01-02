using System;
using System.Collections.Generic;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.SimUi;
using ITKamianets.Engine.UI;
using UnityEngine;
using ITKamianets.Engine.Software;
using ITKamianets.Engine.Team;

namespace WebArtWork.Hotel
{
	/// <summary>Who has what in the pocket.</summary>
	public static class RoleDevices
	{
		public static bool HasTablet(string roleId) => roleId == RoleIds.Owner || roleId == RoleIds.Manager;

		public static string[] AppsOf(string roleId)
		{
			switch (roleId)
			{
				case RoleIds.Receptionist: return new[] { GameScreens.Arrivals, Apps.Housekeeping, Apps.Reviews };
				case RoleIds.Housekeeper: return new[] { Apps.Housekeeping, GameScreens.Arrivals, Apps.Reviews };
				case RoleIds.Cook: return new[] { GameScreens.Morning, Apps.Reviews };
				case RoleIds.Maintenance: return new[] { GameScreens.Broken, Apps.Housekeeping, Apps.Reviews };
				case RoleIds.Manager: return GameScreens.ManagerApps;
				case RoleIds.Guide:
				case RoleIds.Accountant:
				case RoleIds.Marketing: return new[] { GameScreens.Arrivals, Apps.Reviews };
				default: return Apps.Of(SoftwareLibrary.Hotel);
			}
		}
	}

	/// <summary>The list of work, the end of a shift, and the phones of the team.</summary>
	public sealed partial class GameScreens
	{
		/// <summary>Pages that only a phone has.</summary>
		public const string Arrivals = "Arrivals", Morning = "Breakfast", Broken = "Repairs";
		public static readonly string[] ManagerApps = { Apps.Overview, Apps.Calendar, Apps.Guests, Apps.Housekeeping, Apps.Reviews, Apps.Analytics };

		PlayScreen _play;
		CameraPad _pad;
		Phone _phone;
		ShiftSummary _summary;

		public bool WorkOpen { get; private set; }
		bool HasEverything => !Game.Play.Playing || Game.Play.IsOwner;

		public void OpenWork(bool open)
		{
			WorkOpen = open;
			Section = Section.None;
			App = null;
			_summary = null;
			Rebuild();
		}

		/// <summary>The player takes out what their role has in the pocket.</summary>
		public void TakeDevice()
		{
			if (Game.Play.CanTakeDevice) OpenApp(RoleDevices.AppsOf(Game.Play.RoleId)[0]);
		}

		void BeginPlay(Transform canvas)
		{
			_play = new PlayScreen(_kit, Game, canvas, _safe);
			_play.DeviceAsked += TakeDevice;
			Game.Play.Started += () =>
			{
				(App, Section, WorkOpen, _summary) = (null, Section.None, false, null);
				Rebuild();
			};
			Game.Play.Ended += summary =>
			{
				App = null;
				_summary = summary;
				Rebuild();
			};
		}

		// ---- The list of work ----

		void WorkList()
		{
			const float row = 84f;
			var roles = new List<(string Id, string Name, string Duties)> { (RoleIds.Owner, "Owner", "Does everything that waits: desk, rooms, repairs, breakfast, requests") };
			foreach (var role in Catalog.Roles) roles.Add((role.Id, role.Name, role.Duties));
			_panel = Anchor(_kit.Card("Panel", _safe, 0, 0, 1120, 176 + roles.Count * row, UiKit.Colours.Cream), new Vector2(0.5f, 0.5f), new Vector2(0f, 44f));
			_kit.Text(_panel, "Work in the hotel", 32, 14, 760, 50, 38, UiKit.Colours.Brand, TextAnchor.MiddleLeft, true, false);
			_kit.Text(_panel, "Choose a role and do its work yourself. The team goes on with the rest.", 32, 62, 1000, 36, 23, UiKit.Colours.Muted, TextAnchor.MiddleLeft, false, false);
			var y = 108f;
			foreach (var (id, name, duties) in roles)
			{
				var card = _kit.Card("Work", _panel, 24, y, 1072, row - 8f, Color.white);
				HandDevice.Dot("Mark", card, 18, 8, 60, id == RoleIds.Owner ? UiKit.Colours.Brand : id == RoleIds.Cook ? CrmTheme.Hex(0xB98343) : PeopleView.Uniforms[id]);
				_kit.Raw(card, Say.It(name).Substring(0, 1), 18, 8, 60, 60, 30, Color.white, TextAnchor.MiddleCenter, true, false);
				_kit.Text(card, name, 98, 3, 420, 38, 27, UiKit.Colours.Ink, TextAnchor.MiddleLeft, true, false);
				_kit.Text(card, duties, 98, 40, 720, 32, 21, UiKit.Colours.Muted, TextAnchor.MiddleLeft, false, false);
				_kit.Raw(card, Say.It(RoleDevices.HasTablet(id) ? "Tablet" : "Phone"), 640, 3, 180, 38, 20, UiKit.Colours.Muted, TextAnchor.MiddleRight, false, false);
				_kit.Button(card, "Begin", 850, 7, 204, 62, id == RoleIds.Owner ? UiKit.Look.Primary : UiKit.Look.Quiet, () => Game.Work(id), 26).name = "Begin " + id;
				y += row;
			}
			_kit.Button(_panel, "Close", 420, y + 2, 280, 52, UiKit.Look.Accent, () => OpenWork(false), 24).name = "Close";
		}

		void Summary()
		{
			var skills = "";
			foreach (var skill in _summary.Mastered) skills += (skills == "" ? "" : ", ") + Say.It(skill.Name);
			_panel = Anchor(_kit.Card("Panel", _safe, 0, 0, 720, 400, UiKit.Colours.Cream), new Vector2(0.5f, 0.5f), Vector2.zero);
			_kit.Text(_panel, "The work is done", 36, 20, 648, 50, 36, UiKit.Colours.Brand, TextAnchor.MiddleLeft, true, false);
			_kit.Text(_panel, _summary.RoleId == RoleIds.Owner ? "Owner" : Catalog.Role(_summary.RoleId).Name, 36, 70, 648, 36, 23, UiKit.Colours.Muted, TextAnchor.MiddleLeft, false, false);
			_kit.Raw(_panel, Say.It("Tasks done: {0}", _summary.Tasks), 36, 124, 648, 40, 27, UiKit.Colours.Ink, TextAnchor.MiddleLeft, true, false);
			if (_summary.Tasks > 0) _kit.Raw(_panel, Say.It("Quality: {0}%", Math.Round(_summary.Quality * 100)), 36, 164, 648, 40, 27, UiKit.Colours.Ink, TextAnchor.MiddleLeft, true, false);
			if (skills != "") _kit.Raw(_panel, Say.It("You know it now: {0}", skills), 36, 210, 648, 66, 22, UiKit.Colours.Good);
			var role = _summary.RoleId;
			_kit.Button(_panel, "Work again", 36, 304, 316, 68, UiKit.Look.Quiet, () => Game.Work(role), 25).name = "WorkAgain";
			_kit.Button(_panel, "Back to the hotel", 368, 304, 316, 68, UiKit.Look.Accent, () => OpenWork(false), 25).name = "Close";
		}

		// ---- The phone ----

		void ShowPhone()
		{
			_live = null;
			_kit.Crm(true, () =>
			{
				var apps = RoleDevices.AppsOf(Game.Play.RoleId);
				_phone = new Phone(_kit, _safe, apps.Length);
				Anchor(_phone.Body, new Vector2(0.5f, 0.5f), Vector2.zero);
				foreach (var app in apps) _phone.AddApp(app, app == App, "", () => OpenApp(app));
				var size = _phone.PageSize;
				var page = _kit.Card("Page", _phone.Body, _phone.Page.x, _phone.Page.y, size.x, size.y, CrmLook.Back, 0.1f);
				page.localScale = Vector3.one * _phone.PageScale;
				RectTransform head = null;
				var date = "";
				var seen = "";
				RectTransform list = null;
				_live = () =>
				{
					if (head == null || date != Hotel.DateNow)
					{
						date = Hotel.DateNow;
						if (head != null) Destroy(head.gameObject);
						head = _kit.Card("Head", page, 0, 0, size.x, 98, Color.clear);
						CrmLook.Header(_kit, head, size.x, 24, App, SoftwareLibrary.Hotel.Name + ", " + date, null, 24);
					}
					// The list is drawn again only when something in it is new.
					var rows = PhoneRows();
					var now = "";
					foreach (var (mark, text, right, _) in rows) now += mark + text + right + "\n";
					if (list != null && now == seen) return;
					seen = now;
					if (list != null) Destroy(list.gameObject);
					list = _kit.Card("List", page, 0, 98, size.x, size.y - 98, Color.clear);
					var y = 16f;
					// All rows stay on the screen: with many of them each one is lower.
					var step = Mathf.Min(94f, Mathf.Floor((size.y - 98f - 24f) / Mathf.Max(1, rows.Count)));
					var high = step - 8f;
					foreach (var (mark, text, right, bad) in rows)
					{
						var card = _kit.Card("Row", list, 18, y, size.x - 36, high, Color.white);
						_kit.Raw(card, mark, 16, 0, 78, high, 26, UiKit.Colours.Brand, TextAnchor.MiddleLeft, true, false);
						_kit.Raw(card, text, 96, high * 0.06f, size.x - 150, high * 0.5f, 24, UiKit.Colours.Ink, TextAnchor.MiddleLeft, true, false);
						_kit.Raw(card, right, 96, high * 0.54f, size.x - 150, high * 0.4f, 20, bad ? UiKit.Colours.Danger : UiKit.Colours.Muted, TextAnchor.MiddleLeft, false, false);
						y += step;
					}
				};
				_live();
			});
			_phone.AddPutAway(() => OpenApp(null));
		}

		List<(string Mark, string Text, string Right, bool Bad)> PhoneRows()
		{
			var h = Hotel;
			var rows = new List<(string, string, string, bool)>();
			switch (App)
			{
				case Arrivals:
					foreach (var b in h.State.Bookings)
					{
						var comes = b.From == h.Day && (b.Stage == Stage.Booked || b.Stage == Stage.Waiting);
						var leaves = b.Stage == Stage.Leaving || b.Stage == Stage.Staying && b.To == h.Day;
						if (comes || leaves) rows.Add((b.Room.ToString(), Say.It(b.Name), Say.It(b.Stage == Stage.Booked ? "Comes today" : b.Stage == Stage.Staying ? "Leaves today" : GameTexts.StageOf(b.Stage)), b.Stage == Stage.Waiting));
					}
					if (rows.Count == 0) rows.Add(("", Say.It("Nobody today."), "", false));
					break;
				case Apps.Housekeeping:
					if (!h.Has(Parts.Housekeeping)) return new List<(string, string, string, bool)> { ("", Say.It(Apps.Housekeeping), Say.It("This is part of the {0} plan", PlanWith(Parts.Housekeeping)), false) };
					foreach (var wanted in new[] { Cleaning.Dirty, Cleaning.InWork, Cleaning.Ready })
						foreach (var room in h.State.Rooms)
							if (room.Cleaning == wanted)
								rows.Add((room.Number.ToString(), Say.It(wanted == Cleaning.Dirty ? "Needs cleaning" : wanted == Cleaning.InWork ? "Being cleaned" : "Ready"), Say.It(h.GuestIn(room.Number) != null ? "Guests live here" : h.HolderOf(room.Number, h.Day) != null ? "Guests come today" : "Free"), false));
					break;
				case Morning:
					rows.Add((h.PeopleInRooms.ToString(), Say.It("Guests in the hotel"), Say.It("Breakfast from 7:00 to 10:00"), false));
					rows.Add((h.State.Portions.ToString(), Say.It("Breakfasts are prepared"), Say.It("They are served in the morning"), false));
					break;
				case Broken:
					foreach (var room in h.State.Rooms)
						if (room.Broken != null) rows.Add((room.Number.ToString(), Say.It(GameTexts.Broken(room.Broken)), room.MasterAt > 0 ? Say.It("A master comes, {0}", UiKit.Money(Catalog.MasterPrice)) : Say.It("Waits for a repair"), true));
					foreach (var room in h.State.Rooms)
						if (room.Broken == null) rows.Add((room.Number.ToString(), Say.It("Everything works"), room.CheckedDay > 0 ? Say.It("Checked on {0}", h.Written(room.CheckedDay)) : Say.It("Not checked yet"), false));
					break;
				default:
					var book = h.State.Reviews.Latest;
					for (var i = book.Count - 1; i >= 0; i--)
						rows.Add((GameTexts.Stars(book[i].Stars), Say.It(book[i].Guest ?? "Guest"), Say.It(GameTexts.Review(book[i].Reason, book[i].Variant)), book[i].Bad));
					if (rows.Count == 0) rows.Add(("", Say.It("Nobody wrote yet."), "", false));
					break;
			}
			return rows;
		}
	}
}
