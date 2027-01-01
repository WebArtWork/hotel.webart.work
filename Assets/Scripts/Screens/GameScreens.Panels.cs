using System;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.SimUi;
using ITKamianets.Engine.UI;
using ITKamianets.Engine.Update;
using UnityEngine;
using UnityEngine.UI;

namespace WebArtWork.Hotel
{
	/// <summary>What the bar at the bottom opens.</summary>
	public enum Section { None, Team, Crm, Interior, Settings }

	public sealed partial class GameScreens
	{
		const string HotelTab = "hotel", PlansTab = "plans", UsesTab = "uses", RoomsTab = "vroom", StylesTab = "styles", PlaceTab = "place", EquipmentTab = "equipment", FindTab = "find", PeopleTab = "people", WeekTab = "week";

		public Section Section { get; private set; }
		public bool SettingsOpen => Section == Section.Settings;

		string _team = FindTab, _crm = HotelTab, _interior = RoomsTab;
		bool _sureToStartAgain;
		Button _update;

		public void OpenSection(Section section)
		{
			Section = section;
			_sureToStartAgain = false;
			WorkOpen = false;
			_summary = null;
			App = null;
			Rebuild();
		}

		public void OpenSettings(bool open) => OpenSection(open ? Section.Settings : Section.None);

		/// <summary>The app whose colours and program a panel of the bar has.</summary>
		string PanelApp =>
			Section == Section.Team ? _team == WeekTab ? Apps.Team : Apps.Jobs :
			Section == Section.Interior && _interior == RoomsTab ? Apps.Designs : Apps.Overview;

		/// <summary>A button on a page leads to another page: on the tablet to its app, in a panel to its tab.</summary>
		void Go(string app)
		{
			if (App != null || Section == Section.None) OpenApp(app);
			else if (app == Apps.Jobs) Show(Section.Team, ref _team, FindTab);
			else if (app == Apps.Designs) Show(Section.Interior, ref _interior, RoomsTab);
			else if (app == Apps.Plans) Show(Section.Crm, ref _crm, PlansTab);
			else OpenApp(app);
		}

		void Show(Section section, ref string tab, string value)
		{
			tab = value;
			OpenSection(section);
		}

		void Panel()
		{
			_live = null;
			if (Section == Section.Settings)
			{
				Settings();
				return;
			}
			var section = Section;
			var tabs = section == Section.Team ? new[] { (FindTab, SoftwareLibrary.Hiring.Name), (PeopleTab, "Our team"), (WeekTab, "Week") }
				: section == Section.Crm ? new[] { (HotelTab, "Hotel"), (PlansTab, SoftwareLibrary.Hotel.Name), (UsesTab, "In your hotel") }
				: new[] { (RoomsTab, SoftwareLibrary.Interiors.Name), (StylesTab, "Interior"), (PlaceTab, "Place"), (EquipmentTab, "Equipment") };
			var open = section == Section.Team ? _team : section == Section.Crm ? _crm : _interior;
			var key = section + "." + open;
			if (_pageOf != key) _page = 0;
			_pageOf = key;
			_kit.Crm(true, () =>
			{
				_panel = _kit.Card("Panel", _safe, 0, 0, Wide, High + 82f, UiKit.Colours.Cream);
				_panel.anchorMin = _panel.anchorMax = _panel.pivot = Vector2.one;
				_panel.anchoredPosition = new Vector2(-24f, -144f);
				_panel.localScale = Vector3.one * 0.8f;
				var width = (Wide - 100f - 12f * tabs.Length) / tabs.Length;
				for (var i = 0; i < tabs.Length; i++)
				{
					var (id, name) = tabs[i];
					_kit.Button(_panel, name, 12 + i * (width + 12f), 12, width, 60, id == open ? UiKit.Look.Primary : UiKit.Look.Quiet, () =>
					{
						if (section == Section.Team) _team = id;
						else if (section == Section.Crm) _crm = id;
						else _interior = id;
						Rebuild();
					}, 27).name = "Part " + id;
				}
				_kit.Button(_panel, "X", Wide - 76f, 12, 64, 60, UiKit.Look.Quiet, () => OpenSection(Section.None), 28).name = "Close";
				var page = _kit.Card("Page", _panel, 0, 82, Wide, High, CrmLook.Back, 0.1f);
				switch (open)
				{
					case FindTab: Jobs(page); break;
					case PeopleTab: Staff(page); break;
					case WeekTab:
						Head(page, "Week", Say.It("People: {0}", Hotel.State.Team.Count));
						Week(page);
						break;
					case HotelTab: YourHotel(page); break;
					case PlansTab: Plans(page); break;
					case UsesTab: Uses(page); break;
					case RoomsTab: RoomDesign(page); break;
					case StylesTab: Styles(page); break;
					case PlaceTab: Places(page); break;
					default: Equipment(page); break;
				}
			});
		}

