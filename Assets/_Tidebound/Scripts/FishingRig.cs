using UnityEngine;

namespace Tidebound
{
    /// <summary>
    /// Balık tutma pozu: animasyondan sonra kolları öne uzatır, oltayı, ipi ve şamandırayı çizer.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class FishingRig : MonoBehaviour
    {
        private const float CastSeconds = 0.35f;
        private const int LinePoints = 10;

        [Header("İskelet")]
        [SerializeField] private Transform model;
        [SerializeField] private Transform upperArmRight;
        [SerializeField] private Transform lowerArmRight;
        [SerializeField] private Transform handRight;
        [SerializeField] private Transform upperArmLeft;
        [SerializeField] private Transform lowerArmLeft;
        [SerializeField] private Transform handLeft;

        [Header("Ekipman")]
        [SerializeField] private Transform rod;
        [SerializeField] private float rodLength = 2.2f;
        [SerializeField] private GameObject basicRod;
        [SerializeField] private GameObject upgradedRod;
        [SerializeField] private Transform floatBody;
        [SerializeField] private GameObject basicFloat;
        [SerializeField] private GameObject upgradedFloat;
        [Tooltip("Çift Olta alınınca levrek tutarken görünen olta ve şamandıra.")]
        [SerializeField] private GameObject bassRod;
        [SerializeField] private GameObject bassFloat;
        [SerializeField] private LineRenderer line;

        private bool fishing;
        private bool upgraded;
        private bool bassOwned;
        private bool bassStyle;
        private Vector3 waterPoint;
        private float weight;
        private float cast;
        private float jerk;
        private float bite;

        public Vector3 FloatPosition => floatBody.position;

        public void SetUpgraded(bool value)
        {
            upgraded = value;
            ApplyGear();
        }

        /// <summary>Çift Olta alındı: levrek tutulurken özel olta kullanılır.</summary>
        public void SetBassRodOwned(bool value)
        {
            bassOwned = value;
            ApplyGear();
        }

        private void ApplyGear()
        {
            bool bass = bassOwned && bassStyle;
            basicRod.SetActive(!upgraded && !bass);
            upgradedRod.SetActive(upgraded && !bass);
            bassRod.SetActive(bass);
            basicFloat.SetActive(!upgraded && !bass);
            upgradedFloat.SetActive(upgraded && !bass);
            bassFloat.SetActive(bass);
        }

        public void SetFishing(bool active, Vector3 target, float biteAmount, bool bass = false)
        {
            if (active && !fishing) cast = 0f;
            if (active && bass != bassStyle)
            {
                bassStyle = bass;
                ApplyGear();
            }

            fishing = active;
            waterPoint = target;
            bite = biteAmount;
        }

        /// <summary>Balık yakalandı: olta yukarı çekilir ve yeniden atılır.</summary>
        public void Catch()
        {
            jerk = 1f;
            cast = 0f;
        }

        private void LateUpdate()
        {
            float deltaTime = Time.deltaTime;
            weight = Mathf.MoveTowards(weight, fishing ? 1f : 0f, deltaTime * 6f);
            jerk = Mathf.MoveTowards(jerk, 0f, deltaTime * 2.8f);
            if (fishing) cast = Mathf.MoveTowards(cast, 1f, deltaTime / CastSeconds);

            bool visible = weight > 0.05f;
            rod.gameObject.SetActive(visible);
            floatBody.gameObject.SetActive(visible && fishing);
            line.enabled = visible && fishing;
            if (!visible) return;

            Vector3 forward = model.forward;
            Vector3 right = model.right;
            Vector3 up = Vector3.up;
            float lift = jerk * 0.7f;

            Aim(upperArmRight, lowerArmRight, forward * 0.55f + right * 0.35f - up * 0.65f);
            Aim(lowerArmRight, handRight, forward * 0.95f - right * 0.2f + up * (0.1f + lift));
            Aim(upperArmLeft, lowerArmLeft, forward * 0.6f - right * 0.2f - up * 0.7f);
            Aim(lowerArmLeft, handLeft, forward * 0.75f + right * 0.6f + up * (lift * 0.5f));

            float pitch = Mathf.Lerp(32f, 68f, jerk) + Mathf.Sin(Time.time * 2f) * 1.5f - bite * 8f;
            Vector3 aim = Quaternion.AngleAxis(-pitch, right) * forward;
            rod.SetPositionAndRotation(handRight.position, Quaternion.LookRotation(aim, up));
            rod.localScale = Vector3.one * Mathf.Clamp01(weight);

            if (!fishing) return;
            Vector3 tip = rod.TransformPoint(0f, 0f, rodLength);

            Vector3 position = Vector3.Lerp(tip, waterPoint, cast);
            position.y += Mathf.Sin(cast * Mathf.PI) * 1.1f;
            if (cast >= 1f)
            {
                position.y += Mathf.Sin(Time.time * 3.2f) * 0.035f - bite * (0.12f + Mathf.Sin(Time.time * 28f) * 0.06f);
                position.x += Mathf.Sin(Time.time * 17f) * bite * 0.05f;
            }

            floatBody.position = position;

            float sag = Mathf.Lerp(0.05f, 0.55f, cast) * (1f - bite * 0.8f);
            line.positionCount = LinePoints;
            for (int i = 0; i < LinePoints; i++)
            {
                float t = i / (LinePoints - 1f);
                Vector3 point = Vector3.Lerp(tip, position + Vector3.up * 0.12f, t);
                point.y -= Mathf.Sin(t * Mathf.PI) * sag;
                line.SetPosition(i, point);
            }
        }

        private void Aim(Transform bone, Transform child, Vector3 direction)
        {
            Vector3 current = child.position - bone.position;
            if (current.sqrMagnitude < 0.000001f) return;
            Quaternion goal = Quaternion.FromToRotation(current.normalized, direction.normalized) * bone.rotation;
            bone.rotation = Quaternion.Slerp(bone.rotation, goal, weight);
        }
    }
}
