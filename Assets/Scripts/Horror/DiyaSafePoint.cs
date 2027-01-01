using System.Collections.Generic;
using UnityEngine;

namespace Raatiya.Horror
{
    /// <summary>
    /// Lit earthen diya (lamp) that acts as a warm safe point.
    /// Near a diya: player health slowly regenerates and torch battery refills.
    /// Flickers dramatically for 5 seconds during the Ghanti event.
    /// </summary>
    public class DiyaSafePoint : MonoBehaviour
    {
        private static readonly List<DiyaSafePoint> ActiveDiyas = new List<DiyaSafePoint>();

        [Header("Safe Point & Light")]
        [SerializeField] private Light diyaLight;
        [SerializeField] private Transform flameTransform;
        [SerializeField] private float safeRadius = 3.8f;
        [SerializeField] private float baseIntensity = 3.8f;
        [SerializeField] private float baseRange = 11f;

        [Header("Flicker")]
        [SerializeField] private float normalFlickerAmount = 0.45f;
        [SerializeField] private float normalFlickerSpeed = 7f;

        private float _noiseOffset;
        private float _intenseFlickerTimer;
        private Vector3 _flameBaseScale = Vector3.one;

        public float SafeRadius => safeRadius;
        public bool IsLit => diyaLight != null && diyaLight.enabled;

        private void OnEnable()
        {
            if (!ActiveDiyas.Contains(this))
            {
                ActiveDiyas.Add(this);
            }
        }

        private void OnDisable()
        {
            ActiveDiyas.Remove(this);
        }

        private void Awake()
        {
            _noiseOffset = Random.Range(0f, 100f);

            if (diyaLight == null)
            {
                diyaLight = GetComponentInChildren<Light>();
            }

            if (diyaLight != null)
            {
                diyaLight.range = baseRange;
                diyaLight.intensity = baseIntensity;
            }

            if (flameTransform != null)
            {
                _flameBaseScale = flameTransform.localScale;
            }
        }

        private void Update()
        {
            if (diyaLight == null) return;

            float t = Time.time;
            if (_intenseFlickerTimer > 0f)
            {
                _intenseFlickerTimer -= Time.deltaTime;
                // Dramatic horror flicker while the ghanti rings
                float n = Mathf.PerlinNoise(t * 26f + _noiseOffset, _noiseOffset * 0.37f);
                float intensityFactor = n > 0.42f ? Random.Range(0.75f, 1.35f) : Random.Range(0.05f, 0.25f);
                diyaLight.intensity = baseIntensity * intensityFactor;

                if (flameTransform != null)
                {
                    flameTransform.localScale = _flameBaseScale * Mathf.Clamp(intensityFactor, 0.25f, 1.3f);
                }
            }
            else
            {
                float wave = Mathf.PerlinNoise(t * normalFlickerSpeed + _noiseOffset, 0.5f) * 2f - 1f;
                diyaLight.intensity = baseIntensity + wave * normalFlickerAmount;

                if (flameTransform != null)
                {
                    float s = 1f + wave * 0.14f;
                    flameTransform.localScale = new Vector3(_flameBaseScale.x, _flameBaseScale.y * s, _flameBaseScale.z);
                }
            }
        }

        public void TriggerFlickerBurst(float duration)
        {
            _intenseFlickerTimer = Mathf.Max(_intenseFlickerTimer, duration);
        }

        /// <summary>Causes every lit diya on the map to flicker wildly during the ghanti event.</summary>
        public static void TriggerAllDiyasFlicker(float duration)
        {
            for (int i = 0; i < ActiveDiyas.Count; i++)
            {
                if (ActiveDiyas[i] != null)
                {
                    ActiveDiyas[i].TriggerFlickerBurst(duration);
                }
            }
        }

        /// <summary>Fast static check used by PlayerHealth and TorchController (no scene search per frame).</summary>
        public static bool IsPositionNearLitDiya(Vector3 worldPosition)
        {
            for (int i = 0; i < ActiveDiyas.Count; i++)
            {
                DiyaSafePoint diya = ActiveDiyas[i];
                if (diya == null || !diya.IsLit) continue;

                float r = diya.safeRadius;
                Vector3 delta = worldPosition - diya.transform.position;
                delta.y = 0f;
                if (delta.sqrMagnitude <= r * r)
                {
                    return true;
                }
            }
            return false;
        }

        public void ConfigureReferences(Light lightRef, Transform flameRef, float intensity, float range)
        {
            diyaLight = lightRef;
            flameTransform = flameRef;
            baseIntensity = intensity;
            baseRange = range;
            if (flameTransform != null)
            {
                _flameBaseScale = flameTransform.localScale;
            }
        }
    }
}
