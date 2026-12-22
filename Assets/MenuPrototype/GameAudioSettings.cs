using UnityEngine;
using UnityEngine.Audio;

namespace TheNorth.UI
{
    public sealed class GameAudioSettings : MonoBehaviour
    {
        public enum Channel { Master, Music, Ambience, Sfx }

        [SerializeField] private AudioMixer mixer;

        private void Start()
        {
            foreach (Channel channel in System.Enum.GetValues(typeof(Channel)))
                Apply(channel, GetVolume(channel));
        }

        public float GetVolume(Channel channel) => PlayerPrefs.GetFloat(VolumeKey(channel), 1f);

        public void SetVolume(Channel channel, float volume)
        {
            PlayerPrefs.SetFloat(VolumeKey(channel), volume);
            Apply(channel, volume);
        }

        private void Apply(Channel channel, float volume)
        {
            float decibels = 20f * Mathf.Log10(Mathf.Clamp(volume, 0.0001f, 1f));
            mixer.SetFloat(channel + "Volume", decibels);
        }

        private static string VolumeKey(Channel channel) => "Northborn.Audio." + channel;
    }
}
