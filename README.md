# Hotel Business Simulator

Run your own small hotel: furnish the rooms, hire a team, sell nights and keep the guests happy. The hotel never closes, and it goes on while the simulator is closed: when you open it again, all the time that passed is calculated.

Website: [hotel.webart.work](https://hotel.webart.work). For one person, on Windows and Android. Built with Unity 6000.7 on the [IT Kamianets 3D Engine](https://3d.itkamianets.com), from the [business simulator starter](https://github.com/IT-Kamianets/3d-constructor-business).

The first simulator of this family: [Coffee Shop Business Simulator](https://github.com/WebArtWork/coffee-shop.webart.work).

## How it works

1. Furnish the first rooms: `Tablet`, `Rooms`. The bar below has `Work`, `Team`, `CRM`, `Interior`, `Tablet` and `Settings`. The building has ten on two floors: standard, comfort and family.
2. Choose a plan of [Hotel Upwork](https://hotelup.work): `CRM`. `Start` is free and has the calendar and requests from your website. `Pro` adds booking platforms, cleaning, messages and payments, `Enterprise` prices that follow the demand.
3. Open the hotel: the button on the screen, or `CRM`, `Hotel`. It goes on by itself, also while the simulator is closed. You do everything yourself at first, but only for five hours a day: then you are tired, guests wait and rooms stay dirty.
4. Hire people from [EduDB](https://edudb.webart.work/business/hotel): `Team`. Receptionists, housekeepers, cooks, a booking manager, a maintenance worker, a guide, an accountant and a marketing specialist, in three shifts.
5. Design the hotel in [VRoom](https://github.com/IT-Kamianets/VRoom), one project for each floor: `Interior`, `VRoom`, paste the link of a project. [VROOM.md](VROOM.md) says what a project needs. `Interior` also has the style of the rooms, the place of the hotel and equipment such as a generator or a washing machine.
6. Work yourself: `Work`, choose a role. In first person you meet guests, clean rooms, make breakfast, answer requests, repair what breaks, walk with guests, count the money or write a post. The owner does all of it. The team goes on with the rest.

A day in the hotel goes from 7:00 to 7:00 and takes twelve minutes.

**What makes guests write a good review:** no waiting at the desk, a clean room, breakfast, everything works, a fair price. A good rating brings more guests and lets you ask for more.

**What goes wrong:** without a program bookings are on paper and a room can be sold twice, people do not come, taps leak, and a big team in a small hotel eats the money.

## Not in this version

- The guide, the accountant and the marketing specialist, whom EduDB also lists for a hotel.
- Loans, investors, a second hotel, a restaurant for guests from outside.
- A design of VRoom is only a look: its sizes and furniture do not change the price or the reviews.
- `Hotel AI` and the automations of Hotel Upwork: the plan names them, the simulator only does the prices.

## Where the numbers come from

Money is in hryvnia. Read on 2026-12-31.

| Number | In the simulator | Source |
| --- | --- | --- |
| Plans of the program | 0, 799 and 1,299 a month | [Hotel Upwork](https://hotelup.work) |
| Roles and duties | All nine, the owner included | [EduDB, hotel](https://edudb.webart.work/business/hotel) |
| Wage of a receptionist | About 1,000 for a shift of eight hours, 22 shifts a month | Vacancies on work.ua, about 21,000 to 25,000 a month |
| Cleaning after a stay | 35 minutes | Guides for hotels give 22 to 45 |
| Cleaning for people who stay | 20 minutes | The same guides give 15 to 25 |
| Tourist tax | 43.24 for a guest and a night | 0.5% of the minimum wage of 8,647, the most a community may take from guests from Ukraine |
| Taxes of the sole trader | Groups 2 and 3 of 2026 | `Taxes2026` of [3d-unity-business](https://github.com/IT-Kamianets/3d-unity-business) |

Numbers of the simulator, not statistics: prices of rooms and furniture, rent, demand by month and weekday, the 15% that a platform keeps, how often things break, and what a review changes.

## For developers

Open the folder with Unity **6000.7**, run `Hotel > Build Scene`, press Play. Rules for the code are in [AGENTS.md](AGENTS.md), what comes next in [roadmap.md](roadmap.md).
