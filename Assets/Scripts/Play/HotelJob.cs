using System;
using System.Collections.Generic;
using ITKamianets.Engine.Language;
using ITKamianets.Engine.Service;
using ITKamianets.Engine.SimUi;
using ITKamianets.Engine.Work;

namespace WebArtWork.Hotel
{
	/// <summary>What the player holds.</summary>
	public enum Item { None, Key, Linen, Cloth, Vacuum, Pan, Dish, Tools, Phone }

	public sealed class JobStep : WorkStep<Place>
	{
		public Item Hand;
		/// <summary>The question stands on the screen of a program, not in a talk.</summary>
		public bool InApp;
	}

	/// <summary>
	/// The work of the hotel as steps, without the scene. A role is a list of tasks in the order of their importance; the owner has all
	/// of them. What a finished task brings is decided in <c>Business/Hands.cs</c>.
	/// </summary>
	public sealed class HotelJob : WorkRun<JobStep, Place>
	{
		const double Pace = 10;
		/// <summary>Estimates of how long a person needs, in real seconds, and the good range.</summary>
		static readonly WorkTime Card = WorkTime.Of(12, 4), Strip = WorkTime.Of(90, 30), MakeBed = new WorkTime(150, 200, 270, 45), Bathroom = WorkTime.Of(480, 110), Vacuum = WorkTime.Of(240, 70), Smooth = WorkTime.Of(60, 25),
			Mix = WorkTime.Of(90, 30), Fry = new WorkTime(240, 360, 540, 70), Coffee = new WorkTime(200, 300, 420, 60), Fix = new WorkTime(25, 40, 60, Pace), Clean = WorkTime.Of(120, 40), Look = WorkTime.Of(40, 16);

		public static readonly int[] Notes = { 500, 200, 100, 50, 20, 10 };

		readonly Hotel _hotel;
		readonly IHotelListener _listener;
		readonly Func<bool>[] _tasks;
		Request _request;
		Review _review;
		Room _room;
		int _last;

		public string RoleId { get; }
		public Func<long, bool> IsAtDesk = _ => true;
		/// <summary>What came out of a task, in the language of the player, and whether it is good.</summary>
		public event Action<string, bool> Result;
		public readonly List<Skill> Mastered = new List<Skill>();

		public HotelJob(Hotel hotel, IHotelListener listener, string roleId, int seed) : base(seed)
		{
			(_hotel, _listener, RoleId) = (hotel, listener, roleId);
			switch (roleId)
			{
				case RoleIds.Receptionist: _tasks = new Func<bool>[] { Desk, Call }; break;
				case RoleIds.Housekeeper: _tasks = new Func<bool>[] { CleanRoom, TidyRoom }; break;
				case RoleIds.Cook: _tasks = new Func<bool>[] { Breakfast }; break;
				case RoleIds.Manager: _tasks = new Func<bool>[] { FromWebsite, AnswerReview }; break;
				case RoleIds.Maintenance: _tasks = new Func<bool>[] { Repair, CheckRoom }; break;
				case RoleIds.Guide: _tasks = new Func<bool>[] { Walk }; break;
				case RoleIds.Accountant: _tasks = new Func<bool>[] { Books }; break;
				case RoleIds.Marketing: _tasks = new Func<bool>[] { Post }; break;
				default: _tasks = new Func<bool>[] { Desk, Repair, CleanRoom, AnswerReview, Breakfast, FromWebsite, Call, CheckRoom, TidyRoom, Walk, Books, Post }; break;
			}
		}

		protected override string Translate(string english) => Say.It(english);
		protected override string Money(int amount) => UiKit.Money(amount);
		protected override Help HelpWith(Skill skill) => skill.HelpAfter(_hotel.Learned(skill));

		/// <summary>The guest went, or the hotel began again.</summary>
		protected override bool Lost => (Skill == Skills.CheckIn || Skill == Skills.CheckOut) && _hotel.MyGuest == null || Skill == Skills.Tidy && _hotel.GuestIn(_room.Number) != null || (Skill == Skills.Repair && _room.Broken == null);

