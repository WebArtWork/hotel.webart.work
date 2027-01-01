using System;
using System.Collections.Generic;
using ITKamianets.Engine.Character;
using ITKamianets.Engine.CharacterView;
using ITKamianets.Engine.Graybox.EditorTools;
using ITKamianets.Engine.SimUi;
using ITKamianets.Engine.Street.EditorTools;
using ITKamianets.Engine.TopDown;
using UnityEngine;
using UnityEngine.Rendering;

namespace WebArtWork.Hotel.EditorTools
{
	/// <summary>The part of the scene for working in a role: tools, high walls and ceilings, what blocks the way, the player and their hands.</summary>
	public static partial class HotelSceneBuilder
	{
		/// <summary>The walls inside end under the ceiling.</summary>
		const float Tall = H - 0.2f, DoorTop = 2.15f;

		// ---- Things to work with, seen from above too ----

		static void WorkTools(Transform low, Transform high)
		{
			var tools = ShapeKit.Group(low, "WorkTools");
			var metal = CrmTheme.Hex(0xB9BEC4);
			// The side of the desk that the receptionist sees: computer, terminal, phone.
			var computer = WorkPlaces.Of(Place.Computer).At;
			Box(tools, "ScreenFoot", computer.x, 1.09f, computer.z, 0.2f, 0.12f, 0.12f, Ink, 0.02f);
			Box(tools, "Screen", computer.x, 1.16f, computer.z, 0.52f, 0.33f, 0.04f, Ink, 0.015f);
			Box(tools, "ScreenPage", computer.x, 1.185f, computer.z + 0.022f, 0.47f, 0.28f, 0.006f, Linen, 0.002f);
			Box(tools, "ScreenHead", computer.x, 1.425f, computer.z + 0.026f, 0.47f, 0.04f, 0.004f, Gold, 0.001f);
			for (var i = 0; i < 4; i++) Box(tools, "ScreenLine", computer.x - 0.04f + i % 2 * 0.05f, 1.37f - i * 0.05f, computer.z + 0.026f, 0.28f, 0.022f, 0.004f, i % 2 == 0 ? Gold : Green, 0.001f);
			var terminal = WorkPlaces.Of(Place.Terminal).At;
			Box(tools, "Terminal", terminal.x, 1.09f, terminal.z, 0.11f, 0.06f, 0.18f, Ink, 0.015f);
			Box(tools, "TerminalGlass", terminal.x, 1.148f, terminal.z - 0.035f, 0.085f, 0.006f, 0.07f, Water, 0.002f);
			var phone = WorkPlaces.Of(Place.Phone).At;
			Box(tools, "Phone", phone.x, 1.09f, phone.z, 0.2f, 0.06f, 0.2f, Ink, 0.02f);
			Box(tools, "Handset", phone.x - 0.06f, 1.15f, phone.z, 0.055f, 0.05f, 0.22f, CrmTheme.Hex(0x3B3D44), 0.02f);

			// The board with a hook for every room.
			var keys = WorkPlaces.KeysAt;
			Box(tools, "KeyBoard", keys.x, keys.y - 0.27f, keys.z, 1.1f, 0.54f, 0.04f, Walnut, 0.02f);
			for (var i = 0; i < Catalog.Rooms.Count; i++)
			{
				var (x, y) = (keys.x - 0.42f + i % 5 * 0.21f, keys.y + 0.06f - i / 5 * 0.24f);
				Box(tools, "Key", x, y - 0.06f, keys.z - 0.035f, 0.035f, 0.1f, 0.015f, Gold, 0.005f);
				Box(tools, "KeyTag", x, y - 0.13f, keys.z - 0.035f, 0.07f, 0.06f, 0.012f, Catalog.Rooms[i].Floor == 0 ? Green : CrmTheme.Hex(0x7A3F3A), 0.005f);
			}

			var cupboard = WorkPlaces.ToolsAt;
			Box(tools, "ToolCupboard", cupboard.x, 0f, cupboard.z, 0.42f, 0.9f, 0.8f, CrmTheme.Hex(0x5C6672), 0.03f);
			Box(tools, "ToolBox", cupboard.x, 0.9f, cupboard.z, 0.24f, 0.18f, 0.44f, CrmTheme.Hex(0xC9673F), 0.03f);
			Box(tools, "ToolBoxHandle", cupboard.x, 1.08f, cupboard.z, 0.03f, 0.05f, 0.2f, Ink, 0.01f);

			var stove = WorkPlaces.StoveAt;
			Box(tools, "Stove", stove.x, stove.y, stove.z, 0.42f, 0.05f, 0.42f, Ink, 0.015f);
			ShapeKit.Round(tools, "StovePan", stove + Vector3.up * 0.075f, 0.3f, 0.05f, CrmTheme.Hex(0x55585F), 0.5f);
			// What makes a box a machine, on the side where the cook stands.
			var coffee = WorkPlaces.Of(Place.Coffee).At;
			Box(tools, "CoffeeFront", coffee.x, 1.24f, -0.7f, 0.42f, 0.12f, 0.02f, metal, 0.01f);
			ShapeKit.Ball(tools, "CoffeeButton", new Vector3(coffee.x - 0.12f, 1.3f, -0.685f), new Vector3(0.05f, 0.05f, 0.02f), Gold);
			Box(tools, "CoffeeTap", coffee.x, 1.17f, -0.66f, 0.06f, 0.07f, 0.1f, metal, 0.01f);
			ShapeKit.Round(tools, "CoffeePot", new Vector3(coffee.x, 1.05f, -0.66f), 0.13f, 0.13f, Glass, 0.6f);
			Box(tools, "FridgeLine", -8.27f, 1.05f, 0.1f, 0.01f, 0.015f, 0.58f, Ink, 0.002f);
			Box(tools, "FridgeHandle", -8.25f, 1.12f, -0.12f, 0.03f, 0.42f, 0.04f, metal, 0.01f);
			Box(tools, "FridgeHandle", -8.25f, 0.6f, -0.12f, 0.03f, 0.36f, 0.04f, metal, 0.01f);
			// The laptop of the office is open towards the chair.
			var laptop = ShapeKit.Group(tools, "LaptopLid", new Vector3(7.7f, 0.79f, -0.6f));
			laptop.localRotation = Quaternion.Euler(-14f, 0f, 0f);
			Box(laptop, "Lid", 0f, 0f, 0f, 0.42f, 0.29f, 0.015f, Ink, 0.006f);
			Box(laptop, "Page", 0f, 0.015f, 0.009f, 0.39f, 0.26f, 0.003f, Linen, 0.001f);
			Box(laptop, "Head", 0f, 0.24f, 0.011f, 0.39f, 0.03f, 0.003f, Gold, 0.001f);
			for (var i = 0; i < 4; i++) Box(laptop, "PageLine", -0.03f + i % 2 * 0.04f, 0.19f - i * 0.045f, 0.011f, 0.24f, 0.02f, 0.003f, i % 2 == 0 ? Gold : Green, 0.001f);
			Box(tools, "LaptopKeys", 7.7f, 0.79f, -0.42f, 0.36f, 0.006f, 0.14f, CrmTheme.Hex(0x55585F), 0.002f);
			Cart(low);
			Cart(high);
		}

