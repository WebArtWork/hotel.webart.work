using System;
using System.Collections.Generic;
using System.Globalization;
using ITKamianets.Engine.Business;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.SimUi;
using ITKamianets.Engine.UI;
using UnityEngine;
using UnityEngine.UI;

namespace WebArtWork.Hotel
{
	/// <summary>The apps of the three programs on the tablet. Those of Hotel Upwork have the names of its menu.</summary>
	public static class Apps
	{
		public const string Overview = "Overview", Calendar = "Calendar", Guests = "Guests", Payments = "Payments", Housekeeping = "Housekeeping", Reviews = "Reviews", Analytics = "Analytics", Team = "Team", Rooms = "Rooms", Plans = "Plans";
		public const string Jobs = "People for work", Staff = "Our people", Designs = "Room designs";
		static readonly string[] OfHotel = { Overview, Calendar, Guests, Payments, Housekeeping, Reviews, Analytics, Team, Rooms, Plans }, OfHiring = { Jobs, Staff }, OfInteriors = { Designs };
		public static readonly string[] All = { Overview, Calendar, Guests, Payments, Housekeeping, Reviews, Analytics, Team, Rooms, Plans, Jobs, Staff, Designs };

		public static string[] Of(GameSoftware software) => software == SoftwareLibrary.Hiring ? OfHiring : software == SoftwareLibrary.Interiors ? OfInteriors : OfHotel;

		/// <summary>The program an app belongs to. Without an open app it is the one that runs the hotel.</summary>
		public static GameSoftware ProgramOf(string app)
		{
			foreach (var software in SoftwareLibrary.All)
				if (Array.IndexOf(Of(software), app) >= 0) return software;
			return SoftwareLibrary.Hotel;
		}

		/// <summary>What the plan needs for an app; nothing for those that belong to the game.</summary>
		public static Parts NeedsOf(string app)
		{
			switch (app)
			{
				case Calendar: return Parts.Calendar;
				case Guests: return Parts.Messages;
				case Payments: return Parts.Payments;
				case Housekeeping: return Parts.Housekeeping;
				case Analytics: return Parts.Analytics;
				default: return Parts.None;
			}
		}
	}

	public sealed partial class GameScreens
	{
		const float Wide = 1200f, High = 846f, Pad = 28f;

		/// <summary>Numbers of the open page that change while it is open.</summary>
		Action _live;
		string _teamTab = TabPeople;
		int _page;
		string _pageOf;

		static void AddIcons()
		{
			CrmLook.AddIcon(Apps.Overview, new float[] { 4, 4, 10, 4, 10, 4, 10, 12, 10, 12, 4, 12, 4, 12, 4, 4, 14, 4, 20, 4, 20, 4, 20, 8, 20, 8, 14, 8, 14, 8, 14, 4, 14, 12, 20, 12, 20, 12, 20, 20, 20, 20, 14, 20, 14, 20, 14, 12, 4, 16, 10, 16, 10, 16, 10, 20, 10, 20, 4, 20, 4, 20, 4, 16 });
			CrmLook.AddIcon(Apps.Calendar, new float[] { 4, 6, 20, 6, 20, 6, 20, 20, 20, 20, 4, 20, 4, 20, 4, 6, 4, 11, 20, 11, 8, 3, 8, 6, 16, 3, 16, 6 });
			CrmLook.AddIcon(Apps.Guests, new float[] { 4, 20, 5, 15, 5, 15, 14, 15, 14, 15, 15, 20, 17, 14, 19, 15, 19, 15, 20, 19 }, new float[] { 9.5f, 8, 3.4f, 16.5f, 8.5f, 2.4f });
			CrmLook.AddIcon(Apps.Payments, new float[] { 3, 6, 21, 6, 21, 6, 21, 18, 21, 18, 3, 18, 3, 18, 3, 6, 3, 10, 21, 10, 6, 15, 10, 15 });
			CrmLook.AddIcon(Apps.Housekeeping, new float[] { 14, 3, 11, 12, 7, 12, 15, 12, 7, 12, 5, 20, 15, 12, 17, 20, 5, 20, 17, 20, 9, 16, 8.5f, 20, 13, 16, 13.5f, 20 });
			CrmLook.AddIcon(Apps.Reviews, new float[] { 4, 5, 20, 5, 20, 5, 20, 16, 20, 16, 11, 16, 11, 16, 7, 20, 7, 20, 7, 16, 7, 16, 4, 16, 4, 16, 4, 5, 8, 9, 16, 9, 8, 12, 13, 12 });
			CrmLook.AddIcon(Apps.Analytics, new float[] { 4, 20, 20, 20, 4, 16, 9, 11, 9, 11, 13, 14, 13, 14, 20, 6, 20, 6, 16, 6, 20, 6, 20, 10 });
			CrmLook.AddIcon(Apps.Team, new float[] { 5, 20, 6, 14, 6, 14, 18, 14, 18, 14, 19, 20, 5, 20, 19, 20 }, new float[] { 12, 7.5f, 3.6f });
			CrmLook.AddIcon(Apps.Rooms, new float[] { 3, 6, 3, 19, 3, 16, 21, 16, 21, 16, 21, 19, 21, 16, 21, 12, 21, 12, 3, 12, 11, 12, 11, 8.5f, 11, 8.5f, 19, 8.5f, 19, 8.5f, 21, 12 }, new float[] { 7, 9, 1.8f });
			CrmLook.AddIcon(Apps.Jobs, new float[] { 15, 15, 21, 21 }, new float[] { 10, 10, 6.5f });
			CrmLook.AddIcon(Apps.Staff, new float[] { 5, 20, 6, 14, 6, 14, 18, 14, 18, 14, 19, 20, 5, 20, 19, 20 }, new float[] { 12, 7.5f, 3.6f });
			CrmLook.AddIcon(Apps.Designs, new float[] { 12, 3, 20, 7.5f, 20, 7.5f, 20, 16.5f, 20, 16.5f, 12, 21, 12, 21, 4, 16.5f, 4, 16.5f, 4, 7.5f, 4, 7.5f, 12, 3, 4, 7.5f, 12, 12, 12, 12, 20, 7.5f, 12, 12, 12, 21 });
			CrmLook.AddIcon(Arrivals, new float[] { 4, 4, 13, 4, 13, 4, 13, 20, 13, 20, 4, 20, 4, 20, 4, 4, 21, 12, 9, 12, 9, 12, 12, 9, 9, 12, 12, 15 });
			CrmLook.AddIcon(Morning, new float[] { 4, 8, 16, 8, 16, 8, 16, 17, 16, 17, 13, 20, 13, 20, 7, 20, 7, 20, 4, 17, 4, 17, 4, 8, 16, 10, 20, 10, 20, 10, 20, 15, 20, 15, 16, 15, 8, 3, 8, 5, 12, 3, 12, 5 });
			CrmLook.AddIcon(Broken, new float[] { 4, 20, 13, 11, 13, 11, 12, 7, 12, 7, 16, 3, 16, 3, 16, 7, 16, 7, 20, 8, 20, 8, 17, 12, 17, 12, 13, 11 });
			CrmLook.AddIcon(Apps.Plans, new float[] { 12, 3, 20, 7, 20, 7, 12, 11, 12, 11, 4, 7, 4, 7, 12, 3, 4, 12, 12, 16, 12, 16, 20, 12, 4, 16.5f, 12, 20.5f, 12, 20.5f, 20, 16.5f });
		}

