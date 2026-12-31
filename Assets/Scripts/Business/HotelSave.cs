using ITKamianets.Engine.Save;

namespace WebArtWork.Hotel
{
	/// <summary>Keeps the hotel on this device. A damaged save falls back to the one before it; one of a newer version is never overwritten.</summary>
	public sealed class HotelSave
	{
		const string Slot = "hotel";
		/// <summary>Raise it only when an old save cannot be read any more, and give <c>Load</c> a function that changes it.</summary>
		const int PayloadVersion = 1;

		readonly SaveStore _store;

		/// <param name="directory">Tests give their own folder.</param>
		public HotelSave(string directory = null) => _store = new SaveStore(GameInfo.Id, directory, true);

		public bool CanWrite { get; private set; } = true;

		public HotelState LoadOrNew()
		{
			var result = _store.Load<HotelState>(Slot, PayloadVersion);
			if (result.Status == SaveStatus.Corrupt) result = _store.LoadBackup<HotelState>(Slot, PayloadVersion);
			else if (!result.Ok && result.Status != SaveStatus.NotFound) CanWrite = false;
			return result.Ok ? result.Value : new HotelState();
		}

		public bool Write(HotelState state) => CanWrite && _store.Save(Slot, state, PayloadVersion) == SaveStatus.Ok;
	}
}
