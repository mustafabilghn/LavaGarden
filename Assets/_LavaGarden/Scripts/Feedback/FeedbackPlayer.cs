using UnityEngine;

namespace LavaGarden.Feedback
{
    /// <summary>One place for sounds and shared particle bursts.</summary>
    public sealed class FeedbackPlayer : MonoBehaviour
    {
        [Header("Audio")]
        [SerializeField] private AudioSource[] voices = new AudioSource[0];
        [SerializeField] private AudioClip fillClip;
        [SerializeField] private AudioClip coolClip;
        [SerializeField] private AudioClip pickupClip;
        [SerializeField] private AudioClip deliverClip;
        [SerializeField] private AudioClip completeClip;

        [Header("Particles (world space)")]
        [SerializeField] private ParticleSystem steam;
        [SerializeField] private ParticleSystem splash;
        [SerializeField] private ParticleSystem dust;
        [SerializeField] private ParticleSystem sparkle;

        private int nextVoice;
        private int pickupStreak;
        private float lastPickupTime = -10f;

        public void WaterFilled(Vector3 position, int amount, int capacity)
        {
            Emit(splash, position, 8);
            Play(fillClip, 0.9f + 0.4f * amount / Mathf.Max(1, capacity), 0.5f);
        }

        public void LavaCooling(Vector3 position)
        {
            Emit(splash, position, 10);
            Emit(steam, position, 16);
            Play(coolClip, Random.Range(0.92f, 1.08f), 0.55f);
        }

        public void PickedUp(Vector3 position)
        {
            // Consecutive pickups rise in pitch.
            pickupStreak = Time.time - lastPickupTime < 1.2f ? pickupStreak + 1 : 0;
            lastPickupTime = Time.time;
            Emit(sparkle, position, 5);
            Play(pickupClip, 1f + 0.07f * Mathf.Min(pickupStreak, 8), 0.5f);
        }

        public void Delivered(Vector3 position, float progress)
        {
            Emit(dust, position, 6);
            Play(deliverClip, 0.9f + 0.5f * progress, 0.55f);
        }

        public void StageBuilt(Vector3 position)
        {
            Emit(dust, position, 30);
        }

        public void Completed(Vector3 position)
        {
            Emit(dust, position, 40);
            Emit(sparkle, position + Vector3.up, 40);
            Play(completeClip, 1f, 0.7f);
        }

        private void Play(AudioClip clip, float pitch, float volume)
        {
            if (clip == null || voices.Length == 0) return;
            AudioSource voice = voices[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Length;
            voice.pitch = pitch;
            voice.clip = clip;
            voice.volume = volume;
            voice.Play();
        }

        private static void Emit(ParticleSystem system, Vector3 position, int count)
        {
            if (system == null) return;
            system.transform.position = position;
            system.Emit(count);
        }
    }
}