		void ShowTablet()
		{
			_live = null;
			if (_pageOf != App) _page = 0;
			_pageOf = App;
			_kit.Crm(true, () =>
			{
				var program = Apps.ProgramOf(App);
				// A manager has the program of the hotel; the owner has everything.
				var full = HasEverything;
				var apps = full ? Apps.Of(program) : ManagerApps;
				_tablet = new Tablet(_kit, _safe, full ? "Owner" : "Booking manager", Say.It("Hotel"), apps.Length > 6 ? 13 : 10, new Vector2(Wide, High));
				Anchor(_tablet.Body, new Vector2(0.5f, 0.5f), new Vector2(0f, 36f));
				var unseen = Hotel.State.Reviews.Unseen;
				foreach (var app in apps) _tablet.AddApp(app, app == App, app == Apps.Reviews && unseen > 0 && app != App ? unseen > 9 ? "9+" : unseen.ToString() : "", () => OpenApp(app));
				if (full) Programs(program);
				var page = _kit.Card("Page", _tablet.Body, _tablet.Page.x, _tablet.Page.y, Wide, High, CrmLook.Back, 0.1f);
				var needs = Apps.NeedsOf(App);
				if (needs != Parts.None && !Hotel.Has(needs)) Locked(page, needs);
				else Draw(page);
			});
			_tablet.AddPutAway(() => OpenApp(null));
		}

		/// <summary>The programs of the business, always in sight below the menu of the open one.</summary>
		void Programs(GameSoftware open)
		{
			const float wide = 96f, high = 112f;
			var left = _tablet.Page.x - 312f;
			var top = _tablet.Page.y + High - high - 12f;
			for (var i = 0; i < SoftwareLibrary.All.Count; i++)
			{
				var software = SoftwareLibrary.All[i];
				var button = _kit.Button(_tablet.Body, "", left + i * (wide + 5f), top, wide, high, UiKit.Look.Quiet, () => OpenApp(Apps.Of(software)[0]));
				button.name = "Program " + software.Id;
				button.GetComponent<Image>().color = software == open ? CrmLook.Pale : Color.white;
				_kit.Picture(button.transform, "Logo", software.Logo, (wide - 58f) / 2f, 10, 58);
				_kit.Raw(button.transform, software.Name, 3, 72, wide - 6, 34, 16, software == open ? CrmLook.Primary : UiKit.Colours.Muted, TextAnchor.MiddleCenter, software == open);
			}
		}

		void Draw(RectTransform page)
		{
			switch (App)
			{
				case Apps.Overview: Overview(page); break;
				case Apps.Calendar: Calendar(page); break;
				case Apps.Guests: Guests(page); break;
				case Apps.Payments: Payments(page); break;
				case Apps.Housekeeping: Housekeeping(page); break;
				case Apps.Reviews: Reviews(page); break;
				case Apps.Analytics: Analytics(page); break;
				case Apps.Team: Team(page); break;
				case Apps.Rooms: Rooms(page); break;
				case Apps.Jobs: Jobs(page); break;
				case Apps.Staff: Staff(page); break;
				case Apps.Designs: RoomDesign(page); break;
				default: Plans(page); break;
			}
		}

		void Head(RectTransform page, string title, string text) => CrmLook.Header(_kit, page, Wide, Pad, title, text, null, Pad);

		static string PlanWith(Parts part)
		{
			foreach (var plan in SoftwareLibrary.Hotel.Plans)
				if (plan.Has(part)) return plan.Name;
			return "";
		}

		void Locked(RectTransform page, Parts needs)
		{
			Head(page, App, Hotel.DateNow);
			var card = _kit.Card("Locked", page, 250, 250, 700, 300, Color.white);
			_kit.Text(card, Say.It("This is part of the {0} plan", PlanWith(needs)), 30, 40, 640, 50, 32, UiKit.Colours.Ink, TextAnchor.MiddleCenter, true);
			_kit.Text(card, WhatFor(needs), 50, 100, 600, 80, 23, UiKit.Colours.Muted, TextAnchor.MiddleCenter);
			_kit.Button(card, "See the plans", 200, 200, 300, 64, UiKit.Look.Primary, () => Go(Apps.Plans)).name = "SeePlans";
		}

		static string WhatFor(Parts part)
		{
			switch (part)
			{
				case Parts.Calendar: return "One calendar of all bookings: no room is sold twice.";
				case Parts.Messages: return "Everybody who comes gets a message before the arrival and after the stay.";
				case Parts.Payments: return "Every payment and every cost in one place.";
				case Parts.Housekeeping: return "The housekeeper sees which room is next and does not have to ask.";
				default: return "Prices follow the demand, and the numbers show why.";
			}
		}

		Text Stat(RectTransform page, string name, int index, float y = 122f) => CrmLook.Stat(_kit, page, name, Pad + index * 289f, y, 277f, 104f);

		// ---- Overview ----

		void Overview(RectTransform page)
		{
			var h = Hotel;
			Head(page, "Hotel overview", h.DateNow);
			Doors(page, 912, 30, 260, 60);
			var (come, leave, taken, clean) = (Stat(page, "Arrivals today", 0), Stat(page, "Departures today", 1), Stat(page, "Rooms taken", 2), Stat(page, "To clean", 3));
			var next = _kit.Card("Next", page, Pad, 244, 566, 420, Color.white);
			_kit.Text(next, "Who comes and who leaves", 20, 12, 520, 40, 25, UiKit.Colours.Ink, TextAnchor.MiddleLeft, true);
			var y = 60f;
			foreach (var booking in h.State.Bookings)
			{
				if (y > 370f || !booking.Holds || booking.From != h.Day && booking.To != h.Day) continue;
				if (booking.From == h.Day && booking.Stage == Stage.Staying) continue;
				Row(next, y, 526, booking.Room.ToString(), Say.It(booking.Name), Say.It(booking.Stage == Stage.Booked ? "Comes today" : booking.Stage == Stage.Staying ? "Leaves today" : GameTexts.StageOf(booking.Stage)), booking.Stage == Stage.Waiting);
				y += 52f;
			}
			if (y < 61f) _kit.Text(next, "Nobody today.", 20, 70, 500, 36, 22, UiKit.Colours.Muted);

			var now = _kit.Card("Attention", page, 606, 244, 566, 420, Color.white);
			_kit.Text(now, "Needs attention", 20, 12, 520, 40, 25, UiKit.Colours.Ink, TextAnchor.MiddleLeft, true);
			y = 60f;
			foreach (var (text, bad) in Attention())
			{
				if (y > 370f) break;
				CrmLook.Pill(_kit, now, "!", 20, y + 8, 34, 30, bad);
				_kit.Raw(now, text, 66, y, 480, 48, 21, UiKit.Colours.Ink);
				y += 54f;
			}
			if (y < 61f) _kit.Text(now, "Everything goes by itself.", 20, 70, 500, 36, 22, UiKit.Colours.Muted);

			// What the owner decides every day.
			var price = _kit.Card("Price", page, Pad, 682, 1144, 140, Color.white);
			_kit.Text(price, "Prices", 20, 12, 300, 40, 25, UiKit.Colours.Ink, TextAnchor.MiddleLeft, true);
			for (var i = 0; i < Catalog.PriceNames.Length; i++)
			{
				var level = i;
				_kit.Button(price, Catalog.PriceNames[i], 20 + i * 190, 62, 180, 58, h.State.PriceLevel == i ? UiKit.Look.Primary : UiKit.Look.Quiet, () => Game.Do(hotel => { hotel.SetPriceLevel(level); return null; }), 23).name = "Price" + i;
			}
			var sum = "";
			foreach (var kind in Catalog.Kinds) sum += (sum == "" ? "" : "   ") + Say.It(kind.Name) + " " + UiKit.Money(Math.Round(kind.Price * Catalog.PriceFactors[h.State.PriceLevel] / 10) * 10);
			_kit.Raw(price, sum, 596, 62, 540, 58, 20, UiKit.Colours.Muted);

			_live = () =>
			{
				int arrivals = 0, departures = 0, dirty = 0;
				foreach (var booking in h.State.Bookings)
				{
					if (booking.From == h.Day && (booking.Stage == Stage.Booked || booking.Stage == Stage.Waiting)) arrivals++;
					if (booking.To == h.Day && (booking.Stage == Stage.Staying || booking.Stage == Stage.Leaving)) departures++;
				}
				foreach (var room in h.State.Rooms)
					if (room.Cleaning != Cleaning.Ready) dirty++;
				UiBuilder.SetText(come, arrivals.ToString());
				UiBuilder.SetText(leave, departures.ToString());
				UiBuilder.SetText(taken, h.Occupied + " / " + h.State.Rooms.Count);
				UiBuilder.SetText(clean, dirty.ToString());
			};
			_live();
		}

