using System;
using UnityEngine;

namespace JuiceLab
{
    /// <summary>
    /// Plays the game's sounds. A few AudioSources take turns, so sounds overlap without making new objects.
    /// A slot left empty in Clips is filled with a sound made in code (SynthClips).
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        const int Voices = 6;

        [SerializeField] FeelSettings feel;
        [Tooltip("Real clips, in the order of SoundId. Leave a slot empty to use the sound made in code.")]
        [SerializeField] AudioClip[] clips = new AudioClip[0];

        AudioSource[] sources;
        AudioClip[] ready;
        int next;

        void Awake()
        {
            int count = Enum.GetValues(typeof(SoundId)).Length;
            ready = new AudioClip[count];
            for (int i = 0; i < count; i++)
                ready[i] = i < clips.Length && clips[i] != null ? clips[i] : SynthClips.Build((SoundId)i);

            sources = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++)
            {
                sources[i] = gameObject.AddComponent<AudioSource>();
                sources[i].playOnAwake = false;
                sources[i].spatialBlend = 0f;
            }
        }

        /// <summary>Plays a sound. Pitch 1 is as made; the Feel Settings add a small random spread on top.</summary>
        public void Play(SoundId id, float pitch = 1f, float volume = 1f)
        {
            FeelValues v = feel.Values;
            if (!v.soundOn || ready == null) return;
            AudioSource source = sources[next];
            next = (next + 1) % sources.Length;
            source.pitch = pitch * (1f + UnityEngine.Random.Range(-v.pitchSpread, v.pitchSpread));
            source.volume = v.volume * volume;
            source.clip = ready[(int)id];
            source.Play();
        }
    }
}
