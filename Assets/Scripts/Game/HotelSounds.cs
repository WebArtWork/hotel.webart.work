using ITKamianets.Engine.Core;
using ITKamianets.Engine.Synth;
using UnityEngine;

namespace WebArtWork.Hotel
{
	public enum HotelSound { Click, Coin, No, DoorBell, DayEnd }

	/// <summary>The sounds of the hotel, made in code by 3d-unity-synth: no audio files.</summary>
	[RequireComponent(typeof(SoundBoard))]
	public sealed class HotelSounds : MonoBehaviour
	{
		const string MutedKey = "hotel.muted";
		SoundBoard _board;

		public bool Muted { get; private set; }

		void Awake()
		{
			_board = GetComponent<SoundBoard>();
			// A quiet murmur of a building: low and soft noise.
			var random = new System.Random(5);
			var value = 0f;
			var murmur = Tone.Build("Murmur", 4f, t =>
			{
				value = value * 0.97f + Tone.Noise(random) * 0.03f;
				return value * 0.5f * Mathf.Clamp01(Mathf.Min(t, 4f - t) / 0.4f);
			});
			_board.Init(murmur, new[]
			{
				Tone.Build("Click", 0.05f, t => Mathf.Sin(t * 5200f) * Tone.Envelope(t, 0.05f) * 0.25f),
				Notes("Coin", 0.09f, 0.28f, 1318f, 1976f),
				Notes("No", 0.12f, 0.28f, 233f, 185f),
				Notes("DoorBell", 0.16f, 0.16f, 1568f, 1244f),
				Notes("DayEnd", 0.2f, 0.28f, 523f, 659f, 784f, 1047f),
			}, 0.08f);
			Mute(EngineStorage.Current.GetInt(MutedKey, 0) == 1);
		}

		public void Mute(bool muted)
		{
			Muted = muted;
			_board.SetVolumes(muted ? 0f : 0.8f, 0.9f);
			EngineStorage.Current.SetInt(MutedKey, muted ? 1 : 0);
			EngineStorage.Current.Save();
		}

		public void Play(HotelSound sound) => _board.Play((int)sound, 0.7f);

		static AudioClip Notes(string name, float each, float volume, params float[] notes)
		{
			var length = each * notes.Length + 0.15f;
			return Tone.Build(name, length, t =>
			{
				var sum = 0f;
				for (var i = 0; i < notes.Length; i++)
				{
					var at = t - i * each;
					if (at < 0f) break;
					sum += Mathf.Sin(at * notes[i] * Mathf.PI * 2f) * Mathf.Clamp01(at / 0.004f) * Mathf.Exp(-at * 14f);
				}
				return sum * volume * Mathf.Clamp01((length - t) / 0.05f);
			});
		}
	}
}
