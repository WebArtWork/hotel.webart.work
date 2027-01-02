using ITKamianets.Engine.SimUi;

namespace WebArtWork.Hotel
{
	/// <summary>EduDB (https://edudb.webart.work): people who learn for a role and look for work.</summary>
	public sealed class EduDbSoftware : GameSoftware
	{
		public override string Id => "edudb";
		public override string Name => "EduDB";
		public override string Kind => "Employees, jobs and learning";
		public override string About => "People who learn for a role and look for work now.";
		public override string Site => "https://edudb.webart.work";

		// The dark green of the site.
		public override CrmTheme Theme { get; } = new CrmTheme
		{
			Primary = CrmTheme.Hex(0x265B49), PrimaryDark = CrmTheme.Hex(0x194234), Pale = CrmTheme.Hex(0xE4EFEA),
			Back = CrmTheme.Hex(0xF1F4F2), Soft = CrmTheme.Hex(0xF8FAF9), Border = CrmTheme.Hex(0xD5DFDA), Off = CrmTheme.Hex(0xEEEEF0),
			Ink = CrmTheme.Hex(0x202124), Muted = CrmTheme.Hex(0x6A6D72), Danger = CrmTheme.Hex(0xA24B3F), DangerPale = CrmTheme.Hex(0xF9ECEA),
		};
	}
}