		public override void Update(double seconds)
		{
			// The next guest is greeted also while the player is on the phone: they wait without getting angry.
			if (_hotel.State.Open && (RoleId == RoleIds.Receptionist || RoleId == RoleIds.Owner)) _hotel.TakeGuest();
			base.Update(seconds);
		}

		protected override void Plan()
		{
			_hotel.LeaveRoom();
			_hotel.LeaveRepair();
			_room = null;
			if (_hotel.State.Rooms.Count == 0)
			{
				Waiting = Say.It("There is no furnished room yet. Take the tablet and furnish the first one.");
				return;
			}
			if (!_hotel.State.Open)
			{
				Waiting = Say.It("The hotel is closed. Open it, and the work begins.");
				return;
			}
			Waiting = "";
			// The owner does not do the same thing twice while something else waits, but a guest and a repair always come first.
			var always = RoleId == RoleIds.Owner ? 2 : _tasks.Length;
			for (var i = 0; i < always; i++)
				if (_tasks[i]()) return;
			for (var i = 1; i <= _tasks.Length - always; i++)
			{
				var index = always + (_last + i) % (_tasks.Length - always);
				if (!_tasks[index]()) continue;
				_last = index - always;
				return;
			}
			Waiting = Say.It(Nothing);
		}

		string Nothing
		{
			get
			{
				switch (RoleId)
				{
					case RoleIds.Receptionist: return "Nobody is at the desk, and the phone is quiet. The next guests are on their way.";
					case RoleIds.Housekeeper: return "All rooms are clean. When somebody leaves, there is work again.";
					case RoleIds.Cook: return "Breakfast for tomorrow is ready. It is served in the morning.";
					case RoleIds.Manager: return "All requests of today are answered, and nobody complains.";
					case RoleIds.Maintenance: return "Everything works, and all free rooms are checked.";
					case RoleIds.Guide: return "Today's walk is over. Tomorrow other guests want to see the town.";
					case RoleIds.Accountant: return "The money of today is counted and the bills are paid.";
					case RoleIds.Marketing: return "Today's post is out. Write the next one tomorrow.";
					default: return "Everything is done. Take the tablet, or have a look around your hotel.";
				}
			}
		}

		JobStep Do(StepKind kind, Place place, int index, string text, string tip, Item hand = Item.None, WorkTime? time = null)
		{
			var step = time is WorkTime long_ ? Add(kind, place, Say.It(text), long_) : Add(kind, place, Say.It(text));
			(step.Index, step.Tip, step.Hand) = (index, Say.It(tip), hand);
			return step;
		}

		/// <summary>The first option is the right one.</summary>
		JobStep Question(Place place, int index, string text, string tip, bool app, string title, string question, string why, params string[] rightFirst)
		{
			var step = Ask(place, Say.It(text), title, question, why, rightFirst);
			(step.Index, step.Tip, step.InApp) = (index, Say.It(tip), app);
			return step;
		}

		static string[] Translated(params string[] english) => Array.ConvertAll(english, text => Say.It(text));

		// ---- The desk ----

