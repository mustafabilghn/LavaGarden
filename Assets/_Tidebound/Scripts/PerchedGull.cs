using UnityEngine;

namespace Tidebound
{
    /// <summary>
    /// İskele babasına konmuş martı: sağa sola bakınır, oyuncu yaklaşınca öterek havalanır, biraz sonra geri döner.
    /// </summary>
    public sealed class PerchedGull : MonoBehaviour
    {
        private enum State
        {
            Sitting,
            Flying,
            Landing
        }

        private const float LandingSeconds = 1.8f;

        [SerializeField] private Transform player;
        [SerializeField] private HarborAudio sounds;
        [SerializeField] private Transform leftWing;
        [SerializeField] private Transform rightWing;
        [SerializeField, Min(0.5f)] private float scareRadius = 1.9f;

        private State state = State.Sitting;
        private Vector3 perch;
        private float homeYaw;
        private float yaw;
        private float lookYaw;
        private float lookIn;
        private float time;
        private float stay;
        private Vector3 landingFrom;

        private void Awake()
        {
            perch = transform.position;
            homeYaw = transform.eulerAngles.y;
            yaw = lookYaw = homeYaw;
        }

        private void Update()
        {
            Vector3 offset = player.position - perch;
            offset.y = 0f;
            float distance = offset.magnitude;
            float deltaTime = Time.deltaTime;
            time += deltaTime;

            if (state == State.Sitting)
            {
                Sit(deltaTime);
                if (distance > scareRadius) return;
                sounds.PlayGull(perch);
                state = State.Flying;
                time = 0f;
                stay = Random.Range(6f, 11f);
                return;
            }

            Flap();
            if (state == State.Flying)
            {
                float angle = time * 1.15f;
                Vector3 circle = perch + new Vector3(Mathf.Sin(angle) * 3.2f, 3.2f + Mathf.Sin(time * 1.7f) * 0.4f,
                    (1f - Mathf.Cos(angle)) * 3.2f);
                Move(Vector3.Lerp(transform.position, circle, 1f - Mathf.Exp(-2.4f * deltaTime)));
                if (time < stay || distance < scareRadius + 1.5f) return;
                state = State.Landing;
                landingFrom = transform.position;
                time = 0f;
                return;
            }

            float t = Mathf.SmoothStep(0f, 1f, time / LandingSeconds);
            Move(Vector3.Lerp(landingFrom, perch, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.8f));
            if (time < LandingSeconds) return;
            transform.position = perch;
            yaw = lookYaw = transform.eulerAngles.y;
            state = State.Sitting;
        }

        private void Move(Vector3 position)
        {
            Vector3 step = position - transform.position;
            Vector3 flat = new Vector3(step.x, 0f, step.z);
            if (flat.sqrMagnitude > 0.000001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flat), 0.2f);
            transform.position = position;
        }

        private void Sit(float deltaTime)
        {
            lookIn -= deltaTime;
            if (lookIn <= 0f)
            {
                lookIn = Random.Range(1.2f, 4f);
                lookYaw = homeYaw + Random.Range(-75f, 75f);
            }

            yaw = Mathf.MoveTowardsAngle(yaw, lookYaw, 200f * deltaTime);
            // Ara sıra yeri gagalar.
            float peck = Mathf.Max(0f, Mathf.Sin(Time.time * 0.7f + homeYaw) - 0.93f) * 260f;
            transform.rotation = Quaternion.Euler(peck, yaw, 0f);
            leftWing.localRotation = Quaternion.Euler(0f, -76f, 8f);
            rightWing.localRotation = Quaternion.Euler(0f, 76f, -8f);
            leftWing.localScale = rightWing.localScale = new Vector3(0.62f, 1f, 0.8f);
        }

        private void Flap()
        {
            float flap = Mathf.Sin(Time.time * 11f) * 34f;
            leftWing.localRotation = Quaternion.Euler(0f, 0f, -flap);
            rightWing.localRotation = Quaternion.Euler(0f, 0f, flap);
            leftWing.localScale = rightWing.localScale = Vector3.one;
        }
    }
}
