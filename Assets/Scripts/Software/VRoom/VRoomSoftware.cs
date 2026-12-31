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
	}
}