		// ---- The hotel: open or closed ----

		/// <summary>Opening and closing is done in Hotel Upwork. Once at the beginning and after a move: the hotel goes on by itself.</summary>
		Button Doors(Transform parent, float x, float y, float width, float height)
		{
			var open = Hotel.State.Open;
			var button = _kit.Button(parent, "", x, y, width, height, UiKit.Look.Primary, () => Game.Do(h => h.SetOpen(!h.State.Open)), 24);
			UiKit.SetState(button, true, open ? UiKit.Look.Quiet : UiKit.Look.Accent, open ? "Close the hotel" : "Open the hotel");
			button.name = "Doors";
			return button;
		}

		void YourHotel(RectTransform page)
		{
			var h = Hotel;
			Head(page, "Your hotel", h.DateNow);
			var (come, taken, income) = (CrmLook.Stat(_kit, page, "Arrivals today", Pad, 122, 374, 104), CrmLook.Stat(_kit, page, "Rooms taken", Pad + 385, 122, 374, 104), CrmLook.Stat(_kit, page, "Income today", Pad + 770, 122, 374, 104));
			var card = _kit.Card("Doors", page, Pad, 244, 1144, 150, Color.white);
			_kit.Text(card, h.State.Open ? "The hotel is open. It goes on by itself, also while the simulator is closed." : "The hotel is closed: time stands still and nobody books.", 24, 20, 760, 110, 25, UiKit.Colours.Ink);
			Doors(card, 826, 40, 294, 70);
			var now = _kit.Card("Attention", page, Pad, 412, 1144, 406, Color.white);
			_kit.Text(now, "Needs attention", 24, 12, 700, 40, 27, UiKit.Colours.Ink, TextAnchor.MiddleLeft, true);
			var y = 62f;
			foreach (var (text, bad) in Attention())
			{
				if (y > 350f) break;
				CrmLook.Pill(_kit, now, "!", 24, y + 8, 34, 30, bad);
				_kit.Raw(now, text, 74, y, 1040, 48, 23, UiKit.Colours.Ink);
				y += 54f;
			}
			if (y < 63f) _kit.Text(now, "Everything goes by itself.", 24, 72, 700, 36, 24, UiKit.Colours.Muted);
			_live = () =>
			{
				var arrivals = 0;
				foreach (var booking in h.State.Bookings)
					if (booking.From == h.Day && (booking.Stage == Stage.Booked || booking.Stage == Stage.Waiting)) arrivals++;
				UiBuilder.SetText(come, arrivals.ToString());
				UiBuilder.SetText(taken, h.Occupied + " / " + h.State.Rooms.Count);
				UiBuilder.SetText(income, UiKit.Money(h.State.Today.Income));
			};
			_live();
		}

		/// <summary>Why the program matters to everybody here.</summary>
		void Uses(RectTransform page)
		{
			Head(page, "In your hotel", Say.It("{0} runs the hotel, {1} finds the people, {2} draws the rooms.", SoftwareLibrary.Hotel.Name, SoftwareLibrary.Hiring.Name, SoftwareLibrary.Interiors.Name));
			var rows = new[]
			{
				("Receptionist", "Who comes today and which room is theirs."),
				("Housekeeper", "Which room is next, without asking."),
				("Cook", "How many breakfasts to make for tomorrow."),
				("Booking manager", "Every request in one calendar, and the prices."),
				("Maintenance worker", "What broke and in which room."),
				("Guide", "When guests are free for a walk."),
				("Accountant", "Payments, costs and taxes of every day."),
				("Marketing specialist", "Reviews and what brings guests."),
				("Owner", "Everything above, on one tablet."),
			};
			var card = _kit.Card("Uses", page, Pad, 122, 1144, 696, Color.white);
			for (var i = 0; i < rows.Length; i++)
			{
				var y = 14 + i * 74;
				if (i % 2 == 0) _kit.Stripe(card, 14, y, 1116, 70);
				_kit.Text(card, rows[i].Item1, 30, y, 330, 70, 27, UiKit.Colours.Ink, TextAnchor.MiddleLeft, true, false);
				_kit.Text(card, rows[i].Item2, 380, y, 736, 70, 25, UiKit.Colours.Ink, TextAnchor.MiddleLeft);
			}
		}