		bool Desk()
		{
			var guest = _hotel.TakeGuest();
			if (guest == null) return false;
			var name = Say.It(guest.Name);
			var id = guest.Id;
			var come = Watch(Place.Guest, Say.It("A guest comes to the desk"), () => IsAtDesk(id));
			come.Tip = Say.It("Look at the guest: a greeting comes first.");
			if (guest.Stage == Stage.Leaving) return Goodbye(guest, name);
			Skill = Skills.CheckIn;
			Question(Place.Guest, 0, "Greet the guest", "Say good day and ask for the name: with it you find the booking.", false, name, Say.It("Good day! We have booked a room."), Say.It("A guest is greeted first, and the name finds the booking"),
				Translated("Welcome! What is your name, please?", "Wait over there, I am busy.", "We are full, try another hotel."));
			var right = BookingLine(guest.Name, guest.Nights, guest.Room);
			var others = new List<string> { right };
			foreach (var other in _hotel.State.Bookings)
				if (others.Count < 3 && other.Id != id && other.Name != guest.Name && other.Stage == Stage.Booked) others.Add(BookingLine(other.Name, other.Nights, other.Room));
			for (var i = 0; others.Count < 3; i++)
				if (Catalog.GuestNames[(int)((id + i * 5) % Catalog.GuestNames.Length)] is string spare && spare != guest.Name) others.Add(BookingLine(spare, 1 + i % 3, guest.Room));
			Question(Place.Computer, 0, "Find the booking in the program", "The name of the guest is over the desk. Look for the same one.", true, Say.It("Arrivals"), Say.It("The guest is called {0}", name), Say.It("The guest is called {0}", name), others.ToArray());
			if (Random.Next(5) < 2 && guest.Price < 50000)
			{
				var given = (int)(Math.Floor(guest.Price / 1000) + 1) * 1000;
				var cash = Add(StepKind.Change, Place.Terminal, Say.It("Take the money and give the change"));
				cash.Tip = Say.It("Count from what the guest gave down to the price.");
				cash.Change = given - (int)guest.Price;
				cash.Question = new WorkQuestion { Title = name, Text = Say.It("The stay costs {0}. The guest gives {1}.", UiKit.Money(guest.Price), UiKit.Money(given)) };
			}
			else Do(StepKind.Wait, Place.Terminal, 0, "Take the payment by card", "The sum is already on the terminal: the guest holds the card to it.", Item.None, Card);
			KeyOf(guest.Room, "Take the key of the room", "The number of the room is in the booking: {0}.");
			Do(StepKind.Do, Place.Guest, 0, "Give the key to the guest", "Say where the room is and when breakfast begins.", Item.Key);
			return true;
		}

		static string BookingLine(string name, int nights, int room) => Say.It("{0}, nights: {1}, room {2}", Say.It(name), nights, room);

		void KeyOf(int room, string text, string tip)
		{
			var keys = new List<string> { room.ToString() };
			for (var i = 0; keys.Count < 4; i++)
			{
				var other = Catalog.Rooms[(room + i * 3) % Catalog.Rooms.Count].Number.ToString();
				if (!keys.Contains(other)) keys.Add(other);
			}
			var step = Ask(Place.Keys, Say.It(text), Say.It("The board with keys"), Say.It("Which key do you take?"), Say.It("The guest has room {0}", room), keys.ToArray());
			step.Tip = Say.It(tip, room);
		}

		static readonly (string Question, string Right, string Wrong, string Worse)[] Farewells =
		{
			("May I leave my bag here until the evening?", "Of course, we will look after it.", "No, take it with you.", "Put it in the street, please."),
			("Could you call a taxi for me?", "Of course. Where are you going?", "I have no time for that.", "Taxis do not come here."),
			("The room was a bit cold last night.", "I am sorry. We will check the heating today.", "Nobody else has said that.", "You should have slept in a coat."),
			("Thank you, we liked it here!", "Thank you! We hope to see you again.", "Good. Next, please.", "Then write that we have five stars."),
		};

		bool Goodbye(Booking guest, string name)
		{
			Skill = Skills.CheckOut;
			Do(StepKind.Do, Place.Guest, 0, "Take the key back", "Ask how they slept while you take the key.");
			var (question, right, wrong, worse) = Pick(Farewells);
			Question(Place.Guest, 0, "Answer the guest", "The last minute at the desk is what guests remember.", false, name, Say.It(question), Say.It("Guests remember the last minute at the desk"), Translated(right, wrong, worse));
			Do(StepKind.Do, Place.Computer, 0, "Check the guest out in the program", "The housekeeper sees at once that the room has to be cleaned.");
			Do(StepKind.Do, Place.Keys, 0, "Hang the key on the board", "A key in the wrong place costs the next guest ten minutes.", Item.Key);
			return true;
		}

		// ---- Requests ----

		bool Call() => Asked(ChannelIds.Phone, Place.Phone, Place.Computer, Skills.Call, "Answer the phone", "Say the name of the hotel and your own name.");
		bool FromWebsite() => Asked(ChannelIds.Website, Place.Office, Place.Office, Skills.Request, "Open the request from the website", "Whoever answers first gets the booking.");