		static void Cart(Transform floor)
		{
			var cart = ShapeKit.Group(floor, "LinenCart", WorkPlaces.CartAt);
			Box(cart, "Frame", 0f, 0.12f, 0f, 0.9f, 0.6f, 0.46f, CrmTheme.Hex(0xB9BEC4), 0.03f);
			foreach (var x in new[] { -0.36f, 0.36f }) ShapeKit.Ball(cart, "Wheel", new Vector3(x, 0.07f, -0.12f), Vector3.one * 0.13f, Ink);
			Box(cart, "Linen", -0.24f, 0.72f, 0f, 0.36f, 0.2f, 0.36f, Linen, 0.05f);
			Box(cart, "Towels", 0.18f, 0.72f, 0f, 0.34f, 0.13f, 0.34f, CrmTheme.Hex(0xE8DCC6), 0.05f);
			Box(cart, "Towels", 0.18f, 0.85f, 0f, 0.32f, 0.08f, 0.3f, Green, 0.03f);
		}

		static readonly List<GameObject> InsideParts = new List<GameObject>();

		/// <summary>The bathroom: seen from above it is open, and whoever works there has walls, a tap and a mirror around.</summary>
		static void BathHigh(Transform set, float half, float deep)
		{
			var metal = CrmTheme.Hex(0xB9BEC4);
			Box(set, "Tap", -half + 1.72f, 0.8f, deep - 1.25f, 0.05f, 0.18f, 0.05f, metal, 0.015f);
			Box(set, "Tap", -half + 1.64f, 0.95f, deep - 1.25f, 0.18f, 0.04f, 0.04f, metal, 0.015f);
			Box(set, "ShowerPipe", -half + 0.5f, 0.9f, deep - 0.07f, 0.04f, 1.05f, 0.04f, metal, 0.015f);
			Box(set, "ShowerTap", -half + 0.5f, 1.05f, deep - 0.09f, 0.22f, 0.07f, 0.07f, metal, 0.02f);
			ShapeKit.Round(set, "ShowerHead", new Vector3(-half + 0.5f, 1.93f, deep - 0.18f), 0.22f, 0.04f, metal, 0.5f);
			var high = ShapeKit.Group(set, "BathHigh");
			Box(high, "Side", -half + 1.88f, Inner, deep - 0.85f, 0.085f, Tall - Inner, 1.7f, Wall, 0.01f);
			Box(high, "Front", -half + 1.35f, Inner, deep - 1.7f, 1.1f, Tall - Inner, 0.085f, Wall, 0.01f);
			Box(high, "Mirror", -half + 1.825f, 1.15f, deep - 1.25f, 0.02f, 0.75f, 0.55f, Glass, 0.01f);
			foreach (var part in high.GetComponentsInChildren<Renderer>()) part.shadowCastingMode = ShadowCastingMode.Off;
			high.gameObject.SetActive(false);
			InsideParts.Add(high.gameObject);
		}

