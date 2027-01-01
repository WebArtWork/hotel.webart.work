# A hotel from VRoom

The hotel can be built like a project of [VRoom](https://github.com/IT-Kamianets/VRoom), both floors from one link. In the simulator: `Interior`, `VRoom`, `Design the hotel in VRoom`, paste the link or id of a project shared by link.

## What is read

A VRoom project keeps up to two floors: outside walls, inner walls, doors, windows, finishes and furniture. Both are read. Its roof and its stair are not drawn: the stair of the hotel stays at the back right. A project with one floor draws the first floor, and the second keeps the usual walls.

## What a project needs

- At most 18 by 11.5 metres (the street side is the 18 metre one).
- A closed outside wall. On the first floor, a front door in it (the widest door counts); it is turned to the street.
- Bedrooms: rooms closed by walls, each with a door and a bed. Three on the first floor, seven on the second. Numbers go to the back rooms first, from left to right, then to the front rooms.
- The stairs go in the back right corner, which stays free (4.5 metres wide, 4.5 deep): the stair of the hotel stands there.

## Furniture that the team uses

A piece is recognised by a tag of the catalog, `hotel:<word>`, and without tags by its name.

| Tag | Name has | Used for |
| --- | --- | --- |
| `hotel:bed` | bed, ліжко | makes a room a bedroom, changing linen |
| `hotel:wardrobe` | wardrobe, шафа | the room |
| `hotel:bath`, `hotel:shower` | bath, toilet, shower, ванна, душ | cleaning |
| `hotel:radiator` | radiator, радіатор | repairs |
| `hotel:desk` | reception, рецепція | guests in front, the desk team behind |
| `hotel:stove`, `hotel:fridge`, `hotel:buffet` | stove, fridge, buffet, плита | the cook |
| `hotel:table` | table, стіл | breakfast |
| `hotel:office` | desk, office | the manager |
| `hotel:keys`, `hotel:linen`, `hotel:tools` | tags only | keys, clean linen, tools |

What a design does not have stays at the usual place, moved to the nearest free floor. A design only changes the look: room kinds, prices and reviews stay.

## For developers of VRoom and Assetra

The catalog has no `hotel:*` tags yet, so names decide today. Adding the tags to hotel furniture, and furniture for a reception desk, a buffet, a linen cart and a tool cupboard, makes a design work without guessing.
