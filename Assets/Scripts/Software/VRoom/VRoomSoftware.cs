using ITKamianets.Engine.SimUi;

namespace WebArtWork.Hotel
{
	/// <summary>VRoom by IT Kamianets (https://github.com/IT-Kamianets/VRoom): somebody draws a room there, and a room of the hotel gets it by the id of the project.</summary>
	public sealed class VRoomSoftware : GameSoftware
	{
		public override string Id => "vroom";
		public override string Name => "VRoom";
		public override string Kind => "Interiors in 3D";
		public override string About => "Draw a room, choose furniture and see it in 3D.";
		public override string Site => "https://github.com/IT-Kamianets/VRoom";

		// The violet of the logo.
		public override CrmTheme Theme { get; } = new CrmTheme
		{
			Primary = CrmTheme.Hex(0x6B35C9), PrimaryDark = CrmTheme.Hex(0x4E2399), Pale = CrmTheme.Hex(0xEFE7FB),
			Back = CrmTheme.Hex(0xF4F2F8), Soft = CrmTheme.Hex(0xFAF9FC), Border = CrmTheme.Hex(0xDDD6E8), Off = CrmTheme.Hex(0xEEEEF0),
			Ink = CrmTheme.Hex(0x202124), Muted = CrmTheme.Hex(0x6A6D72), Danger = CrmTheme.Hex(0xA24B3F), DangerPale = CrmTheme.Hex(0xF9ECEA),
		};
	}
}