		bool Asked(string channel, Place talk, Place program, Skill skill, string begin, string tip)
		{
			var request = _request = _hotel.NextRequest(channel);
			if (request == null) return false;
			Skill = skill;
			var app = talk == Place.Office;
			var name = Say.It(request.Name);
			Do(StepKind.Do, talk, 0, begin, tip);
			var wish = Say.It("A room for {0} people from {1}, nights: {2}", request.People, _hotel.Written(request.From), request.Nights);
			Note = wish;
			var none = Say.It("No room is free on these dates");
			var options = new List<string> { request.Room == 0 ? none : RoomLine(request.Room) };
			foreach (var place in Catalog.Rooms)
			{
				if (options.Count >= 3) break;
				if (_hotel.RoomOf(place.Number) != null && place.Number != request.Room && (!_hotel.IsFree(place.Number, request.From, request.Nights) || Catalog.KindOf(place.Number).People < request.People)) options.Add(RoomLine(place.Number));
			}
			if (request.Room != 0) options.Add(none);
			var free = Say.It(request.Room == 0 ? "The calendar is full on these dates" : "Look at the calendar: this room is free and big enough", request.Room);
			Question(program, 0, "Look for a free room in the calendar", "The room has to be free on all nights and big enough.", true, Say.It("Calendar"), wish + "\n" + Calendar(request), free, options.ToArray());
			if (request.Room == 0)
			{
				Question(talk, 0, "Answer the request", "A friendly no is remembered too.", app, name, wish, Say.It("Another date keeps the guest"), Translated("We are full then. May I offer you other dates?", "Full.", "Come anyway, we will find something."));
				return true;
			}
			var total = request.Quote = _hotel.TotalOf(request.Room, request.From, request.Nights);
			var night = Math.Round(total / request.Nights);
			var nights = new List<string>();
			for (var i = 0; i < request.Nights; i++) nights.Add(UiKit.Money(_hotel.PriceOf(request.Room, request.From + i)));
			Question(talk, 0, "Say the price", "Count all nights, not only the first one.", app, name, Say.It("How much is it for all nights? Night by night: {0}.", string.Join(", ", nights)), Say.It("All nights together: {0}", UiKit.Money(total)),
				UiKit.Money(total), UiKit.Money(total + night), UiKit.Money(Math.Max(night / 2, total - night)));
			Question(talk, 0, "Say goodbye and confirm the booking", "Say once more when they can come.", app, name, Say.It("Good, we take it. When can we come?"), Say.It("Rooms are ready from 14:00"), Translated("From 14:00. We are waiting for you!", "At six in the morning.", "When you want, somebody will be there."));
			return true;
		}

		static string RoomLine(int number) => Say.It("Room {0}", number) + ", " + Say.It(Catalog.KindOf(number).Name) + ", " + Say.It("People: {0}", Catalog.KindOf(number).People);

		/// <summary>What the calendar shows for the dates: who is where. It never says what to answer.</summary>
		string Calendar(Request request)
		{
			var busy = "";
			foreach (var room in _hotel.State.Rooms)
				if (!_hotel.IsFree(room.Number, request.From, request.Nights)) busy += (busy == "" ? "" : ", ") + room.Number;
			return busy == "" ? Say.It("Nothing is booked on these dates") : Say.It("Booked on these dates: {0}", busy);
		}

		static readonly (string Right, string Wrong, string Worse)[] Answers =
		{
			("Thank you for writing. We are sorry and have already changed it.", "Other guests liked it.", "Then do not come again."),
			("We are sorry. Please write to us: we want to make it good.", "It was not our fault.", "You are the first who complains."),
		};

