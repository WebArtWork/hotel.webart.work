using System;
using System.Collections.Generic;
using ITKamianets.Engine.Business;
using ITKamianets.Engine.Service;
using ITKamianets.Engine.Software;
using ITKamianets.Engine.Team;

namespace WebArtWork.Hotel
{
	/// <summary>Hiring from EduDB, the plan of the week with three shifts a day, and the plan of the program.</summary>
	public sealed partial class Hotel
	{
		public const int WeekSlots = 21;
		/// <summary>Forty hours: five shifts.</summary>
		public const int ShiftsAWeek = 5;

		// ---- People ----

		/// <summary>Who looks for this work today.</summary>
		public List<Employee> Candidates(string roleId) => Roster.Candidates(Catalog.Role(roleId), Day, State.Seed, Catalog.FirstNames, State.Team);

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
		/// never two shifts in a row, so that everybody sleeps. People arrive most on Friday and Saturday.
		/// </summary>
		void PlanFor(Employee employee) =>
			Roster.Plan(employee, Catalog.Role(employee.RoleId), State.Team, Clock.Shifts, ShiftsAWeek, Catalog.Weekdays, NeedOf(employee.RoleId));

		/// <summary>Smaller is more important. Guests arrive in the second shift, and rooms are cleaned in the first.</summary>
		static int[] NeedOf(string roleId) => roleId == RoleIds.Receptionist ? new[] { 1, 0, 2 } : new[] { 0, 1, 2 };

		public int PlannedIn(string roleId, int slot) => Roster.PlannedIn(State.Team, roleId, slot);

		// ---- The program ----

		public SoftwarePlan Program => SoftwareLibrary.Plan(State.ProgramPlan);
		public bool Has(Parts part) => Program is SoftwarePlan plan && plan.Has((int)part);
		public bool PlanIsPaid => Subscription.IsPaid(SoftwareLibrary.Hotel, State.ProgramPlan, State.ProgramUntil, Day);

		/// <summary>What has to be paid now. A dearer plan costs the difference of the days that are left.</summary>
		public double PriceOfPlan(string id) => Subscription.Price(SoftwareLibrary.Hotel, id, State.ProgramPlan, State.ProgramUntil, Day);

		public string WhyNotChoosePlan(string id)
		{
			// On a copy: nothing is paid and nothing changes.
			var s = State;
			var (plan, next, until, cash) = (s.ProgramPlan, s.NextPlan, s.ProgramUntil, s.Cash);
			return Subscription.Choose(SoftwareLibrary.Hotel, id, s.Team.Count, Day, ref plan, ref next, ref until, ref cash);
		}

		/// <summary>A dearer plan works at once, a cheaper one after the paid month.</summary>
		public string ChoosePlan(string id) =>
			Subscription.Choose(SoftwareLibrary.Hotel, id, State.Team.Count, Day, ref State.ProgramPlan, ref State.NextPlan, ref State.ProgramUntil, ref State.Cash);

		/// <summary>The month is over: the next one is paid, or the free plan is left.</summary>
		void ProgramMorning() => Subscription.Morning(SoftwareLibrary.Hotel, Day, ref State.ProgramPlan, ref State.NextPlan, ref State.ProgramUntil, ref State.Cash);
	}
}