		/// <summary>Under the window side of the wall beside the door.</summary>
		static void Radiator(Transform set, float half)
		{
			for (var i = 0; i < 6; i++) Box(set, "Radiator", -half + 0.13f, 0.15f, -0.9f + i * 0.12f, 0.1f, 0.6f, 0.09f, Linen, 0.02f);
		}

		// ---- What blocks the way ----

		/// <summary>Something to bump into, without a look of its own. <paramref name="y"/> is its lower side.</summary>
		static BoxCollider Solid(Transform parent, float x, float y, float z, float width, float height, float depth)
		{
			var block = new GameObject("Block").AddComponent<BoxCollider>();
			block.transform.SetParent(parent, false);
			block.transform.localPosition = new Vector3(x, y + height / 2f, z);
			block.size = new Vector3(width, height, depth);
			return block;
		}

		/// <summary>The furniture of a room; it goes when an interior from VRoom takes its place.</summary>
		static void RoomBlocks(Transform set, string kind, float half, float deep, float mirror)
		{
			// The set is mirrored for a front room, and a collider must not be.
			var blocks = ShapeKit.Group(set, "Blocks");
			blocks.localScale = new Vector3(mirror, 1f, 1f);
			void Put(float x, float z, float width, float height, float depth) => Solid(blocks, mirror * x, 0f, z, width, height, depth);
			if (kind == KindIds.Family)
			{
				Put(half - 1.1f, 1.15f, 2.1f, 0.6f, 1.66f);
				Put(half - 1.1f, -0.75f, 2.1f, 0.6f, 1f);
			}
			else Put(half - 1.1f, 0.5f, 2.1f, 0.6f, kind == KindIds.Comfort ? 1.86f : 1.56f);
			Put(0.1f, -deep + 0.36f, 1.2f, 1.9f, 0.5f);
			Put(-half + 1.88f, deep - 0.85f, 0.1f, 2f, 1.7f);
			Put(-half + 1.35f, deep - 1.7f, 1.1f, 2f, 0.1f);
			Put(-half + 1.6f, deep - 1.25f, 0.4f, 0.8f, 0.5f);
			Put(-half + 0.5f, deep - 0.45f, 0.9f, 1.6f, 0.85f);
		}