		bool AnswerReview()
		{
			var review = _review = _hotel.ReviewToAnswer;
			if (review == null) return false;
			Skill = Skills.Answer;
			var text = Say.It(GameTexts.Review(review.Reason, review.Variant));
			Do(StepKind.Do, Place.Office, 0, "Read the new review", "Read it to the end before you write.");
			var (right, wrong, worse) = Pick(Answers);
			Question(Place.Office, 0, "Write an answer", "Thank them, say sorry and say what changes. Everybody who looks for a hotel reads it.", true, Say.It("Reviews"), (review.Guest == null ? "" : Say.It(review.Guest) + ": ") + text,
				Say.It("An answer is read by everybody who looks for a hotel"), Translated(right, wrong, worse));
			Do(StepKind.Wait, Place.Office, 0, "Send the answer", "One more look for mistakes, then send it.", Item.None, Card);
			return true;
		}

		// ---- Rooms ----

		static readonly (string Question, string Right, string Wrong, string Worse, string Why)[] Found =
		{
			("There is a phone charger under the bed.", "To the reception, with the number of the room", "Leave it for the next guest", "Take it home", "Things of guests are kept at the reception"),
			("There is money on the table, and the guest has left.", "Tell the reception before you touch it", "It is a tip for sure", "Put it in a drawer", "Without a note it is not a tip"),
			("The tap in the bathroom drips.", "Tell the maintenance worker today", "Put a towel under it", "The next guest will say it", "A small fault is repaired before the next guest comes"),
			("The window was open all night.", "Close it and check the heating", "Leave it, fresh air is good", "Turn the heating up", "A warm room is a part of the price"),
		};

		bool CleanRoom()
		{
			_room = _hotel.TakeDirtyRoom();
			if (_room == null) return false;
			Skill = Skills.Clean;
			var number = _room.Number;
			var guest = _hotel.GuestIn(number) != null;
			Note = Say.It("Room {0}", number);
			Do(StepKind.Do, Place.Linen, Catalog.Place(number).Floor, guest ? "Take fresh towels from the cart" : "Take fresh linen from the cart", "The cart stands in the corridor of the same floor.");
			if (guest) Do(StepKind.Do, Place.Door, number, "Knock on the door", "Knock, say who you are and wait.", Item.Linen);
			else Do(StepKind.Hold, Place.Bed, number, "Take the old linen off", "Shake nothing out: dust flies over the whole room.", Item.Linen, Strip);
			Do(StepKind.Timing, Place.Bed, number, "Make the bed", "Smooth and tight at the corners. Too fast leaves folds.", Item.Linen, MakeBed);
			Do(StepKind.Hold, Place.Bath, number, "Clean the bathroom", "From the clean places to the dirty ones, the toilet last.", Item.Cloth, Bathroom);
			if (!guest)
			{
				var (question, right, wrong, worse, why) = Pick(Found);
				Question(Place.Wardrobe, number, "Look into the wardrobe", "Guests forget something in every tenth room.", false, Say.It("You found something"), Say.It(question), Say.It(why), Translated(right, wrong, worse));
			}
			Do(StepKind.Hold, Place.Floor, number, "Vacuum the floor", "From the window to the door, so you do not step on it again.", Item.Vacuum, Vacuum);
			return true;
		}

		bool TidyRoom()
		{
			_room = _hotel.TakeCleanRoom();
			if (_room == null) return false;
			Skill = Skills.Tidy;
			var number = _room.Number;
			Note = Say.It("Room {0}", number);
			Do(StepKind.Do, Place.Linen, Catalog.Place(number).Floor, "Take water, soap and a small chocolate", "Small things on the pillow cost little and are remembered.");
			Do(StepKind.Hold, Place.Bed, number, "Smooth the blanket and put the chocolate there", "The bed is the first thing guests see.", Item.Linen, Smooth);
			Do(StepKind.Do, Place.Bath, number, "Put the soap and towels", "One big and one small towel for everybody.", Item.Linen);
			Do(StepKind.Hold, Place.Wardrobe, number, "Wipe the dust", "Also on top, where nobody looks.", Item.Cloth, Smooth);
			return true;
		}

		// ---- Breakfast ----

		static readonly (string Question, string Right, string Wrong, string Worse, string Why)[] Diets =
		{
			("A guest may not have milk. What do you offer?", "An omelette without milk, and fruit", "Pancakes", "Porridge with butter", "Milk and butter are in pancakes and porridge"),
			("A guest does not eat meat. What do you offer?", "Eggs with vegetables and cheese", "Sausages, but small ones", "Soup with chicken", "Chicken and sausages are meat"),
			("How long may cooked eggs stand on the warm buffet?", "Two hours", "The whole day", "Until somebody eats them", "After two hours warm food is taken away"),
		};

