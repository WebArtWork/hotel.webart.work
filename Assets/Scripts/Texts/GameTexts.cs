using System;
using System.Globalization;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.SimUi;
using UnityEngine;
using ITKamianets.Engine.Software;

namespace WebArtWork.Hotel
{
	/// <summary>Sentences for ids of the rules.</summary>
	public static class GameTexts
	{
		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		public static void Begin() => Say.Begin(GameInfo.Id, Ukrainian.Texts, SoftwareTexts.Ukrainian, SimUiTexts.Ukrainian);

		public static string Stars(double rating) => rating.ToString("0.0", Say.Language == Language.Ukrainian ? CultureInfo.GetCultureInfo("uk-UA") : CultureInfo.InvariantCulture);

		public static string Days(double days) => Math.Round(days, 1).ToString("0.#", Say.Language == Language.Ukrainian ? CultureInfo.GetCultureInfo("uk-UA") : CultureInfo.InvariantCulture);

		public static string Time(double days)
		{
			var text = Days(days);
			return text == "1" ? Say.It("one day") : Say.It("{0} days", text);
		}

		public static string Broken(string id)
		{
			switch (id)
			{
				case BreakIds.Tap: return "the tap leaks";
				case BreakIds.Heating: return "the heating does not work";
				case BreakIds.Lock: return "the lock is broken";
				default: return "the shower does not work";
			}
		}

		public static string Channel(string id)
		{
			switch (id)
			{
				case ChannelIds.Phone: return "By phone";
				case ChannelIds.Street: return "From the street";
				case ChannelIds.Website: return "Website";
				default: return "Booking platform";
			}
		}

		public static string StageOf(Stage stage)
		{
			switch (stage)
			{
				case Stage.Booked: return "Booked";
				case Stage.Waiting: return "Waits at the desk";
				case Stage.Staying: return "Stays here";
				case Stage.Leaving: return "Leaves";
				case Stage.Left: return "Left";
				case Stage.NoShow: return "Did not come";
				case Stage.TurnedAway: return "Went away";
				default: return "Cancelled";
			}
		}

		/// <summary>Two ways to say it, so ten reviews do not read the same.</summary>
		public static string Review(string reason, int variant)
		{
			var first = variant % 2 == 0;
			switch (reason)
			{
				case ReasonIds.Fast: return first ? "We had our key in a minute." : "A warm welcome, and no waiting at all.";
				case ReasonIds.Wait: return first ? "We stood at the desk for ages." : "Nobody at the reception when we came.";
				case ReasonIds.Clean: return first ? "The room was perfectly clean." : "Fresh linen every day. Very tidy.";
				case ReasonIds.Dirty: return first ? "Nobody cleaned our room." : "Dust, and no fresh towels.";
				case ReasonIds.Breakfast: return first ? "The breakfast is worth getting up for." : "Tasty breakfast, a lot to choose from.";
				case ReasonIds.NoBreakfast: return first ? "A good place, but we had no breakfast." : "No breakfast. We had to look for a cafe.";
				case ReasonIds.Works: return first ? "Everything in the room works." : "Warm room, good shower, a quiet night.";
				case ReasonIds.Broken: return first ? "Things in the room are broken." : "Something did not work, and nobody repaired it.";
				case ReasonIds.Price: return first ? "A fair price for this room." : "Good value, we will come again.";
				case ReasonIds.Dear: return first ? "Too expensive for what you get." : "For this money we expected more.";
				default: return first ? "We had a booking and got no room!" : "They kept us waiting until we left.";
			}
		}
	}
}