		/// <summary>Everything that goes wrong now, in the language of the player.</summary>
		List<(string Text, bool Bad)> Attention()
		{
			var list = new List<(string, bool)>();
			var h = Hotel;
			var s = h.State;
			foreach (var booking in s.Bookings)
				if (booking.Stage == Stage.Waiting && s.Tick - booking.Since > booking.Patience / 2) list.Add((Say.It("{0} waits at the desk for a long time", Say.It(booking.Name)), true));
			foreach (var room in s.Rooms)
				if (room.Broken != null) list.Add((Say.It("Room {0}: {1}", room.Number, Say.It(GameTexts.Broken(room.Broken))) + (room.MasterAt > 0 ? ". " + Say.It("A master comes, {0}", UiKit.Money(Catalog.MasterPrice)) : ""), true));
			if (s.Open && h.PowerCutOn(h.Day) && !h.Owns(EquipmentIds.Generator)) list.Add((Say.It("Today there is no electricity: guests have no light. A generator helps."), true));
			if (h.OwnerIsTired) list.Add((Say.It("You worked {0} hours with your hands today and are tired", (int)Hotel.OwnerHours), true));
			if (s.Cash < 0) list.Add((Say.It("The account is below zero"), true));
			if (h.Program == null) list.Add((Say.It("Bookings are on paper: a room can be sold twice"), true));
			if (s.Open && s.Rooms.Count > 0 && h.Count(RoleIds.Cook) == 0 && s.Portions == 0) list.Add((Say.It("There is no breakfast: a cook makes it"), false));
			if (h.Has(Parts.Calendar) && !h.Has(Parts.Channels)) list.Add((Say.It("Booking platforms come with the Pro plan"), false));
			return list;
		}

		void Row(RectTransform card, float y, float width, string mark, string text, string right, bool bad = false)
		{
			_kit.Stripe(card, 16, y, width, 46);
			_kit.Raw(card, mark, 30, y, 70, 46, 22, UiKit.Colours.Brand, TextAnchor.MiddleLeft, true, false);
			_kit.Raw(card, text, 100, y, width * 0.5f - 60, 46, 22, UiKit.Colours.Ink, TextAnchor.MiddleLeft, false, false);
			_kit.Raw(card, right, 16 + width * 0.5f, y, width * 0.5f - 14, 46, 20, bad ? UiKit.Colours.Danger : UiKit.Colours.Muted, TextAnchor.MiddleRight, false, false);
		}

		// ---- Calendar ----

		void Calendar(RectTransform page)
		{
			var h = Hotel;
			Head(page, "Calendar", Say.It("The next {0} days", Hotel.CalendarDays));
			const float left = 178f, step = 71f, top = 170f;
			var line = Mathf.Min(62f, 640f / Catalog.Rooms.Count);
			var card = _kit.Card("Grid", page, Pad, 116, 1144, 700, Color.white);
			for (var day = 0; day < Hotel.CalendarDays; day++)
			{
				var date = h.DateOn(h.Day + day);
				var weekend = h.WeekdayOf(h.Day + day) >= 5;
				if (day == 0) _kit.Card("Today", page, Pad + left - 28 + day * step, 124, step - 4, 684, CrmLook.Pale);
				_kit.Raw(page, date.ToString("dd'/'MM", CultureInfo.InvariantCulture), Pad + left - 28 + day * step, 126, step - 4, 36, 18, weekend ? UiKit.Colours.Danger : UiKit.Colours.Muted, TextAnchor.MiddleCenter, day == 0, false);
			}
			for (var i = 0; i < Catalog.Rooms.Count; i++)
			{
				var place = Catalog.Rooms[i];
				var y = top + i * line;
				var ours = h.RoomOf(place.Number) != null;
				_kit.Raw(page, place.Number.ToString(), Pad + 16, y, 54, line - 6, 24, ours ? UiKit.Colours.Ink : UiKit.Colours.Muted, TextAnchor.MiddleLeft, true, false);
				_kit.Text(page, ours ? Catalog.Kind(place.Kind).Name : "Empty", Pad + 66, y, 86, line - 6, 17, UiKit.Colours.Muted, TextAnchor.MiddleLeft, false, false);
				_kit.Card("Line", page, Pad + 12, y + line - 4, 1120, 2, CrmLook.Border, 0.05f);
			}
			foreach (var booking in h.State.Bookings)
			{
				if (!booking.Holds || booking.To <= h.Day || booking.From >= h.Day + Hotel.CalendarDays) continue;
				var row = 0;
				while (Catalog.Rooms[row].Number != booking.Room) row++;
				var from = Math.Max(0, booking.From - h.Day);
				var to = Math.Min(Hotel.CalendarDays, booking.To - h.Day);
				var here = booking.Stage != Stage.Booked;
				var bar = _kit.Card("Booking", page, Pad + left - 28 + from * step + 2, top + row * line + 3, (to - from) * step - 8, line - 14, here ? CrmLook.Primary : CrmTheme.Hex(0xE6D6AC));
				_kit.Text(bar, booking.Name, 6, 0, (to - from) * step - 20, line - 14, 19, here ? Color.white : UiKit.Colours.Ink, TextAnchor.MiddleLeft, true, false);
			}
			card.name = "Grid";
		}

		// ---- Guests and payments ----