		static GameObject Inside(Transform house)
		{
			var inside = ShapeKit.Group(house, "Inside");
			var blocks = ShapeKit.Group(inside, "Blocks");
			// The street, both floors and the walls around.
			// "Shell" stays when a design takes the walls of a floor: what one stands on, the outer walls and the stair.
			void Shell(float x, float y, float z, float width, float height, float depth) => Solid(blocks, x, y, z, width, height, depth).name = "Shell";
			Shell(0f, -1f, 0f, 60f, 1f, 50f);
			Shell(0f, H - 0.2f, (F + HotelPlan.CorridorTo) / 2f, W * 2f, 0.2f, HotelPlan.CorridorTo - F);
			Shell(-W + 6.75f, H - 0.2f, (HotelPlan.CorridorTo + B) / 2f, 13.5f, 0.2f, B - HotelPlan.CorridorTo);
			foreach (var side in new[] { -1f, 1f }) Shell(side * (W + 0.2f), 0f, (F + B) / 2f, 0.4f, H * 2f, B - F + 1f);
			Shell(0f, 0f, B + 0.2f, W * 2f + 1f, H * 2f, 0.4f);
			// The glass door of the street opens for guests only: whoever works goes home with the button.
			Shell(0f, 0f, F - 0.2f, W * 2f + 1f, H * 2f, 0.4f);

			Ramp(blocks);
			foreach (var x in new[] { HotelPlan.StairX - 0.8f, HotelPlan.StairX + 0.8f }) Shell(x, 0f, 3.85f, 0.08f, H + 0.95f, 3.7f);
			Shell(HotelPlan.StairX, 0f, 2.12f, 1.5f, H - 0.35f, 0.1f);
			Shell(5.28f, H, HotelPlan.CorridorTo, 1.6f, 1f, 0.08f);
			Shell(8.35f, H, HotelPlan.CorridorTo, 1.3f, 1f, 0.08f);

			// What stands in the lobby and at breakfast.
			var desk = HotelPlan.DeskAt;
			Solid(blocks, desk.x, 0f, desk.z, 3.4f, 1.1f, 0.7f);
			Solid(blocks, 6.4f, 0f, -1.9f, 2.3f, 0.9f, 0.9f);
			Solid(blocks, 4.7f, 0f, -3.5f, 0.75f, 0.8f, 0.75f);
			Solid(blocks, 8.2f, 0f, -3.6f, 0.75f, 0.8f, 0.75f);
			Solid(blocks, 6.4f, 0f, -3.2f, 0.8f, 0.5f, 0.8f);
			Solid(blocks, 7.7f, 0f, -0.45f, 1.5f, 0.8f, 0.6f);
			Solid(blocks, -3.05f, 0f, -3.45f, 0.12f, 1f, 3.1f);
			Solid(blocks, -6.4f, 0f, -0.95f, 4.3f, 1f, 0.66f);
			Solid(blocks, -8.6f, 0f, 0.1f, 0.65f, 1.7f, 0.6f);
			for (var i = 0; i < 3; i++) Solid(blocks, HotelPlan.TableAt(i).x, 0f, HotelPlan.TableAt(i).z, 1.7f, 0.8f, 0.7f);
			foreach (var (x, z) in new[] { (1.25f, -4.5f), (4f, -4.5f), (8.5f, 1.5f), (4.9f, 2.5f), (-3.4f, -4.5f) }) Solid(blocks, x, 0f, z, 0.4f, 1f, 0.4f);
			Solid(blocks, WorkPlaces.ToolsAt.x, 0f, WorkPlaces.ToolsAt.z, 0.42f, 1f, 0.8f);
			foreach (var y in new[] { 0f, H }) Solid(blocks, WorkPlaces.CartAt.x, y, WorkPlaces.CartAt.z, 0.9f, 0.8f, 0.46f);

			foreach (var place in Catalog.Rooms) RoomWalls(inside, blocks, place);
			UpperFront(inside);
			Box(inside, "Ceiling", 0f, H * 2f - 0.2f, (F + B) / 2f, W * 2f + 0.5f, 0.1f, B - F + 0.5f, Linen, 0.01f);
			// Daylight still comes in, or the hotel would be a cave.
			foreach (var part in inside.GetComponentsInChildren<Renderer>()) part.shadowCastingMode = ShadowCastingMode.Off;
			inside.gameObject.SetActive(false);
			return inside.gameObject;
		}

