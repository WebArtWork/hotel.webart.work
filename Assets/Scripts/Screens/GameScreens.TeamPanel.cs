using System;
using ITKamianets.Engine.Business;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.SimUi;
using ITKamianets.Engine.UI;
using UnityEngine;
using ITKamianets.Engine.Software;
using ITKamianets.Engine.Team;

namespace WebArtWork.Hotel
{
	/// <summary>The panel of the team, as in the Coffee Shop: who looks for a job, who works here and the plan of the week.</summary>
	public sealed partial class GameScreens
	{
		const float TeamWide = 800f, TeamHigh = 780f, TeamLeft = 32f, TeamInner = TeamWide - TeamLeft * 2f, RolesTop = 262f, RoleStep = 56f;

		void TeamPanel()
		{
			_panel = _kit.Card("Panel", _safe, 0, 0, TeamWide, TeamHigh, UiKit.Colours.Cream);
			_panel.anchorMin = _panel.anchorMax = _panel.pivot = Vector2.one;
			_panel.anchoredPosition = new Vector2(-24f, -144f);
			_kit.Text(_panel, "Team", TeamLeft, 14, 500, 50, 38, UiKit.Colours.Brand, TextAnchor.MiddleLeft, true, false);
			_kit.Text(_panel, _team == WeekTab ? "Three shifts a day. Tap to change." : _team == FindTab ? "People who look for work now. Hire them from the list." : "While a place is empty, you do that work yourself.", TeamLeft, 64, 660, 34, 22, UiKit.Colours.Muted, TextAnchor.MiddleLeft, false, false);
			_kit.Button(_panel, "X", TeamWide - 72, 18, 52, 52, UiKit.Look.Quiet, () => OpenSection(Section.None), 24).name = "Close";
			const float third = (TeamInner - 16f) / 3f;
			var x = TeamLeft;
			foreach (var (id, name) in new[] { (FindTab, SoftwareLibrary.Hiring.Name), (PeopleTab, "People"), (WeekTab, "Week") })
			{
				var button = _kit.Button(_panel, name, x, 108, third, 48, _team == id ? UiKit.Look.Primary : UiKit.Look.Quiet, () => { _team = id; Rebuild(); }, 24);
				button.name = "Part " + id;
				if (id == FindTab) _kit.Picture(button.transform, "Logo", SoftwareLibrary.Hiring.Logo, 8, 8, 32);
				x += third + 8f;
			}
			if (_team == WeekTab) TeamWeek();
			else if (_team == PeopleTab) TeamPeople();
			else TeamFind();
		}

		/// <summary>The roles on the left, for the people here and for the people who look for a job.</summary>
		void TeamRoles(float top)
		{
			var i = 0;
			foreach (var role in Catalog.Roles)
			{
				var id = role.Id;
				var button = _kit.Button(_panel, Say.It(role.Name) + "\n" + Say.It("{0} of {1}", Hotel.Count(id), role.Limit), TeamLeft, top + i++ * (top > 200f ? RoleStep : RoleStep + 10f), 190, RoleStep - 5f,
					id == _hireRole ? UiKit.Look.Primary : UiKit.Look.Quiet, () => { _hireRole = id; Rebuild(); }, 17);
				button.name = "Role " + id;
			}
		}

		void TeamFind()
		{
			const float x = TeamLeft + 202f, width = TeamInner - 202f, high = 112f;
			var software = SoftwareLibrary.Hiring;
			var head = _kit.Card("PeopleFrom", _panel, TeamLeft, 164, TeamInner, 88, UiKit.Colours.Oat);
			_kit.Picture(head, "Logo", software.Logo, 14, 10, 68);
			_kit.Text(head, software.Name, 98, 4, 300, 44, 31, UiKit.Colours.Ink, TextAnchor.MiddleLeft, true, false);
			_kit.Text(head, software.Kind, 98, 46, 400, 30, 20, UiKit.Colours.Brand, TextAnchor.MiddleLeft, true, false);
			_kit.Button(head, "Open the site", TeamInner - 224, 20, 210, 48, UiKit.Look.Quiet, () => Application.OpenURL(software.Site), 20).name = "Site";
			TeamRoles(RolesTop);
			var role = Catalog.Role(_hireRole);
			_kit.Text(_panel, role.Name, x, RolesTop - 2, width, 38, 27, UiKit.Colours.Ink, TextAnchor.MiddleLeft, true, false);
			_kit.Text(_panel, role.Duties, x, RolesTop + 36, width, 44, 18, UiKit.Colours.Muted, TextAnchor.UpperLeft);
			var why = Hotel.WhyNotHire(_hireRole);
			var y = RolesTop + 84f;
			foreach (var candidate in Hotel.Candidates(_hireRole))
			{
				var person = _kit.Card("Candidate", _panel, x, y, width, high, UiKit.Colours.Oat);
				_kit.Text(person, candidate.Name, 18, 10, 220, 36, 26, UiKit.Colours.Ink, TextAnchor.MiddleLeft, true, false);
				_kit.Raw(person, Say.It("Skill {0}%", Math.Round(candidate.Skill * 100)), 240, 10, 150, 36, 21, UiKit.Colours.Ink, TextAnchor.MiddleLeft, true, false);
				_kit.Raw(person, Say.It("{0} for a shift", UiKit.Money(candidate.Wage)), 18, 58, 370, 34, 21, UiKit.Colours.Muted, TextAnchor.MiddleLeft, false, false);
				var hire = _kit.Button(person, "Hire", width - 142, 28, 126, 56, UiKit.Look.Primary, () => Game.Do(h => h.Hire(candidate)), 25);
				UiKit.SetState(hire, why == null, UiKit.Look.Primary, "Hire");
				hire.name = "Hire";
				y += high + 8f;
			}
			_kit.Text(_panel, role.Effect, x, y + 2, width, 50, 19, UiKit.Colours.Brand, TextAnchor.UpperLeft, true);
			_kit.Text(_panel, why ?? "Tomorrow there are other people.", x, y + 54, width, 40, 19, why == null ? UiKit.Colours.Muted : UiKit.Colours.Danger, TextAnchor.UpperLeft, true);
		}

