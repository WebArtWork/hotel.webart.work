using System.Collections.Generic;
using ITKamianets.Engine.Input;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.SimUi;
using ITKamianets.Engine.UI;
using ITKamianets.Engine.Work;
using UnityEngine;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.UI;

namespace WebArtWork.Hotel
{
	/// <summary>What is on the screen while the player works in a role: what a press does, the needle, questions, the thought of the player and the way to the next place.</summary>
	public sealed class PlayScreen
	{
		const float WordSeconds = 2.6f;

		readonly UiKit _kit;
		readonly HotelGame _game;
		readonly RectTransform _root, _safe;
		readonly RectTransform _promptCard, _needleBar, _green, _needle, _thoughtCard, _marker, _noteCard;
		readonly Text _prompt, _word, _time, _thoughtTitle, _thought, _markerName, _note;
		RectTransform _question;
		Text _paid;
		GameObject _touch, _doors;
		JobStep _asked;
		bool _wasPaused;
		float _wordBorn = -10f;

		/// <summary>The player takes the phone or the tablet.</summary>
		public event System.Action DeviceAsked;

		RolePlay Play => _game.Play;
		HotelJob Job => Play.Job;

		public PlayScreen(UiKit kit, HotelGame game, Transform canvas, Transform safe)
		{
			(_kit, _game) = (kit, game);
			_root = Layer("PlayScreen", canvas);
			_root.SetSiblingIndex(safe.GetSiblingIndex());
			_safe = Layer("PlaySafe", safe);
			var colours = UiKit.Colours;

			var dot = Round(_kit.Card("Crosshair", _root, 0, 0, 12, 12, new Color(1f, 1f, 1f, 0.9f)));
			Centre(dot, 0f, 0f, 12f, 12f);
			_marker = Centre(Round(_kit.Card("Marker", _root, 0, 0, 30, 30, colours.Amber)), 0f, 0f, 30f, 30f);
			_markerName = Outlined(_kit.Raw(_marker, "", 0, 0, 300, 40, 24, colours.Cream, TextAnchor.MiddleCenter, true, false));
			Centre(_markerName.rectTransform, 0f, 36f, 300f, 40f);

			_promptCard = Still(Centre(_kit.Card("Prompt", _root, 0, 0, 760, 64, colours.BrandDark), 0f, -190f, 760f, 64f));
			_prompt = _kit.Raw(_promptCard, "", 16, 0, 728, 64, 28, colours.Cream, TextAnchor.MiddleCenter, true, false);
			_word = Outlined(_kit.Raw(_root, "", 0, 0, 1000, 90, 34, colours.Cream, TextAnchor.MiddleCenter, true));
			Centre(_word.rectTransform, 0f, 170f, 1000f, 90f);
			_needleBar = Still(Centre(_kit.Card("Needle", _root, 0, 0, 560, 44, colours.Cream), 0f, -110f, 560f, 44f));
			_green = Still(_kit.Card("Green", _needleBar, 0, 6, 10, 32, colours.Good, 0.4f));
			_needle = Still(_kit.Card("Mark", _needleBar, 0, -6, 10, 56, colours.Danger, 0.2f));
			_time = Outlined(_kit.Raw(_root, "", 0, 0, 560, 44, 30, colours.Cream, TextAnchor.MiddleCenter, true, false));
			Centre(_time.rectTransform, 0f, -62f, 560f, 44f);

			// Which room, which guest: what one has to remember on the way.
			_noteCard = Still(Anchor(_kit.Card("Note", _safe, 0, 0, 700, 54, colours.Brand), new Vector2(0.5f, 1f), new Vector2(0f, -144f)));
			_note = _kit.Raw(_noteCard, "", 18, 0, 664, 54, 23, colours.Cream, TextAnchor.MiddleCenter, true, false);

			// What the player thinks: a cloud with two small ones below it, so nobody takes it for a page of a program.
			_thoughtCard = Still(Anchor(_kit.Card("Thought", _root, 0, 0, 900, 122, Color.white, 2.2f), new Vector2(0.5f, 0f), new Vector2(0f, 60f)));
			foreach (var (x, y, size) in new[] { (-34f, -16f, 26f), (-52f, -36f, 14f) })
			{
				var puff = Round(_kit.Card("Puff", _thoughtCard, 0, 0, size, size, Color.white));
				Centre(puff, 0f, 0f, size, size);
				puff.anchorMin = puff.anchorMax = new Vector2(0.5f, 0f);
				puff.anchoredPosition = new Vector2(x, y);
			}
			_thoughtTitle = _kit.Raw(_thoughtCard, "", 50, 10, 800, 36, 25, colours.Brand, TextAnchor.MiddleCenter, true, false);
			_thought = _kit.Raw(_thoughtCard, "", 50, 46, 800, 68, 25, colours.Ink, TextAnchor.UpperCenter);

			game.Play.Started += Open;
			game.Play.Ended += _ => Close();
			Close();
		}