		static void Ramp(Transform blocks)
		{
			var from = new Vector3(HotelPlan.StairX, 0.06f, HotelPlan.StairLow);
			var to = new Vector3(HotelPlan.StairX, H + 0.02f, HotelPlan.StairHigh);
			var ramp = new GameObject("Shell").AddComponent<BoxCollider>();
			ramp.transform.SetParent(blocks, false);
			ramp.transform.localRotation = Quaternion.LookRotation(to - from);
			ramp.transform.localPosition = (from + to) / 2f - ramp.transform.localRotation * Vector3.up * 0.1f;
			ramp.size = new Vector3(HotelPlan.StairHalf * 2f, 0.2f, (to - from).magnitude);
		}

		/// <summary>From the low wall to the ceiling, with a frame around the door.</summary>
		static void RoomWalls(Transform inside, Transform blocks, RoomPlace place)
		{
			var rect = HotelPlan.RoomRect(place.Number);
			var back = HotelPlan.IsBack(place.Number);
			var at = new Vector3(rect.center.x, place.Floor * H, rect.center.y);
			var walls = ShapeKit.Group(inside, "Walls " + place.Number, at, back ? 0f : 180f);
			var solid = ShapeKit.Group(blocks, "Blocks " + place.Number, at, back ? 0f : 180f);
			float half = rect.width / 2f, deep = rect.height / 2f, mirror = back ? 1f : -1f, top = Tall - Inner;
			// Thinner than the low wall, so the plate with the number still stands out.
			const float thin = 0.085f;
			Box(walls, "High", mirror * 0.95f, Inner, -deep, rect.width - 1.65f, top, thin, Wall, 0.01f);
			Box(walls, "High", -mirror * (half - 0.22f), Inner, -deep, 0.44f, top, thin, Wall, 0.01f);
			Box(walls, "High", mirror * half, Inner, 0f, thin, top, rect.height, Wall, 0.01f);
			Box(walls, "OverDoor", -mirror * 1.14f, DoorTop, -deep, 1.4f, Tall - DoorTop, thin, Wall, 0.01f);
			foreach (var x in new[] { -1.81f, -0.48f }) Box(walls, "DoorPost", mirror * x, 0f, -deep, 0.08f, DoorTop, 0.16f, Walnut, 0.015f);
			Box(walls, "DoorHead", -mirror * 1.14f, DoorTop - 0.04f, -deep, 1.41f, 0.08f, 0.16f, Walnut, 0.015f);
			// The door stands open against the wall.
			Box(walls, "Door", mirror * (-half + 0.3f), 0.02f, -deep + 0.72f, 0.05f, DoorTop - 0.08f, 1.2f, Oak, 0.015f);
			ShapeKit.Ball(walls, "Lock", new Vector3(mirror * (-half + 1.75f), 1.05f, -deep - 0.09f), new Vector3(0.07f, 0.1f, 0.05f), Gold);
			Solid(solid, mirror * 0.95f, 0f, -deep, rect.width - 1.65f, Tall, 0.12f);
			Solid(solid, -mirror * (half - 0.22f), 0f, -deep, 0.44f, Tall, 0.12f);
			Solid(solid, mirror * half, 0f, 0f, 0.12f, Tall, rect.height);
		}