		void Guests(RectTransform page)
		{
			var h = Hotel;
			Head(page, "Guests", h.DateNow);
			var list = new List<Booking>();
			foreach (var booking in h.State.Bookings)
				if (booking.Stage != Stage.Cancelled) list.Add(booking);
			// Who is here first, then who comes, then who left.
			int Rank(Booking b) => b.Stage == Stage.Waiting ? 0 : b.Stage == Stage.Leaving ? 1 : b.Stage == Stage.Staying ? 2 : b.Stage == Stage.Booked ? 3 : 4;
			list.Sort((a, b) => Rank(a) != Rank(b) ? Rank(a).CompareTo(Rank(b)) : a.From != b.From ? a.From.CompareTo(b.From) : a.Id.CompareTo(b.Id));
			var card = _kit.Card("List", page, Pad, 116, 1144, 640, Color.white);
			var y = 14f;
			foreach (var booking in Shown(list, 11))
			{
				_kit.Stripe(card, 14, y, 1116, 50);
				_kit.Raw(card, booking.Room.ToString(), 30, y, 70, 50, 23, UiKit.Colours.Brand, TextAnchor.MiddleLeft, true, false);
				_kit.Text(card, booking.Name, 105, y, 170, 50, 23, UiKit.Colours.Ink, TextAnchor.MiddleLeft, true, false);
				_kit.Raw(card, Say.It("People: {0}", booking.People), 280, y, 130, 50, 20, UiKit.Colours.Muted, TextAnchor.MiddleLeft, false, false);
				_kit.Raw(card, h.Written(booking.From) + ", " + Say.It("nights: {0}", booking.Nights), 415, y, 270, 50, 20, UiKit.Colours.Muted, TextAnchor.MiddleLeft, false, false);
				_kit.Text(card, GameTexts.Channel(booking.Channel), 690, y, 210, 50, 20, UiKit.Colours.Muted, TextAnchor.MiddleLeft, false, false);
				_kit.Text(card, GameTexts.StageOf(booking.Stage), 900, y, 215, 50, 20, booking.Stage == Stage.TurnedAway || booking.Stage == Stage.Waiting ? UiKit.Colours.Danger : UiKit.Colours.Ink, TextAnchor.MiddleRight, true, false);
				y += 56f;
			}
			if (list.Count == 0) _kit.Text(card, "Nobody booked yet.", 30, 20, 700, 40, 23, UiKit.Colours.Muted);
			Pages(page, list.Count, 11);
		}

		List<T> Shown<T>(List<T> all, int each)
		{
			_page = Mathf.Clamp(_page, 0, Mathf.Max(0, (all.Count - 1) / each));
			return all.GetRange(_page * each, Mathf.Min(each, all.Count - _page * each));
		}

		void Pages(RectTransform page, int count, int each)
		{
			if (count <= each) return;
			var last = (count - 1) / each;
			UiKit.SetState(_kit.Button(page, "<", 470, 770, 70, 54, UiKit.Look.Quiet, () => Turn(-1)), _page > 0, UiKit.Look.Quiet, "<");
			_kit.Raw(page, _page + 1 + " / " + (last + 1), 540, 770, 120, 54, 22, UiKit.Colours.Muted, TextAnchor.MiddleCenter, false, false);
			UiKit.SetState(_kit.Button(page, ">", 660, 770, 70, 54, UiKit.Look.Quiet, () => Turn(1)), _page < last, UiKit.Look.Quiet, ">");
		}

		void Turn(int by)
		{
			_page += by;
			Rebuild();
		}

		void Payments(RectTransform page)
		{
			var h = Hotel;
			Head(page, "Payments", Say.It("Taxes: group {0} of a sole trader", h.TaxGroup));
			var days = h.State.Days;
			var last = new Ledger();
			var from = Math.Max(0, days.Count - 30);
			for (var i = from; i < days.Count; i++) last.Add(days[i]);
			var many = Math.Max(1, days.Count - from);
			UiBuilder.SetText(Stat(page, "Income a day", 0), UiKit.Money(last.Income / many));
			UiBuilder.SetText(Stat(page, "Costs a day", 1), UiKit.Money(last.Costs / many));
			UiBuilder.SetText(Stat(page, "Profit a day", 2), UiKit.Signed(last.Profit / many));
			UiBuilder.SetText(Stat(page, "On the account", 3), UiKit.Money(h.State.Cash));

			var parts = _kit.Card("Costs", page, Pad, 244, 566, 580, Color.white);
			_kit.Raw(parts, Say.It("Average of the last {0} days", days.Count - from), 20, 12, 520, 40, 24, UiKit.Colours.Ink, TextAnchor.MiddleLeft, true);
			var y = 60f;
			foreach (var (name, sum) in new[]
			{
				("Rooms", last.Sales), ("Breakfast", last.Breakfast), ("Walks", last.Walks), ("Wages with taxes", -last.Wages), ("Rent", -last.Rent), ("Light, water and heating", -last.Utilities), ("Linen", -last.Laundry), ("Food", -last.Food),
				("Commission of platforms", -last.Commission), ("Taxes", -last.Taxes), ("Hotel Upwork", -last.Software), ("Repairs", -last.Repairs),
			})
			{
				_kit.Text(parts, name, 24, y, 340, 44, 21, UiKit.Colours.Muted, TextAnchor.MiddleLeft, false, false);
				_kit.Raw(parts, UiKit.Signed(sum / many), 340, y, 200, 44, 22, sum < 0 ? UiKit.Colours.Ink : UiKit.Colours.Good, TextAnchor.MiddleRight, true, false);
				y += 42f;
			}

			var list = _kit.Card("Days", page, 606, 244, 566, 580, Color.white);
			_kit.Text(list, "Profit by days", 20, 12, 520, 40, 24, UiKit.Colours.Ink, TextAnchor.MiddleLeft, true);
			y = 60f;
			for (var i = days.Count - 1; i >= 0 && y < 540f; i--)
			{
				Row(list, y, 526, "", h.Written(days[i].Day), UiKit.Signed(days[i].Profit), days[i].Profit < 0);
				y += 51f;
			}
			if (days.Count == 0) _kit.Text(list, "The first day is not over yet.", 20, 70, 500, 36, 22, UiKit.Colours.Muted);
		}

		// ---- Housekeeping ----

		void Housekeeping(RectTransform page)
		{
			var h = Hotel;
			Head(page, "Housekeeping", h.DateNow);
			var titles = new[] { ("Needs cleaning", Cleaning.Dirty), ("Being cleaned", Cleaning.InWork), ("Ready", Cleaning.Ready) };
			var columns = new RectTransform[3];
			for (var i = 0; i < 3; i++)
			{
				columns[i] = _kit.Card("Column", page, Pad + i * 386, 116, 372, 710, Color.white);
				_kit.Text(columns[i], titles[i].Item1, 20, 12, 330, 40, 25, UiKit.Colours.Ink, TextAnchor.MiddleLeft, true);
			}
			var seen = "";
			_live = () =>
			{
				var now = "";
				foreach (var room in h.State.Rooms) now += room.Number + ":" + room.Cleaning + (h.GuestIn(room.Number) != null) + (room.Broken != null) + " ";
				if (now == seen) return;
				seen = now;
				for (var i = 0; i < 3; i++)
				{
					foreach (Transform old in columns[i])
						if (old.name == "Room") Destroy(old.gameObject);
					var y = 62f;
					foreach (var room in h.State.Rooms)
					{
						if (room.Cleaning != titles[i].Item2) continue;
						var card = _kit.Card("Room", columns[i], 14, y, 344, 56, CrmLook.Soft);
						_kit.Raw(card, room.Number.ToString(), 14, 0, 70, 56, 25, UiKit.Colours.Brand, TextAnchor.MiddleLeft, true, false);
						_kit.Text(card, room.Broken != null ? "Broken" : h.GuestIn(room.Number) != null ? "Guests live here" : h.HolderOf(room.Number, h.Day) != null ? "Guests come today" : "Free", 90, 0, 240, 56, 20, room.Broken != null ? UiKit.Colours.Danger : UiKit.Colours.Muted, TextAnchor.MiddleRight, false, false);
						y += 63f;
					}
				}
			};
			_live();
		}

