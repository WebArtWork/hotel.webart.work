using System;
using System.Collections.Generic;
using ITKamianets.Engine.Business;
using ITKamianets.Engine.Service;

namespace WebArtWork.Hotel
{
	/// <summary>Hiring from EduDB, the plan of the week with three shifts a day, and the plan of the program.</summary>
	public sealed partial class Hotel
	{
		public const int WeekSlots = 21;
		/// <summary>Forty hours: five shifts.</summary>
		public const int ShiftsAWeek = 5;
		const int MonthDays = 30;

		// ---- People ----

		/// <summary>Who looks for this work today. The same day always shows the same ones, and tomorrow there are others.</summary>
		public List<Employee> Candidates(string roleId)
		{
			var role = Catalog.Role(roleId);
			var list = new List<Employee>();
			for (var i = 0; i < 6 && list.Count < 3; i++)
			{
				var seed = Chance.Mix(Chance.Hash(roleId) + (ulong)Day * 31 + (ulong)i * 7919 + (ulong)State.Seed);
				var skill = Math.Round(0.80 + 0.45 * Chance.Unit(seed), 2);
				var ask = role.Wage * (0.35 + 0.65 * skill) * (0.92 + 0.16 * Chance.Unit(Chance.Mix(seed)));
				var employee = new Employee { Id = roleId + "-" + Day + "-" + i, RoleId = roleId, Name = FreeName(seed, list), Skill = skill, Wage = (int)(Math.Round(ask / 10) * 10), Look = (int)(seed % 97), HiredDay = Day };
				if (!State.Team.Exists(e => e.Id == employee.Id)) list.Add(employee);
			}
			return list;
		}

		string FreeName(ulong start, List<Employee> others)
		{
			var names = Catalog.FirstNames;
			for (var i = 0; i < names.Length; i++)
			{
				var name = names[(int)((start + (ulong)i) % (ulong)names.Length)];
				if (!State.Team.Exists(e => e.Name == name) && !others.Exists(e => e.Name == name)) return name;
			}
			return names[(int)(start % (ulong)names.Length)];
		}

		public string WhyNotHire(string roleId)
		{
			if (Count(roleId) >= Catalog.Role(roleId).Limit) return "There are enough people for this work";
			return Program != null && State.Team.Count >= Program.People ? "Your plan has no place for more people" : null;
		}

		public string Hire(Employee candidate)
		{
			var problem = WhyNotHire(candidate.RoleId);
			if (problem != null) return problem;
			State.Team.Add(candidate);
			if (State.OwnPlan) PlanFor(candidate);
			else PlanWeek();
			SeeWhoIsHere();
			return null;
		}

		public bool LetGo(string id)
		{
			if (State.Team.RemoveAll(e => e.Id == id) == 0) return false;
			State.Reviews.Forget(id);
			if (!State.OwnPlan) PlanWeek();
			SeeWhoIsHere();
			return true;
		}

		public void SetShift(Employee employee, int slot, bool works)
		{
			State.OwnPlan = true;
			employee.Week = WeekPlan.With(employee.Week, slot, works);
			SeeWhoIsHere();
		}

		public void PlanByItself()
		{
			State.OwnPlan = false;
			PlanWeek();
			SeeWhoIsHere();
		}

		void PlanWeek()
		{
			foreach (var employee in State.Team) employee.Week = 0;
			foreach (var employee in State.Team) PlanFor(employee);
		}