		// ---- Interior, place and equipment ----

		static Color[] Swatches(string style) => style == StyleIds.Classic ? new[] { CrmTheme.Hex(0x4E6B57), CrmTheme.Hex(0xB98A5C), CrmTheme.Hex(0xE9E2D6) } : HotelBuilding.Swatches(style);

		/// <summary>A card with a name, a line about it, a line with numbers and a button on the right.</summary>
		RectTransform Offer(RectTransform page, float y, float height, string name, string about, string numbers, string label, string action, string problem, bool ready, Action press, float left = 24f)
		{
			var card = _kit.Card("Offer", page, Pad, y, 1144, height, Color.white);
			_kit.Text(card, name, left, 8, 780 - left, 42, 28, UiKit.Colours.Ink, TextAnchor.MiddleLeft, true, false);
			_kit.Text(card, about, left, 50, 780 - left, height - 92, 21, UiKit.Colours.Ink, TextAnchor.UpperLeft);
			_kit.Raw(card, numbers, left, height - 40, 780 - left, 32, 20, UiKit.Colours.Brand, TextAnchor.MiddleLeft, true, false);
			var button = _kit.Button(card, "", 826, height / 2f - 34, 294, 68, UiKit.Look.Primary, press, 23);
			UiKit.SetState(button, ready, ready ? UiKit.Look.Primary : UiKit.Look.Quiet, problem ?? label);
			button.name = action;
			return card;
		}

		void Styles(RectTransform page)
		{
			var h = Hotel;
			Head(page, "Interior", Say.It("How all the rooms look. A nicer look brings more guests."));
			var y = 122f;
			foreach (var style in Hotel.Styles)
			{
				var id = style.Id;
				var why = h.WhyNotStyle(style);
				var numbers = style.Appeal > 1 ? Say.It("{0}% more requests", Math.Round((style.Appeal - 1) * 100)) : Say.It("A good start");
				var label = h.Owns(style) ? Say.It("Use") : Say.It("Order for {0}", UiKit.Money(style.Price));
				var card = Offer(page, y, 214, style.Name, style.Look, numbers, label, "Style " + id, why, why == null, () => Game.Do(hotel => hotel.UseStyle(id)), 160f);
				var colours = Swatches(id);
				for (var i = 0; i < colours.Length; i++) _kit.Card("Colour", card, 24, 24 + i * 58, 110, 50, colours[i], 0.45f);
				y += 232f;
			}
		}

		void Places(RectTransform page)
		{
			var h = Hotel;
			Head(page, "Place", Say.It("Where the hotel stands decides who comes, and what they pay."));
			var y = 122f;
			foreach (var place in Hotel.Places)
			{
				var id = place.Id;
				var why = h.WhyNotMove(place);
				var numbers = Say.It("Rent {0} a day, requests {1}%, price {2}%", UiKit.Money(place.Rent), Math.Round(place.Demand * 100), Math.Round(place.Wallet * 100));
				Offer(page, y, 184, place.Name, place.About, numbers, Say.It("Move for {0}", UiKit.Money(Hotel.MovePrice)), "Move " + id, why, why == null, () => Game.Do(hotel => hotel.Move(id)));
				y += 202f;
			}
			_kit.Text(page, "A move ends all bookings. Close the hotel first and open it at the new address.", Pad + 6, 740, 1100, 60, 22, UiKit.Colours.Muted);
		}

		void Equipment(RectTransform page)
		{
			var h = Hotel;
			Head(page, "Equipment", Say.It("Bought once, for the whole building."));
			var y = 122f;
			foreach (var device in Hotel.Devices)
			{
				var id = device.Id;
				var why = h.WhyNotBuy(device);
				Offer(page, y, 130, device.Name, device.About, UiKit.Money(device.Price), Say.It("Buy"), "Buy " + id, why, why == null, () => Game.Do(hotel => hotel.Buy(id)));
				y += 140f;
			}
		}