		// ---- Reviews and analytics ----

		void Reviews(RectTransform page)
		{
			var book = Hotel.State.Reviews;
			Head(page, "Reviews", Say.It("Good: {0}, bad: {1}", book.Good, book.Bad));
			var list = new List<ITKamianets.Engine.Service.Review>(book.Latest);
			list.Reverse();
			var y = 116f;
			foreach (var review in Shown(list, 6))
			{
				var card = _kit.Card("Review", page, Pad, y, 1144, 98, Color.white);
				for (var i = 0; i < 5; i++) UiKit.Star(card, 20 + i * 32, 14, 28, i < review.Stars ? CrmTheme.Hex(0xD3AC68) : CrmLook.Border);
				_kit.Text(card, review.Guest ?? "", 200, 8, 300, 40, 23, UiKit.Colours.Ink, TextAnchor.MiddleLeft, true, false);
				_kit.Raw(card, Hotel.Written(Hotel.Clock.DayAt(review.Tick)), 900, 8, 224, 40, 20, UiKit.Colours.Muted, TextAnchor.MiddleRight, false, false);
				_kit.Raw(card, Say.It(GameTexts.Review(review.Reason, review.Variant)) + (review.StaffName == null ? "" : "  (" + Say.It(review.StaffName) + ")"), 20, 50, 1100, 40, 22, UiKit.Colours.Ink, TextAnchor.MiddleLeft, false, false);
				y += 107f;
			}
			if (list.Count == 0) _kit.Text(page, "Nobody wrote yet. Guests write after their stay.", Pad + 10, 130, 900, 40, 23, UiKit.Colours.Muted);
			Pages(page, list.Count, 6);
			book.MarkSeen();
		}

		void Analytics(RectTransform page)
		{
			var h = Hotel;
			Head(page, "Analytics", Say.It("Prices follow the demand by themselves"));
			var days = h.State.Days;
			var last = new Ledger();
			var from = Math.Max(0, days.Count - 30);
			for (var i = from; i < days.Count; i++) last.Add(days[i]);
			var taken = last.Rooms == 0 ? 0 : last.Occupied / (double)last.Rooms;
			UiBuilder.SetText(Stat(page, "Occupancy", 0), Math.Round(taken * 100) + "%");
			UiBuilder.SetText(Stat(page, "Price of a night", 1), UiKit.Money(last.Occupied == 0 ? 0 : last.Sales / last.Occupied));
			UiBuilder.SetText(Stat(page, "Income of a room", 2), UiKit.Money(last.Rooms == 0 ? 0 : last.Sales / last.Rooms));
			UiBuilder.SetText(Stat(page, "Guests lost", 3), last.Lost.ToString());

			Chart(page, "Rooms taken by days", 244, days.Count - from, i => days[from + i].Rooms == 0 ? 0 : days[from + i].Occupied / (double)days[from + i].Rooms, i => h.DateOn(days[from + i].Day), CrmLook.Primary);
			Chart(page, "Demand in the next two weeks", 540, Hotel.CalendarDays, i => Math.Min(1, h.Season(h.Day + i) / 1.8), i => h.DateOn(h.Day + i), CrmTheme.Hex(0xD3AC68));
		}

		void Chart(RectTransform page, string title, float top, int count, Func<int, double> part, Func<int, DateTime> date, Color colour)
		{
			var card = _kit.Card("Chart", page, Pad, top, 1144, 284, Color.white);
			_kit.Text(card, title, 20, 10, 900, 38, 23, UiKit.Colours.Ink, TextAnchor.MiddleLeft, true);
			if (count == 0)
			{
				_kit.Text(card, "The first day is not over yet.", 20, 60, 500, 36, 22, UiKit.Colours.Muted);
				return;
			}
			var step = 1104f / Mathf.Max(count, 10);
			for (var i = 0; i < count; i++)
			{
				var height = Mathf.Max(3f, (float)part(i) * 180f);
				_kit.Card("Bar", card, 20 + i * step, 240 - height, step - 6, height, colour, 0.2f);
				if (count <= 14 || i % 3 == 0) _kit.Raw(card, date(i).ToString("dd'/'MM", CultureInfo.InvariantCulture), 20 + i * step - 14, 246, step + 22, 28, 15, UiKit.Colours.Muted, TextAnchor.MiddleCenter, false, false);
			}
		}

		// ---- Team ----

		const string TabPeople = "people", TabWeek = "week";

		void Team(RectTransform page)
		{
			Head(page, "Team", Say.It("People: {0}", Hotel.State.Team.Count) + (Hotel.Program == null ? "" : ", " + Say.It("your plan has place for {0}", Hotel.Program.People > 99 ? Say.It("everybody") : Hotel.Program.People.ToString())));
			var x = Pad;
			foreach (var (id, name) in new[] { (SoftwareLibrary.Hiring.Id, SoftwareLibrary.Hiring.Name), (TabPeople, "Our team"), (TabWeek, "Week") })
			{
				_kit.Button(page, name, x, 112, 210, 54, _teamTab == id ? UiKit.Look.Primary : UiKit.Look.Quiet, () =>
				{
					// People are found in their own program.
					if (id == SoftwareLibrary.Hiring.Id) OpenApp(Apps.Jobs);
					else { _teamTab = id; Rebuild(); }
				}, 23).name = "Tab " + id;
				x += 220f;
			}
			if (_teamTab == TabWeek) Week(page);
			else People(page);
		}

		string _hireRole = RoleIds.Housekeeper;

		/// <summary>The name of an app of another program, what the program is, and the way to its real site.</summary>
		void HeadOf(RectTransform page, GameSoftware software, string title, string about = null)
		{
			Head(page, title, Say.It(about ?? software.About));
			_kit.Button(page, "Open the site", 968, 22, 204, 50, UiKit.Look.Quiet, () => Application.OpenURL(software.Site), 20).name = "Site";
		}

		void Staff(RectTransform page)
		{
			HeadOf(page, SoftwareLibrary.Hiring, Apps.Staff, "Who works here, and what guests write about them.");
			_kit.Raw(page, Say.It("People: {0}", Hotel.State.Team.Count), Pad + 6, 118, 500, 44, 24, UiKit.Colours.Ink, TextAnchor.MiddleLeft, true, false);
			_kit.Button(page, "Find people", 912, 112, 260, 54, UiKit.Look.Primary, () => Go(Apps.Jobs), 23).name = "FindPeople";
			People(page);
		}

