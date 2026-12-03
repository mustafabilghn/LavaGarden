using UnityEngine;

namespace Tidebound
{
    /// <summary>Av alanlarında ara sıra sudan zıplayan balık.</summary>
    public sealed class FishJumper : MonoBehaviour
    {
        [SerializeField] private Transform fish;
        [SerializeField] private HarborEffects effects;
        [SerializeField] private HarborAudio sounds;
        [SerializeField] private float radius = 2f;
        [SerializeField] private Vector2 pause = new Vector2(1.2f, 3.5f);
        [SerializeField] private float jumpHeight = 1.1f;

        private const float JumpSeconds = 0.8f;

        private float wait;
        private float time = -1f;
        private Vector3 from;
        private Vector3 to;

        private void OnEnable()
        {
            // Yeniden açılan balık yarım kalmış bir zıplayıştan devam etmez.
            fish.gameObject.SetActive(false);
            time = -1f;
            wait = Random.Range(0.2f, Mathf.Max(0.2f, pause.y));
        }

        private void Update()
        {
            if (time < 0f)
            {
                wait -= Time.deltaTime;
                if (wait > 0f) return;

                Vector2 spot = Random.insideUnitCircle * radius;
                Vector2 heading = Random.insideUnitCircle.normalized * 1.1f;
                from = transform.position + new Vector3(spot.x, -0.1f, spot.y);
                to = from + new Vector3(heading.x, 0f, heading.y);
                time = 0f;
                fish.position = from;
                fish.gameObject.SetActive(true);
                effects.Splash(from + Vector3.up * 0.15f, 8);
                sounds.PlayJump(from);
                return;
            }

            time += Time.deltaTime;
            float t = Mathf.Clamp01(time / JumpSeconds);
            Vector3 position = Vector3.Lerp(from, to, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * jumpHeight);
            Vector3 step = position - fish.position;
            if (step.sqrMagnitude > 0.00001f) fish.rotation = Quaternion.LookRotation(step);
            fish.position = position;

            if (t < 1f) return;
            effects.Splash(to + Vector3.up * 0.15f, 8);
            sounds.PlayJump(to);
            fish.gameObject.SetActive(false);
            time = -1f;
            wait = Random.Range(pause.x, pause.y);
        }
    }
}