		/// <summary>The walls towards the camera: the lower ones are the facade, the upper ones are only here.</summary>
		static void UpperFront(Transform inside)
		{
			Box(inside, "UpperFront", 0f, H, F - Thick / 2f, W * 2f + Thick * 2f, Tall, Thick, Plaster, 0.01f);
			Box(inside, "UpperLeft", -W - Thick / 2f, H, (F + B) / 2f, Thick, Tall, B - F, Wall, 0.01f);
			foreach (var (floor, places) in new[] { (0, new[] { -7f, -4f, -1f, 5.2f, 7.6f }), (1, new[] { -6.75f, -2.25f, 2.25f, 6.75f }) })
				foreach (var x in places) Window(ShapeKit.Group(inside, "FrontWindow", new Vector3(x, floor * H, F + 0.01f), 180f), 0f, 1.05f, 0f, 1.7f, 1.35f);
		}

		// ---- The player ----

		static RolePlay Play(GameObject root, HotelGame game, Camera lens)
		{
			var play = root.AddComponent<RolePlay>();
			play.Game = game;
			play.Lens = lens;
			play.Overhead = lens.GetComponent<OverheadCamera>();
			var view = lens.gameObject.AddComponent<CharacterViewCamera>();
			view.enabled = false;
			view.Settings.AllowToggle = false;
			view.Settings.FieldOfView = 68f;
			view.Settings.Sensitivity = 0.85f;
			view.Settings.MinPitch = -60f;
			view.Settings.MaxPitch = 75f;
			play.View = view;

			var player = new GameObject("Player");
			player.SetActive(false);
			var motor = player.AddComponent<CharacterMotor>();
			var body = motor.Settings;
			(body.WalkSpeed, body.SprintSpeed, body.JumpHeight, body.Radius, body.StandingHeight, body.StandingEyeHeight) = (2.9f, 4.6f, 0f, 0.24f, 1.65f, 1.55f);
			var controls = player.AddComponent<CharacterViewControls>();
			controls.View = view;
			controls.Settings.AimWithSecondary = false;
			play.Motor = motor;
			play.Items = Hands(lens.transform);
			return play;
		}

