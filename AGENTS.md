# Hotel Business Simulator: agent guide

A business simulator for one person by Web Art Work on the **IT Kamianets 3D Engine**, Unity **6000.7**. The player owns a small hotel with ten rooms, hires the roles EduDB lists for it (https://edudb.webart.work/business/hotel), runs it with Hotel Upwork (https://hotelup.work) and designs the floors with VRoom. Time goes on while the game is closed.

It was made from `3d-constructor-business`. Read https://3d.itkamianets.com/packages.md before adding an engine package, and [roadmap.md](roadmap.md) before building something new.

## Where things are

| Folder | What |
| --- | --- |
| `Assets/Scripts/GameInfo.cs` | Name, version, ids and addresses |
| `Assets/Scripts/Business/` | The rules, plain C# without Unity. `Catalog` has every number that is not a law, `HotelState` is the save, `Hotel` moves it: `Bookings.cs` who comes and what they say, `Work.cs` desk, cleaning and repairs, `Hands.cs` what the user does with their own hands, `Team.cs` hiring, the week and the plan of the program, `Property.cs` the place, the style, the equipment and power cuts |
| `Assets/Scripts/Software/` | The real products: Hotel Upwork, EduDB, VRoom, one folder each with its logo. `SoftwareLibrary` is the list |
| `Assets/Scripts/Game/` | `HotelGame`, the root: real time, save, decisions. `HotelPlan` has the places and ways of the building, `HotelBuilding` shows rooms and floors, `PeopleView` guests and team, `HotelDesigns` and `FloorPlan` floors from VRoom ([VROOM.md](VROOM.md)) |
| `Assets/Scripts/Play/` | Working in a role in first person: `HotelJob` the tasks and questions of every role, `WorkPlaces` where they are done, `RolePlay` the body and the eyes, `AutoWorker` does the work in tests |
| `Assets/Scripts/Screens/` | The bar with its panels (`GameScreens.Panels.cs`) and the tablet with its apps, on `3d-unity-simui` |
| `Assets/Scripts/Texts/` | Sentences for ids, and the Ukrainian texts. The English text in the code is the key |
| `Assets/Scripts/Editor/` | `HotelSceneBuilder` builds the scene, `ReleaseBuilder` the players |
| `Assets/Generated/`, `Assets/Scenes/` | Made by `HotelSceneBuilder`. Never edit by hand |
| `Assets/Tests/` | `EditMode`: the rules. `PlayMode`: the real scene through its real buttons. `HOTEL_SHOTS=<folder>` makes it save pictures of every screen |
| `docs/` | The website, GitHub Pages from `master`: Ukrainian in `docs/index.html` (the default), English in `docs/en/index.html`. Change both languages together. Its pictures come from the test `Website_Pictures` |

## Rules

- **Time away equals time watched.** The rules are deterministic: what looks random comes from the seed, a number and a kind (`Luck`). Kinds 100 to 139 belong to `Bookings.cs`, 140 to 159 to `Work.cs`, 160 to 179 to `Hands.cs`, 180 to 199 to `Property.cs`, 200 and up to views. A test compares both ways.
- **The names of public fields are the names in the save**, and ids of roles, rooms, plans, channels and reasons are in it too. After the first release never rename one and never change the numbers of `Hotel.Clock`.
- A day goes from 7:00 to 7:00, so one night of a guest lies in one day. After midnight the date on the wall is already the next one (`DateNow`).
- **A booking holds its room** (`Holds`) from the request to the departure. Ask `IsFree`, `HolderOf` and `GuestIn`, never look at `Room` alone: only on paper, without a program, a room is sold twice.
- **The owner has five hours a day** for the desk and the rooms (`OwnerHours`). Without this limit nobody needs a team. The owner alone still earns something, so a player can always recover. Tests check both, and that every plan is worth its price.
- The rules ask for a `Parts` of a plan, never for the name of a product. Name, words, plans and prices of Hotel Upwork follow its public site: change them only when the site changes.
- Views only show. They may lag or skip people, but never decide a stay.
- Never put a call with an effect into the arguments of `listener?.Something(...)`: nobody listens while the game is closed.
- **A device shows the business, never how to work.** A button of the game never stands on the screen of the tablet: `AddPutAway` stands next to it.
- What the player should do next stands under the clock, never in a corner.
- The tablet has three programs of their own: Hotel Upwork, EduDB and VRoom, each with its colours and its logo at the bottom of the rail. Only the owner has all of them.
- EduDB is the first tab of `Team` and the only place where people are hired.
- The bar is the one of the Coffee Shop: Work, Team, CRM, Interior, Tablet, Settings. A page is written once and stands on the tablet and in a panel; a button on it uses `Go`.
- Opening and closing belongs to Hotel Upwork (CRM and the overview of the tablet), never to the bar.
- **Whoever works in a role is an extra pair of hands.** The team and the owner go on by the rules. What is in the hands (`TakeGuest`, `TakeDirtyRoom`, ...) is skipped by the rules, is not saved, and goes back with `HandsOff`.
- Owner and booking manager have a tablet, the other roles a phone (`RoleDevices`).
- A new task needs its place in `WorkPlaces`, both languages, and passes `RoleTests`, which walks to every place on foot and checks that the guest is really seen.
- **A design of VRoom** is one project with both floors ([VROOM.md](VROOM.md)). Where `HotelPlan.Designs` has a plan, rooms, spots and ways come from it; ask `HotelPlan`, never the numbers of the usual building. What a design lacks goes to free floor, and a design that does not do keeps the usual walls.
- What another simulator would need too goes into a package, without words, prices or places of the hotel. Packages are pinned to tags in `Packages/manifest.json`; a change to one is a pull request in its own repository.
- Read input only through `3d-unity-input`.
- **It is a simulator, not a game** (owner, 2026-12-31). No text that people see says game, play or player, in Ukrainian гра, грати, гравець: say simulator, begin, work, user (симулятор, почати, працювати, користувач). Names in the code stay.
- Two languages in the same change. Texts with values use `Say.It("Room {0}", number)`, never `+`. Texts are short and plain, without em dashes. Tests fail when a text is missing or cut.
- Money is in hryvnia, days are dates.
- Never commit a keystore, a key or a token.

## Release

1. The version in `GameInfo.cs`, `installer/Installer.iss`, `docs/index.html` and `docs/en/index.html` (twice in each).
2. `Hotel > Build Scene`, then the tests of both modes.
3. `Hotel > Build Windows Player`, then the installer with Inno Setup 6. `Hotel > Build Android APK`. One after the other, never at the same time.
4. Merge through a pull request, then, when the owner asks, a GitHub release `v<version>` with `Hotel-Business-Simulator-Setup.exe`, the zip and the APK. The game updates itself from the file that ends with `-Setup.exe`.
5. With the first release the website gets its download buttons, at the top and in the section `download`, as on the site of the coffee shop. They link to the files: `https://github.com/WebArtWork/hotel.webart.work/releases/latest/download/<file name>`, so the names of the files never change; the zip has the version in its name and is linked on the page of the release. The same change replaces the heading "The first release is on its way" and the line about files that will appear, in both languages.