		bool Breakfast()
		{
			if (_hotel.State.Portions >= Hotel.MostPortions) return false;
			Skill = Skills.Breakfast;
			Note = Say.It("Prepared: {0}, guests in the hotel: {1}", _hotel.State.Portions, _hotel.PeopleInRooms);
			Do(StepKind.Do, Place.Fridge, 0, "Take eggs and vegetables out of the fridge", "What was bought first is used first.");
			Do(StepKind.Hold, Place.Table, 0, "Mix the eggs", "Until yolk and white are one colour.", Item.Dish, Mix);
			Do(StepKind.Timing, Place.Stove, 0, "Fry the omelette", "Four to six minutes on a low heat.", Item.Pan, Fry);
			var (question, right, wrong, worse, why) = Pick(Diets);
			Question(Place.Buffet, 0, "Think of every guest", "Ask the reception who does not eat what.", false, Say.It("Breakfast"), Say.It(question), Say.It(why), Translated(right, wrong, worse));
			Do(StepKind.Timing, Place.Coffee, 0, "Brew the coffee", "Three and a half to five minutes for a big pot.", Item.None, Coffee);
			Do(StepKind.Do, Place.Buffet, 0, "Put the dishes on the buffet", "Full plates in front, and a spoon to each.", Item.Dish);
			return true;
		}

		// ---- Repairs ----

		static (Place Place, string First, string Wrong, string Worse, string Why, string Fix, string Tip) HowTo(string broken)
		{
			switch (broken)
			{
				case BreakIds.Tap: return (Place.Bath, "Close the water", "Take the tap off", "Put tape around it", "With open water the room is under water in a minute", "Change the seal of the tap", "Tight, but not too tight: a seal breaks easily.");
				case BreakIds.Heating: return (Place.Radiator, "Check the valve and let the air out", "Pour water on it", "Bring a second blanket", "Air in the radiator is the most common reason", "Let the air out of the radiator", "Close the valve as soon as water comes.");
				case BreakIds.Lock: return (Place.Door, "Open the door and take the cylinder out", "Kick it", "Oil the handle", "The cylinder is what breaks in a lock", "Put the new cylinder in", "The key has to turn easily before you tighten the screw.");
				default: return (Place.Shower, "Close the water and take the shower head off", "Turn the water on fully", "Hit the pipe", "Lime in the shower head is the most common reason", "Clean the shower head and put it back", "Turn by hand first, then a little with the tool.");
			}
		}

		bool Repair()
		{
			_room = _hotel.TakeBrokenRoom();
			if (_room == null) return false;
			Skill = Skills.Repair;
			var number = _room.Number;
			var (place, first, wrong, worse, why, fix, tip) = HowTo(_room.Broken);
			var problem = Say.It("Room {0}: {1}", number, Say.It(GameTexts.Broken(_room.Broken)));
			Note = problem;
			Do(StepKind.Do, Place.Tools, 0, "Take the tools from the cupboard", "The cupboard stands beside the stairs on floor 1.");
			Question(place, number, "Find out what is wrong", "First make it safe, then repair.", false, problem, Say.It("What do you do first?"), Say.It(why), Translated(first, wrong, worse));
			Do(StepKind.Timing, place, number, fix, tip, Item.Tools, Fix);
			Do(StepKind.Hold, place, number, "Clean up after yourself", "The guest sees only that it works.", Item.Cloth, Clean);
			return true;
		}