		static GameObject[] Hands(Transform lens)
		{
			var hands = ShapeKit.Group(lens, "Hands", new Vector3(0.3f, -0.3f, 0.62f));
			var items = new GameObject[Enum.GetValues(typeof(Item)).Length];
			Transform Held(Item item)
			{
				var held = ShapeKit.Group(hands, item.ToString());
				var arm = ShapeKit.Soft(held, "Sleeve", new Vector3(0.13f, -0.16f, -0.16f), new Vector3(0.11f, 0.11f, 0.34f), CrmTheme.Hex(0x24344D), 0.045f);
				arm.transform.localRotation = Quaternion.Euler(-28f, -22f, 0f);
				ShapeKit.Ball(held, "Hand", new Vector3(0.06f, -0.07f, 0f), new Vector3(0.11f, 0.11f, 0.12f), CrmTheme.Hex(0xE3B08E));
				items[(int)item] = held.gameObject;
				return held;
			}

			var key = Held(Item.Key);
			Box(key, "Blade", 0f, 0f, 0f, 0.02f, 0.12f, 0.012f, Gold, 0.004f);
			ShapeKit.Ball(key, "Bow", new Vector3(0f, 0.14f, 0f), new Vector3(0.06f, 0.06f, 0.015f), Gold);
			Box(key, "Tag", -0.01f, -0.1f, 0f, 0.06f, 0.09f, 0.014f, Green, 0.005f);
			var linen = Held(Item.Linen);
			for (var i = 0; i < 3; i++) Box(linen, "Fold", -0.04f, -0.06f + i * 0.055f, 0f, 0.32f, 0.05f, 0.24f, i == 1 ? CrmTheme.Hex(0xE8DCC6) : Linen, 0.02f);
			var cloth = Held(Item.Cloth);
			Box(cloth, "Cloth", -0.03f, -0.03f, 0.03f, 0.2f, 0.035f, 0.17f, CrmTheme.Hex(0x7FB6C9), 0.015f);
			var vacuum = Held(Item.Vacuum);
			var pipe = ShapeKit.Group(vacuum, "Pipe", new Vector3(0f, -0.1f, 0.1f));
			pipe.localRotation = Quaternion.Euler(-42f, 0f, 0f);
			ShapeKit.Round(pipe, "Tube", new Vector3(0f, -0.35f, 0f), 0.045f, 1f, CrmTheme.Hex(0x9A9BA3), 0.5f);
			Box(pipe, "Head", 0f, -0.9f, 0f, 0.3f, 0.07f, 0.14f, Ink, 0.02f);
			var pan = Held(Item.Pan);
			ShapeKit.Round(pan, "Pan", new Vector3(-0.14f, 0f, 0.12f), 0.28f, 0.045f, Ink, 0.5f);
			ShapeKit.Round(pan, "Omelette", new Vector3(-0.14f, 0.024f, 0.12f), 0.22f, 0.016f, CrmTheme.Hex(0xF0C24B));
			var handle = ShapeKit.Soft(pan, "Handle", new Vector3(0.02f, 0f, 0.03f), new Vector3(0.2f, 0.025f, 0.03f), Walnut, 0.01f);
			handle.transform.localRotation = Quaternion.Euler(0f, 32f, 0f);
			var dish = Held(Item.Dish);
			ShapeKit.Round(dish, "Plate", new Vector3(-0.05f, 0f, 0.04f), 0.3f, 0.02f, Color.white);
			ShapeKit.Ball(dish, "Eggs", new Vector3(-0.08f, 0.03f, 0.05f), new Vector3(0.13f, 0.05f, 0.11f), CrmTheme.Hex(0xF0C24B));
			ShapeKit.Ball(dish, "Tomato", new Vector3(0.03f, 0.03f, 0.03f), Vector3.one * 0.06f, CrmTheme.Hex(0xC2452F));
			ShapeKit.Ball(dish, "Salad", new Vector3(-0.02f, 0.03f, 0.11f), new Vector3(0.1f, 0.05f, 0.06f), CrmTheme.Hex(0x5FA777));
			var wrench = Held(Item.Tools);
			Box(wrench, "Handle", 0f, -0.06f, 0f, 0.035f, 0.24f, 0.016f, CrmTheme.Hex(0xB9BEC4), 0.006f);
			foreach (var x in new[] { -0.028f, 0.028f }) Box(wrench, "Jaw", x, 0.17f, 0f, 0.028f, 0.07f, 0.018f, CrmTheme.Hex(0xB9BEC4), 0.006f);

			// Held upright in front of the eyes, the screen towards the one who takes the picture.
			var phone = Held(Item.Phone);
			var set = ShapeKit.Group(phone, "Phone", new Vector3(-0.09f, 0.07f, 0f));
			Box(set, "Body", 0f, 0f, 0f, 0.27f, 0.15f, 0.016f, Ink, 0.007f);
			Box(set, "Screen", -0.008f, 0.01f, -0.01f, 0.232f, 0.13f, 0.004f, CrmTheme.Hex(0xE9E2D6), 0.002f);
			Box(set, "Buffet", -0.008f, 0.01f, -0.013f, 0.232f, 0.045f, 0.002f, Walnut, 0.001f);
			foreach (var (x, colour) in new[] { (-0.07f, 0xF0C24B), (-0.008f, 0xC2452F), (0.055f, 0x5FA777) }) ShapeKit.Ball(set, "Food", new Vector3(x, 0.033f, -0.016f), new Vector3(0.045f, 0.022f, 0.004f), CrmTheme.Hex(colour));
			ShapeKit.Ball(set, "Shutter", new Vector3(0.121f, 0.075f, -0.011f), new Vector3(0.018f, 0.018f, 0.004f), Color.white);

			foreach (var held in items)
			{
				if (held == null) continue;
				foreach (var part in held.GetComponentsInChildren<Renderer>()) part.shadowCastingMode = ShadowCastingMode.Off;
				held.SetActive(false);
			}
			return items;
		}
	}
}