		// ---- Small parts ----

		static RectTransform Layer(string name, Transform parent)
		{
			var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
			rect.SetParent(parent, false);
			(rect.anchorMin, rect.anchorMax) = (Vector2.zero, Vector2.one);
			rect.offsetMin = rect.offsetMax = Vector2.zero;
			return rect;
		}

		static RectTransform Anchor(RectTransform rect, Vector2 anchor, Vector2 position)
		{
			rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
			rect.anchoredPosition = position;
			return rect;
		}

		static RectTransform Centre(RectTransform rect, float x, float y, float width, float height)
		{
			Anchor(rect, Vector2.one * 0.5f, new Vector2(x, y)).sizeDelta = new Vector2(width, height);
			return rect;
		}

		static RectTransform Still(RectTransform card)
		{
			card.GetComponent<Image>().raycastTarget = false;
			return card;
		}

		static RectTransform Round(RectTransform card)
		{
			card.GetComponent<Image>().sprite = UiShapes.Circle(true);
			return Still(card);
		}

		static Text Outlined(Text text)
		{
			var outline = text.gameObject.AddComponent<Outline>();
			var ink = UiKit.Colours.Ink;
			outline.effectColor = new Color(ink.r, ink.g, ink.b, 0.85f);
			outline.effectDistance = new Vector2(2f, -2f);
			return text;
		}

		// ---- The shift begins and ends ----

		string EndText => Play.IsOwner ? "Finish this work" : "Finish the shift";

		void Open()
		{
			_root.gameObject.SetActive(true);
			_safe.gameObject.SetActive(true);
			_word.text = "";
			_asked = null;
			Job.Marked += (quality, word) => Tell(Say.It(word), quality >= 0.6);
			Job.Result += Tell;
			if (CameraPad.IsTouch) BuildTouch();
			var device = Say.It(RoleDevices.HasTablet(Play.RoleId) ? "Tablet" : "Phone");
			Side("EndWork", Say.It(EndText), 0, UiKit.Look.Quiet, _game.FinishWork);
			Side("TakeDevice", CameraPad.IsTouch ? device : device + "  [V]", 1, UiKit.Look.Accent, () => DeviceAsked?.Invoke());
			// Whoever runs the hotel opens it from where they stand.
			_doors = Play.IsOwner || Play.RoleId == RoleIds.Manager ? Side("OpenDoors", Say.It("Open the hotel"), 2, UiKit.Look.Primary, () => _game.Do(hotel => hotel.SetOpen(true))) : null;
		}

		GameObject Side(string name, string text, int index, UiKit.Look look, System.Action press)
		{
			var button = UiKit.Raw(_kit.Button(_safe, "", 0, 0, 290, 64, look, press, 25), text);
			button.name = name;
			Anchor((RectTransform)button.transform, Vector2.one, new Vector2(-24f, -148f - index * 76f));
			return button.gameObject;
		}

		void Close()
		{
			_root.gameObject.SetActive(false);
			_safe.gameObject.SetActive(false);
			CloseQuestion();
			foreach (Transform part in _safe)
				if (part != _noteCard) Object.Destroy(part.gameObject);
			if (_touch != null) Object.Destroy(_touch);
			_touch = _doors = null;
		}

