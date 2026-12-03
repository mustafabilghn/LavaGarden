using UnityEngine;

namespace Tidebound
{
    /// <summary>
    /// Yuvasının çevresinde dolaşan küçük canlı: kumsalda yan yan yürüyen yengeç veya çimende uçan kelebek.
    /// </summary>
    public sealed class Wanderer : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField, Min(0.1f)] private float radius = 1f;
        [SerializeField, Min(0.05f)] private float speed = 0.5f;
        [SerializeField] private Vector2 pause = new Vector2(0.6f, 2.2f);
        [Tooltip("Uçanlar için: yerden yükselip alçalma miktarı.")]
        [SerializeField, Min(0f)] private float lift;
        [Tooltip("Yengeç gibi yan yürür.")]
        [SerializeField] private float sideways;
        [Tooltip("Oyuncu bu kadar yaklaşınca kaçar; 0 ise aldırmaz.")]
        [SerializeField, Min(0f)] private float scareRadius;
        [Tooltip("Sol ve sağ kanat; kanatsızlarda boş.")]
        [SerializeField] private Transform[] wings = new Transform[0];

        private Vector3 home;
        private Vector3 target;
        private Vector3 ground;
        private float wait;
        private float phase;

        private void Awake()
        {
            home = ground = target = transform.position;
            phase = Random.value * 10f;
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            float pace = speed;

            Vector3 fromPlayer = ground - player.position;
            fromPlayer.y = 0f;
            if (scareRadius > 0f && fromPlayer.sqrMagnitude < scareRadius * scareRadius)
            {
                target = home + Vector3.ClampMagnitude(fromPlayer.normalized * radius, radius);
                pace = speed * 3f;
                wait = 0f;
            }

            if (wait > 0f) wait -= deltaTime;
            else
            {
                Vector3 step = target - ground;
                if (step.sqrMagnitude < 0.0025f)
                {
                    wait = Random.Range(pause.x, pause.y);
                    Vector2 next = Random.insideUnitCircle * radius;
                    target = home + new Vector3(next.x, 0f, next.y);
                }
                else
                {
                    ground = Vector3.MoveTowards(ground, target, pace * deltaTime);
                    Quaternion facing = Quaternion.LookRotation(step) * Quaternion.Euler(0f, sideways, 0f);
                    transform.rotation = Quaternion.Slerp(transform.rotation, facing, 1f - Mathf.Exp(-8f * deltaTime));
                }
            }

            float height = lift * (0.6f + 0.4f * Mathf.Sin(Time.time * 2.3f + phase));
            transform.position = ground + Vector3.up * height;

            if (wings.Length < 2) return;
            float flap = Mathf.Abs(Mathf.Sin(Time.time * 15f + phase)) * 70f - 15f;
            wings[0].localRotation = Quaternion.Euler(0f, 0f, -flap);
            wings[1].localRotation = Quaternion.Euler(0f, 0f, flap);
        }
    }
}