		/// <summary>
		/// Five shifts where they are needed most: first the ones with nobody, the earlier shift of the day before the later one, and
		/// never two shifts in a row, so that everybody sleeps.
		/// </summary>
		void PlanFor(Employee employee)
		{
			var role = Catalog.Role(employee.RoleId);
			var need = NeedOf(role.Id);
			for (var n = WeekPlan.Shifts(employee.Week); n < ShiftsAWeek; n++)
			{
				var best = -1;
				var bestRank = double.MaxValue;
				for (var day = 0; day < 7; day++)
				{
					var busy = false;
					for (var shift = 0; shift < Clock.Shifts; shift++) busy |= WeekPlan.Works(employee.Week, WeekPlan.Slot(day, shift, Clock.Shifts));
					if (busy) continue;
					foreach (var shift in role.Shifts)
					{
						var slot = WeekPlan.Slot(day, shift, Clock.Shifts);
						if (WeekPlan.Works(employee.Week, (slot + 1) % WeekSlots) || WeekPlan.Works(employee.Week, (slot + WeekSlots - 1) % WeekSlots)) continue;
						// People arrive most on Friday and Saturday.
						var rank = PlannedIn(role.Id, slot) * 100 + need[shift] * 10 - Catalog.Weekdays[day];
						if (rank >= bestRank) continue;
						(best, bestRank) = (slot, rank);
					}
				}
				if (best < 0) return;
				employee.Week = WeekPlan.With(employee.Week, best, true);
			}
		}

		/// <summary>Smaller is more important. Guests arrive in the second shift, and rooms are cleaned in the first.</summary>
		static int[] NeedOf(string roleId) => roleId == RoleIds.Receptionist ? new[] { 1, 0, 2 } : new[] { 0, 1, 2 };

		public int PlannedIn(string roleId, int slot)
		{
			var count = 0;
			foreach (var employee in State.Team)
				if (employee.RoleId == roleId && WeekPlan.Works(employee.Week, slot)) count++;
			return count;
		}

		// ---- The program ----

		public Plan Program => SoftwareLibrary.Plan(State.ProgramPlan);
		public bool Has(Parts part) => Program is Plan plan && plan.Has(part);
		public bool PlanIsPaid => Program != null && Program.MonthFee > 0 && Day < State.ProgramUntil;

		/// <summary>What has to be paid now. A dearer plan costs the difference of the days that are left.</summary>
		public double PriceOfPlan(string id)
		{
			var plan = SoftwareLibrary.Plan(id);
			if (id == State.ProgramPlan || PlanIsPaid && plan.MonthFee < Program.MonthFee) return 0;
			return PlanIsPaid ? Math.Ceiling((plan.MonthFee - Program.MonthFee) * (double)(State.ProgramUntil - Day) / MonthDays) : plan.MonthFee;
		}

		public string WhyNotChoosePlan(string id)
		{
			var plan = SoftwareLibrary.Plan(id);
			if (plan == null) return "Unknown plan";
			if (State.ProgramPlan == id && State.NextPlan == null) return "Your plan";
			if (State.NextPlan == id) return "Chosen";
			if (State.Team.Count > plan.People) return "Your team is too big for this plan";
			return State.Cash < PriceOfPlan(id) ? "Not enough money" : null;
		}

		/// <summary>A dearer plan works at once, a cheaper one after the paid month.</summary>
		public string ChoosePlan(string id)
		{
			var problem = WhyNotChoosePlan(id);
			if (problem != null) return problem;
			var s = State;
			if (s.ProgramPlan == id)
			{
				s.NextPlan = null;
				return null;
			}
			var plan = SoftwareLibrary.Plan(id);
			if (PlanIsPaid && plan.MonthFee < Program.MonthFee)
			{
				s.NextPlan = id;
				return null;
			}
			var price = PriceOfPlan(id);
			if (!PlanIsPaid) s.ProgramUntil = plan.MonthFee > 0 ? Day + MonthDays : 0;
			s.Cash -= price;
			s.ProgramPlan = id;
			s.NextPlan = null;
			return null;
		}

		/// <summary>The month is over: the next one is paid, or the free plan is left.</summary>
		void ProgramMorning()
		{
			var s = State;
			if (Program == null || Program.MonthFee == 0 || Day < s.ProgramUntil) return;
			var next = SoftwareLibrary.Plan(s.NextPlan) ?? Program;
			s.NextPlan = null;
			if (next.MonthFee > s.Cash) next = SoftwareLibrary.Hotel.Plans[0];
			s.ProgramPlan = next.Id;
			s.ProgramUntil = next.MonthFee > 0 ? Day + MonthDays : 0;
			s.Cash -= next.MonthFee;
		}
	}
}