		void BuildTouch()
		{
			// Dragging anywhere else looks around; the stick and the button lie above it.
			_touch = UiBuilder.Box("LookArea", _root, Vector2.zero, Vector2.one, Color.clear);
			_touch.transform.SetAsFirstSibling();
			_touch.AddComponent<TouchLookArea>();
			var pad = Anchor(_kit.Card("StickPad", _safe, 0, 0, 240, 240, new Color(1f, 1f, 1f, 0.35f)), Vector2.zero, new Vector2(48f, 48f));
			pad.GetComponent<Image>().sprite = UiShapes.Circle(true);
			var knob = Centre(_kit.Card("Stick", pad, 0, 0, 110, 110, UiKit.Colours.Cream), 0f, 0f, 110f, 110f);
			knob.GetComponent<Image>().sprite = UiShapes.Circle(true);
			On<OnScreenStick>(knob.gameObject, EngineTouchControls.Move).movementRange = 80f;
			var act = Anchor(_kit.Card("Act", _safe, 0, 0, 190, 190, UiKit.Colours.Amber), Vector2.right, new Vector2(-64f, 72f));
			act.GetComponent<Image>().sprite = UiShapes.Circle(true);
			_kit.Text(act, "Do it", 20, 0, 150, 190, 34, UiKit.Colours.Ink, TextAnchor.MiddleCenter, true, false);
			On<OnScreenButton>(act.gameObject, EngineTouchControls.Interact);
		}

		/// <summary>The control has to know its path before it is switched on.</summary>
		static T On<T>(GameObject target, string control) where T : OnScreenControl
		{
			target.SetActive(false);
			var part = target.AddComponent<T>();
			part.controlPath = EngineTouchControls.Path(control);
			target.SetActive(true);
			return part;
		}

		// ---- Questions ----

		void CloseQuestion()
		{
			if (_question != null) Object.Destroy(_question.gameObject);
			_question = null;
			_paid = null;
		}

		void OpenQuestion(JobStep step)
		{
			var question = step.Question;
			if (step.Kind == StepKind.Change) GiveChange(question);
			else if (step.InApp) InProgram(question);
			else Talk(question);
		}

		void Answers(Transform card, WorkQuestion question, float left, float top, float width)
		{
			for (var i = 0; i < question.Options.Length; i++)
			{
				var option = i;
				UiKit.Raw(_kit.Button(card, "", left, top + i * 72f, width, 64, UiKit.Look.Quiet, () => Job.Answer(option), 25), question.Options[i]).name = "Answer " + i;
			}
		}

		/// <summary>Low, so the guest who speaks stays in sight.</summary>
		void Talk(WorkQuestion question)
		{
			var height = 134f + question.Options.Length * 72f;
			_question = Anchor(_kit.Card("Question", _safe, 0, 0, 940, height, UiKit.Colours.Cream), new Vector2(0.5f, 0f), new Vector2(0f, 24f));
			_kit.Raw(_question, question.Title, 30, 12, 880, 38, 25, UiKit.Colours.Brand, TextAnchor.MiddleLeft, true, false);
			_kit.Raw(_question, question.Text, 30, 50, 880, 64, 26, UiKit.Colours.Ink, TextAnchor.MiddleLeft);
			Answers(_question, question, 24, 122, 892);
		}

		/// <summary>A page of the program on the screen at the desk.</summary>
		void InProgram(WorkQuestion question)
		{
			const float width = 940f, edge = 22f, inner = width - edge * 2f;
			var height = edge * 2f + 226f + question.Options.Length * 72f;
			_question = Centre(HandDevice.Shell(_kit, "Question", _safe, width, height, 1.6f, 4f), 0f, -20f, width, height);
			_kit.Crm(true, () =>
			{
				var page = _kit.Card("QuestionPage", _question, edge, edge, inner, height - edge * 2f, CrmLook.Back, 0.8f);
				CrmLook.Header(_kit, page, inner, 24, question.Title, _kit.Program().Name, null, 24);
				_kit.Raw(page, question.Text, 24, 106, inner - 48, 96, 24, UiKit.Colours.Ink, TextAnchor.MiddleLeft);
				Answers(page, question, 20, 212, inner - 40);
			});
		}

