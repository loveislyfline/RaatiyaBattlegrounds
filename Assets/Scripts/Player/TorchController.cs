using UnityEngine;
using Raatiya.Horror;

namespace Raatiya.Player
{
    /// <summary>
    /// Controls the player's handheld torch (Spot Light).
    /// Battery drains slowly while ON and refills automatically near a lit diya.
    /// Provides line-of-sight cone check used by GhostAI to freeze the ghost.
    /// </summary>
    public class TorchController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private MobileInput mobileInput;
        [SerializeField] private Light torchLight;
        [SerializeField] private Transform torchAimPivot;
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private Renderer lensRenderer;

        [Header("Battery Settings")]
        [SerializeField] private float maxBattery = 100f;
        [SerializeField] private float drainPerSecond = 2.4f;
        [SerializeField] private float rechargePerSecondNearDiya = 18f;
        [SerializeField] private float baseIntensity = 7.5f;

        [Header("Light Properties")]
        [SerializeField] private float torchRange = 22f;
        [SerializeField] private float torchSpotAngle = 52f;
        [SerializeField] private bool startOn = true;

        private float _battery;
        private bool _isOn;
        private bool _isRecharging;
        private Material _lensMaterialInstance;
        private static readonly Color LensOnColor = new Color(1f, 0.95f, 0.78f, 1f);
        private static readonly Color LensOffColor = new Color(0.18f, 0.18f, 0.2f, 1f);

        public bool IsTorchOn => _isOn && _battery > 0f;
        public float BatteryPercent => maxBattery > 0f ? Mathf.Clamp01(_battery / maxBattery) : 0f;
        public float BatteryValue => _battery;
        public bool IsRecharging => _isRecharging;
        public float TorchRange => torchRange;

        private void Awake()
        {
            _battery = maxBattery;
            _isOn = startOn;

            if (mobileInput == null)
            {
                mobileInput = GetComponent<MobileInput>();
            }

            if (torchLight != null)
            {
                torchLight.range = torchRange;
                torchLight.spotAngle = torchSpotAngle;
                torchLight.intensity = baseIntensity;
                torchLight.enabled = _isOn;
            }

            if (lensRenderer != null)
            {
                _lensMaterialInstance = lensRenderer.material;
            }
        }

        private void Start()
        {
            if (cameraTransform == null && UnityEngine.Camera.main != null)
            {
                cameraTransform = UnityEngine.Camera.main.transform;
            }
            UpdateTorchVisuals(false);
        }

        private void Update()
        {
            // Toggle torch from button or F key
            if (mobileInput != null && mobileInput.ConsumeTorchToggle())
            {
                ToggleTorch();
            }

            // Battery drain / diya recharge
            bool nearDiya = DiyaSafePoint.IsPositionNearLitDiya(transform.position);
            _isRecharging = nearDiya && _battery < maxBattery;

            if (nearDiya)
            {
                _battery = Mathf.Min(maxBattery, _battery + rechargePerSecondNearDiya * Time.deltaTime);
            }
            else if (_isOn)
            {
                _battery = Mathf.Max(0f, _battery - drainPerSecond * Time.deltaTime);
                if (_battery <= 0f)
                {
                    _isOn = false;
                }
            }

            // Aim torch smoothly toward where the camera is looking so aiming at the ghost feels natural
            if (torchAimPivot != null && cameraTransform != null)
            {
                Vector3 aimTarget = cameraTransform.position + cameraTransform.forward * 14f;
                Vector3 dir = aimTarget - torchAimPivot.position;
                if (dir.sqrMagnitude > 0.01f)
                {
                    Quaternion desired = Quaternion.LookRotation(dir.normalized, Vector3.up);
                    torchAimPivot.rotation = Quaternion.Slerp(torchAimPivot.rotation, desired, Time.deltaTime * 14f);
                }
            }

            bool lowBattery = _battery > 0f && _battery < maxBattery * 0.2f;
            UpdateTorchVisuals(lowBattery);
        }

        private void UpdateTorchVisuals(bool lowBattery)
        {
            bool active = IsTorchOn;
            if (torchLight != null)
            {
                torchLight.enabled = active;
                if (active)
                {
                    float flicker = 1f;
                    if (lowBattery)
                    {
                        float noise = Mathf.PerlinNoise(Time.time * 18f, 3.7f);
                        flicker = noise > 0.35f ? 0.9f : 0.2f;
                    }
                    torchLight.intensity = baseIntensity * flicker;
                }
            }

            if (_lensMaterialInstance != null)
            {
                Color c = active ? LensOnColor : LensOffColor;
                if (_lensMaterialInstance.HasProperty("_BaseColor")) _lensMaterialInstance.SetColor("_BaseColor", c);
                if (_lensMaterialInstance.HasProperty("_Color")) _lensMaterialInstance.SetColor("_Color", c);
                if (_lensMaterialInstance.HasProperty("_EmissionColor"))
                {
                    _lensMaterialInstance.SetColor("_EmissionColor", active ? LensOnColor * 2.2f : Color.black);
                }
            }
        }

        public void ToggleTorch()
        {
            if (_isOn)
            {
                _isOn = false;
            }
            else if (_battery > 0.5f)
            {
                _isOn = true;
            }
        }

        public void ResetTorch()
        {
            _battery = maxBattery;
            _isOn = startOn;
            UpdateTorchVisuals(false);
        }

        /// <summary>
        /// Checks whether the torch cone is currently shining directly onto a target
        /// with unobstructed line of sight (walls block torch light).
        /// </summary>
        public bool IsShiningOnTarget(Transform target, float maxDistance, float maxAngleDeg)
        {
            if (!IsTorchOn || torchLight == null || target == null) return false;

            Vector3 origin = torchLight.transform.position;
            Vector3 targetCenter = target.position + Vector3.up * 1.0f;
            Vector3 toTarget = targetCenter - origin;
            float distance = toTarget.magnitude;

            if (distance > Mathf.Min(maxDistance, torchRange)) return false;

            Vector3 dir = toTarget / Mathf.Max(distance, 0.0001f);
            float angle = Vector3.Angle(torchLight.transform.forward, dir);
            if (angle > maxAngleDeg) return false;

            // Check if any solid wall blocks the torch beam
            RaycastHit[] hits = Physics.RaycastAll(origin, dir, distance, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                Transform hitTr = hits[i].transform;
                if (hitTr.IsChildOf(transform)) continue;
                if (hitTr == target || hitTr.IsChildOf(target)) continue;

                // Another solid obstacle (wall/pillar/door) sits between torch and ghost
                return false;
            }

            return true;
        }

        public void ConfigureReferences(MobileInput inputRef, Light lightRef, Transform pivotRef, Transform camRef, Renderer lensRef)
        {
            mobileInput = inputRef;
            torchLight = lightRef;
            torchAimPivot = pivotRef;
            cameraTransform = camRef;
            lensRenderer = lensRef;
        }
    }
}
