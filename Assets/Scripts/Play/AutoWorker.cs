#if UNITY_EDITOR
using ITKamianets.Engine.Work;

namespace WebArtWork.Hotel
{
	/// <summary>Works a shift by itself, through the same places and presses as a player. For tests only.</summary>
	public static class AutoWorker
	{
		/// <summary>Call once per frame.</summary>
		public static void Work(RolePlay play)
		{
			var job = play.Job;
			var step = job?.Step;
			if (step == null || step.Kind == StepKind.Watch) return;
			if (job.Asking)
			{
				if (step.Kind == StepKind.Ask) job.Answer(step.Question.Right);
				else if (job.Paid == step.Change) job.GiveChange();
				else
					foreach (var note in HotelJob.Notes)
					{
						if (note > step.Change - job.Paid) continue;
						job.Pay(note);
						break;
					}
				return;
			}
			if (job.Running)
			{
				if (step.Kind != StepKind.Wait && job.Progress >= (step.From + step.To) / 2) play.Act();
				return;
			}
			if (play.Focus == null) play.GoTo(play.Target.Value);
			else if (step.Kind == StepKind.Hold) play.HoldNow();
			else play.Act();
		}
	}
}
#endif