		bool CheckRoom()
		{
			_room = _hotel.RoomToCheck;
			if (_room == null) return false;
			Skill = Skills.Inspect;
			var number = _room.Number;
			Note = Say.It("Room {0}", number);
			Do(StepKind.Do, Place.Tools, 0, "Take the tools from the cupboard", "The cupboard stands beside the stairs on floor 1.");
			Do(StepKind.Do, Place.Door, number, "Try the lock", "Turn the key twice, listen for a scratch.", Item.Tools);
			Do(StepKind.Hold, Place.Radiator, number, "Check the heating", "Warm at the top and at the bottom: then there is no air in it.", Item.Tools, Look);
			Do(StepKind.Timing, Place.Shower, number, "Tighten the shower", "By hand, and then a little with the tool.", Item.Tools, Fix);
			Do(StepKind.Hold, Place.Bath, number, "Check the tap", "Let the water run, then look under the sink.", Item.Tools, Look);
			return true;
		}

		// ---- Walks, books and posts ----

		static readonly (string Question, string Right, string Wrong, string Worse, string Why)[] Town =
		{
			("What is the most famous sight of the old town?", "The castle on the island over the river", "The new shopping centre", "The bus station", "Guests come for the castle and the old town"),
			("A guest walks slowly. What do you do?", "Make the walk shorter and stop more often", "Walk on and wait at the end", "Send them back to the hotel", "A walk is for everybody who came"),
			("It starts to rain during the walk. What now?", "Show a place under a roof and go on there", "End the walk without a word", "Tell them they should have taken umbrellas", "A good guide always has a plan for rain"),
		};

		bool Walk()
		{
			if (!_hotel.CanWalk) return false;
			Skill = Skills.Walk;
			Do(StepKind.Do, Place.Office, 0, "Choose the route of today", "Short for families, longer for those who like history.");
			Do(StepKind.Do, Place.Keys, 0, "Take the umbrella and the map", "The weather changes, and the guests do not know the way.");
			var (question, right, wrong, worse, why) = Pick(Town);
			Question(Place.Guest, 0, "Answer the guests", "Speak slowly and clearly: not all of them know the language well.", false, Say.It("Walk"), Say.It(question), Say.It(why), Translated(right, wrong, worse));
			Do(StepKind.Do, Place.Guest, 0, "Start the walk", "Count the guests before you go.");
			return true;
		}

		bool Books()
		{
			if (!_hotel.CanKeepBooks) return false;
			Skill = Skills.Books;
			var day = _hotel.State.Days[_hotel.State.Days.Count - 1];
			var (income, costs) = (Math.Round(day.Income), Math.Round(day.Costs));
			Do(StepKind.Do, Place.Office, 0, "Collect the receipts of yesterday", "Every payment has a paper, and a paper that is lost is money that is lost.");
			Question(Place.Office, 0, "Count what is left", "Take the costs away from the income.", true, Say.It("Payments"), Say.It("Yesterday the hotel took {0} and spent {1}. What is left?", UiKit.Money(income), UiKit.Money(costs)), Say.It("Income without costs is what is left"),
				UiKit.Signed(income - costs), UiKit.Signed(income), UiKit.Signed(income - costs / 2 - 100));
			Do(StepKind.Wait, Place.Terminal, 0, "Pay the bills", "Light and water are paid on time, or they are switched off.", Item.None, Card);
			return true;
		}

		static readonly (string Question, string Right, string Wrong, string Worse, string Why)[] Posts =
		{
			("What do you write under a photo of the breakfast?", "What is on the table, when it is served and how to book", "Only a heart", "Come, we need money", "A post says what guests get and how to book"),
			("A room photo is dark. What do you do?", "Take a new one in daylight", "Publish it as it is", "Use a photo of another hotel", "Guests expect the room they saw"),
			("A guest praised you. Can you publish the words?", "Yes, after the guest agrees", "Yes, with their full name and phone", "Change the words to sound better", "Words of a person belong to them"),
		};

		bool Post()
		{
			if (!_hotel.CanPost) return false;
			Skill = Skills.Post;
			Do(StepKind.Do, Place.Office, 0, "Look what guests wrote", "What they praise is what you tell others about.");
			Do(StepKind.Do, Place.Buffet, 0, "Take a photo of the breakfast", "From above, by the window, without the dirty plates.", Item.Phone);
			var (question, right, wrong, worse, why) = Pick(Posts);
			Question(Place.Office, 0, "Write the post", "Short, true and with a way to book.", true, Say.It("Post"), Say.It(question), Say.It(why), Translated(right, wrong, worse));
			Do(StepKind.Wait, Place.Office, 0, "Publish the post", "One more look for mistakes, then publish it.", Item.None, Card);
			return true;
		}