		// ---- Settings ----

		void Settings()
		{
			var quit = !Application.isMobilePlatform;
			_panel = _kit.Card("Panel", _safe, 0, 0, 640, quit ? 810 : 736, UiKit.Colours.Cream);
			_panel.anchorMin = _panel.anchorMax = _panel.pivot = Vector2.one;
			_panel.anchoredPosition = new Vector2(-24f, -144f);
			_kit.Text(_panel, "Settings", 32, 14, 500, 52, 38, UiKit.Colours.Brand, TextAnchor.MiddleLeft, true, false);
			_kit.Raw(_panel, GameInfo.Name + " " + GameInfo.Version, 32, 66, 500, 30, 20, UiKit.Colours.Muted);
			_kit.Button(_panel, "X", 564, 18, 52, 52, UiKit.Look.Quiet, () => OpenSettings(false), 24).name = "Close";
			_kit.Button(_panel, "English", 32, 108, 282, 62, Say.Language == Language.English ? UiKit.Look.Primary : UiKit.Look.Quiet, () => Game.ChooseLanguage(Language.English)).name = "English";
			_kit.Button(_panel, "Українська", 326, 108, 282, 62, Say.Language == Language.Ukrainian ? UiKit.Look.Primary : UiKit.Look.Quiet, () => Game.ChooseLanguage(Language.Ukrainian)).name = "Ukrainian";
			var y = 180f;
			Button Add(string text, string name, UiKit.Look look, Action press)
			{
				var button = _kit.Button(_panel, text, 32, y, 576, 62, look, press);
				button.name = name;
				y += 72f;
				return button;
			}
			Add(Game.Sounds.Muted ? "Sound: off" : "Sound: on", "Sound", UiKit.Look.Quiet, () =>
			{
				Game.Sounds.Mute(!Game.Sounds.Muted);
				Rebuild();
			});
			var cuts = Hotel.State.PowerCuts;
			Add(cuts ? "Power cuts: on" : "Power cuts: off", "Power cuts", UiKit.Look.Quiet, () => Game.Do(h => { h.SetPowerCuts(!cuts); return null; }));
			Add("Website", "Website", UiKit.Look.Quiet, () => Application.OpenURL(GameInfo.Website));
			_update = Add("Check for updates", "Update", UiKit.Look.Quiet, () =>
			{
				if (Game.Updater.Available)
				{
					Game.Save();
					Game.Updater.Install();
				}
				else Game.Updater.Check();
			});
			Add(_sureToStartAgain ? "Yes, delete my hotel and start over" : "Start over", "Again", _sureToStartAgain ? UiKit.Look.Danger : UiKit.Look.Quiet, () =>
			{
				if (_sureToStartAgain)
				{
					Game.StartAgain();
					OpenSettings(false);
					return;
				}
				_sureToStartAgain = true;
				Rebuild();
			});
			if (quit) Add("Save and quit", "Quit", UiKit.Look.Primary, () =>
			{
				Game.Save();
				UiShapes.Quit();
			});
			_kit.Text(_panel, "Move: W A S D, or drag. Zoom: mouse wheel, or pinch.\nThe business keeps running while the simulator is closed.\nRoles come from EduDB: edudb.webart.work", 32, y + 6, 576, 110, 21, UiKit.Colours.Muted, TextAnchor.UpperLeft);
			ShowUpdate();
		}

		void ShowUpdate()
		{
			if (_update == null || !SettingsOpen) return;
			var updater = Game.Updater;
			var text = updater.State == UpdateState.Checking ? "Looking for updates"
				: updater.State == UpdateState.Available ? Say.It("Update to {0}", updater.Latest.tag_name)
				: updater.State == UpdateState.Downloading ? Say.It("Downloading {0}%", Mathf.RoundToInt(updater.Progress * 100f))
				: updater.State == UpdateState.Installing ? "Installing"
				: updater.State == UpdateState.UpToDate ? "You have the newest version"
				: updater.State == UpdateState.Failed ? "Could not check for updates: try again" : "Check for updates";
			UiKit.SetState(_update, updater.State != UpdateState.Checking && updater.State != UpdateState.Downloading, updater.Available ? UiKit.Look.Accent : UiKit.Look.Quiet, text);
		}
	}
}