		void GiveChange(WorkQuestion question)
		{
			_question = Centre(_kit.Card("Question", _safe, 0, 0, 820, 440, UiKit.Colours.Cream), 0f, -60f, 820f, 440f);
			_kit.Raw(_question, question.Title, 36, 16, 748, 40, 28, UiKit.Colours.Brand, TextAnchor.MiddleLeft, true, false);
			_kit.Raw(_question, question.Text, 36, 56, 748, 60, 25, UiKit.Colours.Ink, TextAnchor.MiddleLeft);
			_paid = _kit.Raw(_question, "", 36, 118, 748, 52, 34, UiKit.Colours.Ink, TextAnchor.MiddleLeft, true, false);
			for (var i = 0; i < HotelJob.Notes.Length; i++)
			{
				var note = HotelJob.Notes[i];
				_kit.Button(_question, UiKit.Money(note), 36 + i % 3 * 252, 178 + i / 3 * 78, 244, 68, note > 10 ? UiKit.Look.Quiet : UiKit.Look.Accent, () => Job.Pay(note), 28).name = "Money " + note;
			}
			_kit.Button(_question, "Start again", 36, 346, 300, 68, UiKit.Look.Quiet, () => Job.Pay(0), 26).name = "NoMoney";
			_kit.Button(_question, "Give the change", 350, 346, 434, 68, UiKit.Look.Primary, () => Job.GiveChange(), 27).name = "GiveChange";
		}

		void OpenPause()
		{
			_question = Centre(_kit.Card("Question", _safe, 0, 0, 760, 340, UiKit.Colours.Cream), 0f, -20f, 760f, 340f);
			_kit.Text(_question, "Take a break?", 36, 20, 688, 48, 34, UiKit.Colours.Brand, TextAnchor.MiddleLeft, true, false);
			_kit.Text(_question, "The hotel goes on. What you have done so far stays.", 36, 72, 688, 62, 24, UiKit.Colours.Ink);
			_kit.Button(_question, "Keep working", 36, 150, 688, 72, UiKit.Look.Primary, () => Play.Paused = false, 28).name = "KeepWorking";
			_kit.Button(_question, EndText, 36, 236, 688, 72, UiKit.Look.Quiet, _game.FinishWork, 28).name = "EndFromPause";
		}

		// ---- Words ----

		void Tell(string text, bool good)
		{
			if (string.IsNullOrEmpty(text)) return;
			_word.text = text;
			_word.color = good ? UiKit.Colours.Cream : UiKit.Colours.Amber;
			_wordBorn = Time.unscaledTime;
		}

		string Prompt()
		{
			var step = Job.Step;
			if (step == null) return null;
			if (Job.Running) return step.Kind == StepKind.Wait ? null : Say.It("Stop in the green part");
			if (Play.Focus == null || step.Kind == StepKind.Watch) return null;
			return step.Kind == StepKind.Hold ? Say.It("Hold: {0}", step.Text) : step.Text;
		}

		public static string Name(Place place)
		{
			switch (place)
			{
				case Place.Guest: return "Guest";
				case Place.Computer: return "Computer";
				case Place.Terminal: return "Payment";
				case Place.Keys: return "Keys";
				case Place.Phone: return "Telephone";
				case Place.Linen: return "Linen cart";
				case Place.Bed: return "Bed";
				case Place.Bath: return "Bathroom";
				case Place.Wardrobe: return "Wardrobe";
				case Place.Floor: return "Floor";
				case Place.Radiator: return "Radiator";
				case Place.Shower: return "Shower";
				case Place.Door: return "Door";
				case Place.Tools: return "Tools";
				case Place.Fridge: return "Fridge";
				case Place.Table: return "Table";
				case Place.Stove: return "Stove";
				case Place.Coffee: return "Coffee";
				case Place.Buffet: return "Buffet";
				default: return "Laptop";
			}
		}

		// ---- Every frame ----