		void TeamPeople()
		{
			TeamRoles(166f);
			const float x = TeamLeft + 202f, width = TeamInner - 202f;
			var role = Catalog.Role(_hireRole);
			var id = role.Id;
			_kit.Text(_panel, role.Name, x, 166, width - 150, 44, 29, UiKit.Colours.Ink, TextAnchor.MiddleLeft, true, false);
			_kit.Button(_panel, "Begin", x + width - 140, 166, 140, 46, UiKit.Look.Accent, () => Game.Work(id), 24).name = "Begin " + id;
			_kit.Text(_panel, role.Duties, x, 216, width, 52, 20, UiKit.Colours.Ink, TextAnchor.UpperLeft);
			_kit.Text(_panel, role.Effect, x, 270, width, 52, 20, UiKit.Colours.Brand, TextAnchor.UpperLeft, true);
			var y = 330f;
			foreach (var employee in Hotel.State.Team)
			{
				if (employee.RoleId != id) continue;
				var card = _kit.Card("Person", _panel, x, y, width, 68, UiKit.Colours.Oat, 0.6f);
				var person = employee.Id;
				var score = Hotel.State.Reviews.ScoreOf(person);
				_kit.Text(card, employee.Name, 14, 4, 190, 32, 22, UiKit.Colours.Ink, TextAnchor.MiddleLeft, true, false);
				_kit.Raw(card, Say.It("{0} for a shift", UiKit.Money(employee.Wage)), 14, 36, 220, 28, 17, UiKit.Colours.Muted, TextAnchor.MiddleLeft, false, false);
				_kit.Raw(card, score.Count == 0 ? Say.It("No reviews yet") : Say.It("Reviews: {0}, average {1}", score.Count, GameTexts.Stars(score.Average)), 236, 4, width - 350, 60, 17, UiKit.Colours.Muted);
				_kit.Button(card, "Let go", width - 104, 12, 92, 44, UiKit.Look.Quiet, () => Game.Do(h => { h.LetGo(person); return null; }), 19).name = "LetGo";
				y += 76f;
			}
			if (Hotel.Count(id) < role.Limit)
				_kit.Button(_panel, Say.It("Find people on {0}", SoftwareLibrary.Hiring.Name), x, y + 6, width, 56, UiKit.Look.Primary, () => Show(Section.Team, ref _team, FindTab), 23).name = "FindPeople";
		}

		void TeamWeek()
		{
			const float names = 176f, cell = 26f, day = cell * 3 + 2f;
			var today = Hotel.WeekdayOf(Hotel.Day);
			for (var i = 0; i < 7; i++)
			{
				_kit.Text(_panel, WeekdayNames[i], TeamLeft + names + i * day, 166, cell * 3, 28, 19, i == today ? UiKit.Colours.Brand : UiKit.Colours.Muted, TextAnchor.MiddleCenter, i == today, false);
				for (var shift = 0; shift < 3; shift++) _kit.Raw(_panel, ShiftNames[shift], TeamLeft + names + i * day + shift * cell, 192, cell - 2, 22, 14, UiKit.Colours.Muted, TextAnchor.MiddleCenter, false, false);
			}
			var y = 218f;
			foreach (var employee in Shown(Hotel.State.Team, 10))
			{
				_kit.Text(_panel, employee.Name, TeamLeft, y - 2, names - 8, 24, 20, UiKit.Colours.Ink, TextAnchor.MiddleLeft, true, false);
				_kit.Text(_panel, Catalog.Role(employee.RoleId).Name, TeamLeft, y + 20, names - 8, 20, 14, UiKit.Colours.Muted, TextAnchor.MiddleLeft, false, false);
				for (var slot = 0; slot < Hotel.WeekSlots; slot++)
				{
					if (Array.IndexOf(Catalog.Role(employee.RoleId).Shifts, slot % 3) < 0) continue;
					var (who, at, works) = (employee, slot, WeekPlan.Works(employee.Week, slot));
					var button = _kit.Button(_panel, "", TeamLeft + names + slot / 3 * day + slot % 3 * cell, y + 2, cell - 2, 36, works ? UiKit.Look.Primary : UiKit.Look.Quiet, () => Game.Do(h => { h.SetShift(who, at, !works); return null; }));
					button.name = "Shift " + slot;
				}
				y += 46f;
			}
			if (Hotel.State.Team.Count == 0) _kit.Text(_panel, "Nobody works here yet.", TeamLeft, 226, TeamInner, 40, 22, UiKit.Colours.Muted);
			_kit.Text(_panel, "7, 15 and 23 are the hours when a shift begins. Eight hours are paid for each.", TeamLeft, 684, 450, 60, 18, UiKit.Colours.Muted);
			var own = _kit.Button(_panel, "Plan by itself", TeamLeft + TeamInner - 260, 690, 260, 54, UiKit.Look.Quiet, () => Game.Do(h => { h.PlanByItself(); return null; }), 21);
			UiKit.SetState(own, Hotel.State.OwnPlan, UiKit.Look.Quiet, "Plan by itself");
			if (Hotel.State.Team.Count > 10) Pages(_panel, Hotel.State.Team.Count, 10);
		}
	}
}