		void Jobs(RectTransform page)
		{
			HeadOf(page, SoftwareLibrary.Hiring, Apps.Jobs);
			var card = _kit.Card("EduDB", page, Pad, 116, 1144, 706, Color.white);
			var y = 20f;
			foreach (var role in Catalog.Roles)
			{
				var id = role.Id;
				var button = _kit.Button(card, "", 20, y, 330, 78, _hireRole == id ? UiKit.Look.Primary : UiKit.Look.Quiet, () => { _hireRole = id; Rebuild(); });
				button.name = "Role " + id;
				var ink = _hireRole == id ? Color.white : UiKit.Colours.Ink;
				_kit.Text(button.transform, role.Name, 18, 4, 300, 40, 23, ink, TextAnchor.MiddleLeft, true, false);
				_kit.Raw(button.transform, Say.It("Works here: {0}", Hotel.Count(id)), 18, 42, 300, 30, 19, _hireRole == id ? Color.white : UiKit.Colours.Muted, TextAnchor.MiddleLeft, false, false);
				y += 85f;
			}
			var chosen = Catalog.Role(_hireRole);
			_kit.Text(card, chosen.Duties, 376, 20, 740, 36, 23, UiKit.Colours.Ink, TextAnchor.MiddleLeft, true, false);
			_kit.Text(card, chosen.Effect, 376, 58, 740, 34, 21, UiKit.Colours.Muted, TextAnchor.MiddleLeft, false, false);
			y = 112f;
			var why = Hotel.WhyNotHire(_hireRole);
			foreach (var candidate in Hotel.Candidates(_hireRole))
			{
				var person = _kit.Card("Candidate", card, 376, y, 748, 128, CrmLook.Soft);
				Face(person, candidate, 18, 22);
				_kit.Text(person, candidate.Name, 118, 14, 300, 40, 26, UiKit.Colours.Ink, TextAnchor.MiddleLeft, true, false);
				_kit.Raw(person, Say.It("{0} for a shift", UiKit.Money(candidate.Wage)), 118, 52, 340, 32, 21, UiKit.Colours.Muted, TextAnchor.MiddleLeft, false, false);
				_kit.Text(person, "Skill", 118, 86, 80, 28, 18, UiKit.Colours.Muted, TextAnchor.MiddleLeft, false, false);
				CrmLook.Progress(_kit, person, 200, 97, 230, (float)((candidate.Skill - 0.7) / 0.6));
				var hire = _kit.Button(person, "Hire", 540, 34, 186, 60, UiKit.Look.Primary, () => Game.Do(h => h.Hire(candidate)), 24);
				UiKit.SetState(hire, why == null, UiKit.Look.Primary, "Hire");
				hire.name = "Hire";
				y += 140f;
			}
			_kit.Text(card, why ?? "Tomorrow there are other people.", 376, 540, 748, 36, 20, why == null ? UiKit.Colours.Muted : UiKit.Colours.Danger, TextAnchor.MiddleLeft, false, false);
		}

		/// <summary>The first letter in a circle of the colour of the work.</summary>
		void Face(Transform parent, Employee employee, float x, float y)
		{
			var colour = PeopleView.Uniforms[employee.RoleId];
			HandDevice.Dot("Face", parent, x, y, 80, employee.RoleId == RoleIds.Cook ? CrmTheme.Hex(0xB98343) : colour);
			var name = Say.It(employee.Name);
			_kit.Raw(parent, name.Substring(0, 1), x, y, 80, 80, 38, Color.white, TextAnchor.MiddleCenter, true, false);
		}

		void People(RectTransform page)
		{
			var team = Hotel.State.Team;
			if (team.Count == 0) _kit.Text(page, "Nobody works here yet: you do everything yourself, and your day has five hours for it.", Pad + 10, 190, 1000, 60, 23, UiKit.Colours.Muted);
			var y = 182f;
			foreach (var employee in Shown(team, 6))
			{
				var role = Catalog.Role(employee.RoleId);
				var card = _kit.Card("Person", page, Pad, y, 1144, 92, Color.white);
				var face = _kit.Card("FaceHolder", card, 6, 0, 90, 92, Color.clear);
				face.localScale = Vector3.one * 0.82f;
				Face(face, employee, 6, 14);
				_kit.Text(card, employee.Name, 110, 8, 300, 40, 25, UiKit.Colours.Ink, TextAnchor.MiddleLeft, true, false);
				_kit.Text(card, role.Name, 110, 48, 320, 32, 20, UiKit.Colours.Muted, TextAnchor.MiddleLeft, false, false);
				_kit.Raw(card, Say.It("{0} for a shift", UiKit.Money(employee.Wage)), 440, 8, 330, 40, 21, UiKit.Colours.Ink, TextAnchor.MiddleLeft, false, false);
				var score = Hotel.State.Reviews.ScoreOf(employee.Id);
				_kit.Raw(card, score.Count == 0 ? Say.It("No reviews yet") : Say.It("Reviews: {0}, average {1}", score.Count, GameTexts.Stars(score.Average)), 440, 48, 400, 32, 20, UiKit.Colours.Muted, TextAnchor.MiddleLeft, false, false);
				var id = employee.Id;
				_kit.Button(card, "Let go", 940, 18, 184, 56, UiKit.Look.Quiet, () => Game.Do(h => { h.LetGo(id); return null; }), 22).name = "LetGo";
				y += 100f;
			}
			Pages(page, team.Count, 6);
		}

