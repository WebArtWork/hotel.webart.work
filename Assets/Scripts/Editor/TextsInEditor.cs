using UnityEditor;

namespace WebArtWork.Hotel.EditorTools
{
	/// <summary>Tests and tools in the editor speak the languages of the game too.</summary>
	static class TextsInEditor
	{
		[InitializeOnLoadMethod]
		static void Begin() => GameTexts.Begin();
	}
}