		public void Update()
		{
			if (!Play.Playing) return;
			var (job, step) = (Job, Job.Step);
			if (_doors != null && _doors.activeSelf != !_game.Hotel.State.Open) _doors.SetActive(!_game.Hotel.State.Open);

			// The card follows the job, never the other way round.
			var asked = job.Asking && !Play.OnDevice ? step : null;
			if (Play.Paused != _wasPaused || asked != _asked)
			{
				(_wasPaused, _asked) = (Play.Paused, asked);
				CloseQuestion();
				if (Play.Paused) OpenPause();
				else if (asked != null) OpenQuestion(asked);
				if (_question != null && EngineInput.Default.Scheme == InputScheme.Gamepad) UiBuilder.Select(_question.gameObject);
			}
			if (_paid != null) UiBuilder.SetText(_paid, Say.It("In your hand: {0}", UiKit.Money(job.Paid)));

			var free = _question == null && !Play.OnDevice;
			var thought = free ? Play.Thought : null;
			_thoughtCard.gameObject.SetActive(thought != null);
			if (thought != null)
			{
				UiBuilder.SetText(_thoughtTitle, thought.Value.Title);
				UiBuilder.SetText(_thought, thought.Value.Text);
			}
			var note = Play.OnDevice || step == null ? "" : job.Note ?? "";
			_noteCard.gameObject.SetActive(note != "");
			UiBuilder.SetText(_note, note);

			var prompt = free ? Prompt() : null;
			_promptCard.gameObject.SetActive(prompt != null);
			if (prompt != null) UiBuilder.SetText(_prompt, (EngineInput.Default.Scheme == InputScheme.KeyboardMouse ? "[E]  " : "") + prompt);

			var bar = free && step != null && (job.Running || step.Kind == StepKind.Hold && job.Progress > 0);
			_needleBar.gameObject.SetActive(bar);
			_time.gameObject.SetActive(bar && step.RealSeconds > 0);
			if (bar)
			{
				var fills = step.Kind == StepKind.Hold || step.Kind == StepKind.Wait;
				var width = _needleBar.sizeDelta.x;
				_green.anchoredPosition = new Vector2(fills ? 0f : (float)step.From * width, -6f);
				_green.sizeDelta = new Vector2((float)(fills ? job.Progress : step.To - step.From) * width, 32f);
				_needle.gameObject.SetActive(!fills);
				_needle.anchoredPosition = new Vector2((float)job.Progress * width - 5f, 6f);
				UiBuilder.SetText(_time, UiKit.Stopwatch(job.Progress * step.RealSeconds, step.RealSeconds >= 100));
			}

			var age = Time.unscaledTime - _wordBorn;
			_word.gameObject.SetActive(!Play.OnDevice && age < WordSeconds);
			var ink = _word.color;
			ink.a = Mathf.Clamp01((WordSeconds - age) / 0.4f);
			_word.color = ink;
			ShowMarker(free && !job.Running && Play.Focus == null && Play.Guided ? Play.Target : null);
		}

		/// <summary>Points at the next place, also when it is behind the player, and at the stairs when it is on the other floor.</summary>
		void ShowMarker(WorkPlace? target)
		{
			_marker.gameObject.SetActive(target != null);
			if (target == null) return;
			var place = target.Value;
			if (place.FloorOf == Play.Floor)
			{
				UiBuilder.SetText(_markerName, Say.It(Name(place.Id)));
				_marker.anchoredPosition = OnScreen(place.At + Vector3.up * 0.28f);
				return;
			}
			UiBuilder.SetText(_markerName, Say.It("Stairs to floor {0}", place.FloorOf + 1));
			_marker.anchoredPosition = OnScreen(Play.Floor == 0 ? new Vector3(HotelPlan.StairX, 1.1f, HotelPlan.StairLow) : new Vector3(HotelPlan.StairX, HotelPlan.FloorHeight + 1f, HotelPlan.StairHigh));
		}

		Vector2 OnScreen(Vector3 world)
		{
			var view = Play.Lens.WorldToViewportPoint(world);
			var at = new Vector2(view.x - 0.5f, view.y - 0.5f);
			if (view.z < 0f) at = -at;
			// Behind the player or outside of the picture: at the edge, on the side to turn to.
			var over = Mathf.Max(Mathf.Abs(at.x) / 0.42f, Mathf.Abs(at.y) / 0.3f);
			if (view.z < 0f && over < 1f) at = new Vector2(Mathf.Sign(at.x) * 0.42f, at.y);
			else if (over > 1f) at /= over;
			var size = _root.rect.size;
			return new Vector2(at.x * size.x, at.y * size.y);
		}
	}
}