		static readonly string[] WeekdayNames = { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" };
		static readonly string[] ShiftNames = { "7", "15", "23" };

		void Week(RectTransform page)
		{
			const float left = 250f, step = 42f;
			var card = _kit.Card("Week", page, Pad, 182, 1144, 574, Color.white);
			for (var day = 0; day < 7; day++)
			{
				if (day == Hotel.WeekdayOf(Hotel.Day)) _kit.Card("Today", card, left + day * step * 3 - 2, 8, step * 3 - 4, 556, CrmLook.Pale);
				_kit.Text(card, WeekdayNames[day], left + day * step * 3, 10, step * 3 - 8, 30, 20, UiKit.Colours.Ink, TextAnchor.MiddleCenter, true, false);
				for (var shift = 0; shift < 3; shift++) _kit.Raw(card, ShiftNames[shift], left + (day * 3 + shift) * step, 38, step - 6, 24, 16, UiKit.Colours.Muted, TextAnchor.MiddleCenter, false, false);
			}
			var y = 66f;
			foreach (var employee in Shown(Hotel.State.Team, 10))
			{
				_kit.Text(card, employee.Name, 18, y - 2, 226, 26, 20, UiKit.Colours.Ink, TextAnchor.MiddleLeft, true, false);
				_kit.Text(card, Catalog.Role(employee.RoleId).Name, 18, y + 20, 226, 22, 15, UiKit.Colours.Muted, TextAnchor.MiddleLeft, false, false);
				for (var slot = 0; slot < Hotel.WeekSlots; slot++)
				{
					if (Array.IndexOf(Catalog.Role(employee.RoleId).Shifts, slot % 3) < 0) continue;
					var (who, at, works) = (employee, slot, WeekPlan.Works(employee.Week, slot));
					var cell = _kit.Button(card, "", left + slot * step, y, step - 6, 38, works ? UiKit.Look.Primary : UiKit.Look.Quiet, () => Game.Do(h => { h.SetShift(who, at, !works); return null; }));
					cell.name = "Shift " + slot;
				}
				y += 49f;
			}
			if (Hotel.State.Team.Count == 0) _kit.Text(card, "Nobody works here yet.", 18, 80, 700, 40, 22, UiKit.Colours.Muted);
			_kit.Text(page, "7, 15 and 23 are the hours when a shift begins. Eight hours are paid for each.", Pad + 6, 764, 690, 58, 19, UiKit.Colours.Muted);
			var own = _kit.Button(page, "Plan by itself", 912, 768, 260, 54, UiKit.Look.Quiet, () => Game.Do(h => { h.PlanByItself(); return null; }), 21);
			UiKit.SetState(own, Hotel.State.OwnPlan, UiKit.Look.Quiet, "Plan by itself");
			// Seven pages of ten are more people than any plan of this hotel has.
			if (Hotel.State.Team.Count > 10) Pages(page, Hotel.State.Team.Count, 10);
		}

		// ---- Rooms ----

		int _room;
		string _design = "";

		void Rooms(RectTransform page)
		{
			var h = Hotel;
			Head(page, "Rooms", Say.It("Furnished: {0} of {1}", h.State.Rooms.Count, Catalog.Rooms.Count));
			if (_room == 0) _room = Catalog.Rooms[0].Number;
			for (var i = 0; i < Catalog.Rooms.Count; i++)
			{
				var place = Catalog.Rooms[i];
				var number = place.Number;
				var ours = h.RoomOf(number) != null;
				var button = _kit.Button(page, "", Pad + i % 2 * 262, 116 + i / 2 * 140, 250, 128, _room == number ? UiKit.Look.Primary : UiKit.Look.Quiet, () => { _room = number; _design = ""; Rebuild(); });
				button.name = "Room " + number;
				var ink = _room == number ? Color.white : UiKit.Colours.Ink;
				var pale = _room == number ? Color.white : UiKit.Colours.Muted;
				_kit.Raw(button.transform, number.ToString(), 18, 10, 120, 44, 31, ink, TextAnchor.MiddleLeft, true, false);
				_kit.Text(button.transform, Catalog.Kind(place.Kind).Name, 18, 54, 220, 30, 20, pale, TextAnchor.MiddleLeft, false, false);
				_kit.Text(button.transform, !ours ? "Empty" : h.GuestIn(number) != null ? "Guests live here" : "Free", 18, 86, 220, 30, 19, pale, TextAnchor.MiddleLeft, false, false);
			}

			var kind = Catalog.KindOf(_room);
			var room = h.RoomOf(_room);
			var card = _kit.Card("Room", page, 562, 116, 610, 706, Color.white);
			_kit.Raw(card, Say.It("Room {0}", _room) + ", " + Say.It(kind.Name), 24, 16, 560, 48, 30, UiKit.Colours.Ink, TextAnchor.MiddleLeft, true, false);
			_kit.Raw(card, Say.It("For {0} people, {1} a night", kind.People, UiKit.Money(h.PriceOf(_room, h.Day))), 24, 64, 560, 36, 22, UiKit.Colours.Muted, TextAnchor.MiddleLeft, false, false);
			if (room == null)
			{
				_kit.Text(card, "An empty room. Furniture, a bathroom and linen make it ready for guests.", 24, 116, 560, 70, 22, UiKit.Colours.Ink);
				var why = h.WhyNotFurnish(_room);
				var furnish = _kit.Button(card, "", 24, 200, 562, 70, UiKit.Look.Primary, () => Game.Do(hotel => hotel.Furnish(_room)), 26);
				UiKit.SetState(furnish, why == null, UiKit.Look.Primary, "");
				UiKit.Raw(furnish, Say.It("Furnish for {0}", UiKit.Money(kind.Furnish)));
				furnish.name = "Furnish";
				if (why != null) _kit.Text(card, why, 24, 280, 560, 40, 20, UiKit.Colours.Danger);
				return;
			}
			_kit.Text(card, room.Broken != null ? GameTexts.Broken(room.Broken) : room.Cleaning == Cleaning.Ready ? "Clean and ready" : room.Cleaning == Cleaning.Dirty ? "Needs cleaning" : "Being cleaned", 24, 104, 560, 40, 23, room.Broken != null ? UiKit.Colours.Danger : UiKit.Colours.Ink, TextAnchor.MiddleLeft, true, false);

			_kit.Button(card, "Look at the room", 24, 160, 562, 64, UiKit.Look.Accent, () => LookAt(_room), 24).name = "LookAt";
			// The interior of the room is drawn in its own program.
			var software = SoftwareLibrary.Interiors;
			var vroom = _kit.Card("VRoom", card, 16, 250, 578, 236, CrmLook.Soft);
			_kit.Picture(vroom, "Logo", software.Logo, 18, 18, 76);
			_kit.Raw(vroom, software.Name, 112, 18, 300, 40, 28, UiKit.Colours.Ink, TextAnchor.MiddleLeft, true, false);
			_kit.Text(vroom, DesignState(room), 112, 58, 450, 56, 20, UiKit.Colours.Muted);
			_kit.Button(vroom, "Design this room in VRoom", 20, 140, 538, 68, UiKit.Look.Primary, () => Go(Apps.Designs), 24).name = "OpenVRoom";
		}

		string DesignState(Room room) => room?.Design == null ? "Now: the usual furniture" : Game.Designs.IsLoading(room.Number) ? "The design is loading" : Game.Designs.ProblemOf(room.Number) ?? "Now: your design from VRoom";

		/// <summary>VRoom: a room of the hotel gets the interior that somebody drew there.</summary>
		void RoomDesign(RectTransform page)
		{
			var h = Hotel;
			HeadOf(page, SoftwareLibrary.Interiors, Apps.Designs);
			if (_room == 0) _room = Catalog.Rooms[0].Number;
			for (var i = 0; i < Catalog.Rooms.Count; i++)
			{
				var number = Catalog.Rooms[i].Number;
				var button = _kit.Button(page, "", Pad + i % 2 * 262, 116 + i / 2 * 140, 250, 128, _room == number ? UiKit.Look.Primary : UiKit.Look.Quiet, () => { _room = number; _design = ""; Rebuild(); });
				button.name = "Room " + number;
				var pale = _room == number ? Color.white : UiKit.Colours.Muted;
				_kit.Raw(button.transform, number.ToString(), 18, 10, 120, 44, 31, _room == number ? Color.white : UiKit.Colours.Ink, TextAnchor.MiddleLeft, true, false);
				_kit.Text(button.transform, Catalog.KindOf(number).Name, 18, 54, 220, 30, 20, pale, TextAnchor.MiddleLeft, false, false);
				_kit.Text(button.transform, h.RoomOf(number) == null ? "Empty" : h.RoomOf(number).Design != null ? "Your design" : "Usual furniture", 18, 86, 220, 30, 19, pale, TextAnchor.MiddleLeft, false, false);
			}

			var room = h.RoomOf(_room);
			var size = HotelPlan.RoomRect(_room);
			string wide = size.width.ToString("0.0", CultureInfo.InvariantCulture), deep = size.height.ToString("0.0", CultureInfo.InvariantCulture);
			var card = _kit.Card("Design", page, 562, 116, 610, 706, Color.white);
			_kit.Raw(card, Say.It("Room {0}", _room) + ", " + Say.It(Catalog.KindOf(_room).Name), 24, 16, 560, 48, 30, UiKit.Colours.Ink, TextAnchor.MiddleLeft, true, false);
			Plan(card, size);
			if (room == null)
			{
				_kit.Text(card, "Furnish the room first", 24, 360, 562, 40, 23, UiKit.Colours.Ink);
				_kit.Button(card, "Go to the rooms", 24, 420, 562, 64, UiKit.Look.Primary, () => OpenApp(Apps.Rooms), 24).name = "GoToRooms";
				return;
			}
			_kit.Raw(card, Say.It("Draw this room in VRoom and paste the link of the project here. It may be up to {0} by {1} metres and needs a door.", wide, deep), 24, 338, 562, 92, 21, UiKit.Colours.Ink);
			_kit.Input(card, "Design", "Link or id of the project", _design, 24, 438, 562, 60, 21, text => _design = text);
			_kit.Button(card, "Use this design", 24, 512, 274, 60, UiKit.Look.Primary, () =>
			{
				var number = _room;
				Game.Do(_ => Game.Designs.Use(number, _design));
			}, 22).name = "UseDesign";
			var plain = _kit.Button(card, "Usual furniture", 312, 512, 274, 60, UiKit.Look.Quiet, () => Game.Do(hotel => hotel.SetDesign(_room, null)), 22);
			UiKit.SetState(plain, room.Design != null, UiKit.Look.Quiet, "Usual furniture");
			_kit.Text(card, DesignState(room), 24, 580, 562, 44, 20, room.Design != null && Game.Designs.ProblemOf(_room) != null ? UiKit.Colours.Danger : UiKit.Colours.Muted);
			_kit.Button(card, "Look at the room", 24, 630, 562, 60, UiKit.Look.Accent, () => LookAt(_room), 23).name = "LookAt";
		}

		/// <summary>The room from above, with its sizes and its door, as one begins to draw it.</summary>
		void Plan(RectTransform card, Rect size)
		{
			const float scale = 38f;
			float wide = size.width * scale, deep = size.height * scale, left = (610f - wide) / 2f, top = 80f + (210f - deep) / 2f;
			_kit.Card("Paper", card, 24, 72, 562, 254, CrmLook.Soft);
			_kit.Card("Walls", card, left, top, wide, deep, CrmLook.Primary, 0.1f);
			_kit.Card("Inside", card, left + 6, top + 6, wide - 12, deep - 12, Color.white, 0.1f);
			_kit.Card("Door", card, left + 0.45f * scale, top + deep - 7, 1.33f * scale, 8, CrmLook.Pale, 0.1f);
			_kit.Raw(card, Say.It("{0} m", size.width.ToString("0.0", CultureInfo.InvariantCulture)), left, top + deep + 2, wide, 30, 19, UiKit.Colours.Ink, TextAnchor.MiddleCenter, true, false);
			_kit.Raw(card, Say.It("{0} m", size.height.ToString("0.0", CultureInfo.InvariantCulture)), left + wide + 12, top, 110, deep, 19, UiKit.Colours.Ink, TextAnchor.MiddleLeft, true, false);
		}

		/// <summary>Puts the tablet away and brings the camera over a room.</summary>
		public void LookAt(int number)
		{
			var rect = HotelPlan.RoomRect(number);
			// The camera looks at the ground: a room upstairs is seen in the middle when it looks past it.
			var past = Catalog.Place(number).Floor * HotelPlan.FloorHeight / Mathf.Tan(Overhead.Pitch * Mathf.Deg2Rad);
			Overhead.Focus = new Vector3(rect.center.x, 0f, rect.center.y) + Quaternion.Euler(0f, Overhead.Yaw, 0f) * Vector3.forward * past;
			Overhead.Distance = 17f;
			App = null;
			Game.Look(Catalog.Place(number).Floor);
		}

		// ---- Plans ----

		void Plans(RectTransform page)
		{
			var h = Hotel;
			var software = SoftwareLibrary.Hotel;
			Head(page, "Plans", Say.It(software.About));
			var x = Pad;
			foreach (var plan in software.Plans)
			{
				var id = plan.Id;
				var mine = h.State.ProgramPlan == id;
				var card = _kit.Card("Plan", page, x, 122, 370, 560, Color.white);
				if (mine) _kit.Card("Mine", card, 0, 0, 370, 8, CrmLook.Primary, 0.1f);
				_kit.Raw(card, plan.Name, 26, 24, 320, 48, 34, UiKit.Colours.Ink, TextAnchor.MiddleLeft, true, false);
				_kit.Raw(card, plan.MonthFee == 0 ? Say.It("Costs nothing") : Say.It("{0} a month", UiKit.Money(plan.MonthFee)), 26, 74, 320, 42, 25, UiKit.Colours.Brand, TextAnchor.MiddleLeft, true, false);
				_kit.Text(card, plan.Adds, 26, 130, 320, 130, 21, UiKit.Colours.Ink, TextAnchor.UpperLeft);
				_kit.Raw(card, plan.Rooms > 99 ? Say.It("Any number of rooms and people") : Say.It("Up to {0} rooms and {1} people in the team", plan.Rooms, plan.People), 26, 270, 320, 64, 20, UiKit.Colours.Muted, TextAnchor.UpperLeft);
				_kit.Text(card, plan.Has(Parts.Analytics) ? "Prices follow the demand of every day." : plan.Has(Parts.Channels) ? "Platforms bring many guests and keep 15% of the price." : "Guests find you by phone, in the street and on your site.", 26, 346, 320, 96, 20, UiKit.Colours.Muted, TextAnchor.UpperLeft);
				var why = h.WhyNotChoosePlan(id);
				var button = _kit.Button(card, "", 26, 470, 318, 64, UiKit.Look.Primary, () => Game.Do(hotel => hotel.ChoosePlan(id)), 23);
				UiKit.SetState(button, why == null, UiKit.Look.Primary, why ?? (h.State.ProgramPlan == id ? "Keep this plan" : "Choose"));
				button.name = "Choose " + id;
				x += 386f;
			}
			var state = h.PlanIsPaid ? Say.It("Paid until {0}", h.Written(h.State.ProgramUntil)) : h.Program == null ? Say.It("Without a program bookings are written on paper, and one in ten is a mistake.") : Say.It("The free plan has no end.");
			if (h.State.NextPlan != null) state += " " + Say.It("After that: {0}", SoftwareLibrary.Plan(h.State.NextPlan).Name);
			_kit.Raw(page, state, Pad + 4, 704, 820, 60, 22, UiKit.Colours.Ink);
			_kit.Button(page, "Open the site", 942, 708, 230, 54, UiKit.Look.Quiet, () => Application.OpenURL(software.Site), 21);
		}
	}
}
