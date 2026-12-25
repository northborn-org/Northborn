using UnityEngine;
using UnityEngine.Rendering;

namespace TheNorth
{
    public class Sounds : MonoBehaviour
    {
        public AudioClip[] sounds;

        private AudioSource audioSource => GetComponent<AudioSource>();

        public float defaultEventVolume=1f;
        private float lastStepTime;

        public void PlayEventFootstep(int soundIndex)
        {
            if (Time.time - lastStepTime < 0.1f)
                return;

            lastStepTime = Time.time;

            audioSource.pitch = Random.Range(0.85f, 1.2f);
            audioSource.PlayOneShot(sounds[soundIndex], defaultEventVolume);
        }

        public void PlayEventSound(int soundIndex)
        {
            audioSource.pitch = Random.Range(0.85f, 1.2f);
            audioSource.PlayOneShot(sounds[soundIndex],defaultEventVolume);
        }
        
        public void PlaySound(int soundIndex, float volume = 1,float p1 = 0.85f, float p2 = 1.2f)
        {
            audioSource.pitch = Random.Range(p1,p2);
            audioSource.PlayOneShot(sounds[soundIndex], volume);
        }

    }
}