		// ---- The end of a task ----

		protected override bool Finish(double quality, Skill skill, bool shown)
		{
			var good = true;
			string text;
			if (skill == Skills.CheckIn || skill == Skills.CheckOut)
			{
				var guest = _hotel.MyGuest;
				if (guest == null) return false;
				var name = Say.It(guest.Name);
				var price = guest.Price;
				if (!_hotel.FinishGuest(quality, _listener)) return false;
				good = skill == Skills.CheckOut || quality >= Hotel.GoodEnough;
				text = skill == Skills.CheckOut ? Say.It("{0} leaves. The room can be cleaned.", name) : good ? Say.It("{0} has the key. Paid: {1}", name, UiKit.Money(price)) : Say.It("{0} has the key, but is not happy with the reception", name);
			}
			else if (skill == Skills.Call || skill == Skills.Request)
			{
				var full = _request.Room == 0;
				var booking = _hotel.FinishRequest(_request, quality, _listener);
				good = booking != null || full && quality >= Hotel.GoodEnough;
				text = booking != null ? Say.It("New booking: {0}, {1}", Say.It(booking.Name), UiKit.Money(booking.Price)) : Say.It(good ? "We are full, and they thank you for the friendly answer" : "They look for another hotel");
			}
			else if (skill == Skills.Answer)
			{
				good = quality >= Hotel.GoodEnough;
				_hotel.FinishAnswer(_review, quality);
				text = Say.It(good ? "The answer is online. The rating goes up a little." : "The answer made it worse. The rating goes down a little.");
			}
			else if (skill == Skills.Clean || skill == Skills.Tidy)
			{
				var number = _room.Number;
				good = _hotel.FinishRoom(quality, _listener);
				text = !good ? Say.It("Room {0} has to be done again", number) : Say.It(skill == Skills.Clean ? "Room {0} is clean" : "Room {0} is ready for a guest who looks at details", number);
			}
			else if (skill == Skills.Breakfast)
			{
				_hotel.FinishBreakfast(quality);
				good = quality >= Hotel.GoodEnough;
				text = Say.It("Breakfasts for the next morning: {0}", _hotel.State.Portions);
			}
			else if (skill == Skills.Repair)
			{
				var number = _room.Number;
				good = _hotel.FinishRepair(quality, _listener);
				text = good ? Say.It("Room {0} works again. No master is needed: {1} saved", number, UiKit.Money(Catalog.MasterPrice)) : Say.It("Room {0} has to be done again", number);
			}
			else if (skill == Skills.Walk)
			{
				good = _hotel.CanWalk && quality >= Hotel.GoodEnough;
				var money = _hotel.FinishWalk(quality);
				text = good ? Say.It("The walk went well. Guests paid {0}", UiKit.Money(money)) : Say.It("The walk went badly, and nobody paid");
			}
			else if (skill == Skills.Books)
			{
				good = quality >= Hotel.GoodEnough;
				_hotel.FinishBooks(quality);
				text = Say.It(good ? "The books are in order. Today light, water and food cost less." : "The numbers do not add up. Count again.");
			}
			else if (skill == Skills.Post)
			{
				good = quality >= Hotel.GoodEnough;
				_hotel.FinishPost(quality);
				text = Say.It(good ? "The post is out. More people will ask for a room for three days." : "Nobody read the post.");
			}
			else
			{
				good = _hotel.FinishCheck(_room, quality);
				text = good ? Say.It("Room {0} is checked: nothing breaks there for a week", _room.Number)
					: _room.Broken != null ? Say.It("Room {0} broke while you looked at it: it needs a repair", _room.Number)
					: Say.It("Room {0} has to be done again", _room.Number);
			}
			if (_hotel.Learn(skill, quality)) Mastered.Add(skill);
			Result?.Invoke(text, good);
			return true;
		}
	}
}
