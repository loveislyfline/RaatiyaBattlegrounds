using System;
using UnityEngine;
using Raatiya.CameraSystem;
using Raatiya.Player;

namespace Raatiya.Horror
{
    /// <summary>
    /// Controls the recurring 60-second Ghanti (Bell) event:
    /// - Counts down to 0
    /// - Swings the bell tower bell and plays a procedural bell toll
    /// - Flickers all diya lights for 5 seconds
    /// - Notifies HUD ("GHANTI BAJI... JAWAB MAT DENA") and awakens/moves GhostAI
    /// </summary>
    public class GhantiEventManager : MonoBehaviour
    {
        [Header("Event Timing")]
        [SerializeField] private float intervalSeconds = 60f;
        [SerializeField] private float eventDurationSeconds = 5f;

        [Header("Scene References")]
        [SerializeField] private Transform bellPivot;
        [SerializeField] private GhostAI ghostAI;
        [SerializeField] private CameraController cameraController;
        [SerializeField] private MobileInput mobileInput;

        [Header("Audio (Optional — auto-generated if empty)")]
        [SerializeField] private AudioClip customBellClip;
        [SerializeField] private AudioClip customWindClip;
        [Range(0f, 1f)] [SerializeField] private float bellVolume = 0.85f;
        [Range(0f, 1f)] [SerializeField] private float windVolume = 0.18f;

        private AudioSource _bellAudio;
        private AudioSource _windAudio;

        private float _timeRemaining;
        private float _activeTimer;
        private float _bellSwingTimer;
        private Quaternion _bellInitialRot = Quaternion.identity;

        public float TimeRemaining => _timeRemaining;
        public float IntervalSeconds => intervalSeconds;
        public bool IsEventActive => _activeTimer > 0f;
        public int RingCount { get; private set; }

        public event Action<float> OnGhantiRang;
        public event Action OnGhantiEnded;

        private void Awake()
        {
            _timeRemaining = intervalSeconds;

            if (bellPivot != null)
            {
                _bellInitialRot = bellPivot.localRotation;
            }

            // Setup bell AudioSource
            _bellAudio = gameObject.AddComponent<AudioSource>();
            _bellAudio.playOnAwake = false;
            _bellAudio.spatialBlend = 0f; // audible everywhere on map
            _bellAudio.volume = bellVolume;
            _bellAudio.clip = customBellClip != null ? customBellClip : ProceduralAudio.CreateBellClip();

            // Setup subtle night wind loop
            _windAudio = gameObject.AddComponent<AudioSource>();
            _windAudio.playOnAwake = false;
            _windAudio.loop = true;
            _windAudio.spatialBlend = 0f;
            _windAudio.volume = windVolume;
            _windAudio.clip = customWindClip != null ? customWindClip : ProceduralAudio.CreateNightWindClip();
        }

        private void Start()
        {
            if (_windAudio != null && _windAudio.clip != null)
            {
                _windAudio.Play();
            }
        }

        private void Update()
        {
            // Optional quick-test shortcut (G key) for testing in Unity Editor without waiting 60s
            if (mobileInput != null && mobileInput.ConsumeGhantiTest())
            {
                TriggerGhantiNow();
            }

            // Countdown to next ghanti
            if (_activeTimer > 0f)
            {
                _activeTimer -= Time.deltaTime;
                if (_activeTimer <= 0f)
                {
                    _activeTimer = 0f;
                    OnGhantiEnded?.Invoke();
                }
            }
            else
            {
                _timeRemaining -= Time.deltaTime;
                if (_timeRemaining <= 0f)
                {
                    TriggerGhantiNow();
                }
            }

            UpdateBellSwing();
        }

        /// <summary>Triggers the ghanti horror event immediately.</summary>
        public void TriggerGhantiNow()
        {
            RingCount++;
            _activeTimer = eventDurationSeconds;
            _bellSwingTimer = eventDurationSeconds + 1.2f;
            _timeRemaining = intervalSeconds;

            // Play bell toll
            if (_bellAudio != null && _bellAudio.clip != null)
            {
                _bellAudio.Stop();
                _bellAudio.Play();
            }

            // Flicker every diya for 5 seconds
            DiyaSafePoint.TriggerAllDiyasFlicker(eventDurationSeconds);

            // Subtle atmospheric rumble on bell toll
            if (cameraController != null)
            {
                cameraController.TriggerShake(0.14f, 0.55f);
            }

            // Summon / move the ghost to a random dark corner of the haveli
            if (ghostAI != null)
            {
                ghostAI.OnGhantiRang();
            }

            OnGhantiRang?.Invoke(eventDurationSeconds);
        }

        private void UpdateBellSwing()
        {
            if (bellPivot == null) return;

            if (_bellSwingTimer > 0f)
            {
                _bellSwingTimer -= Time.deltaTime;
                float decay = Mathf.Clamp01(_bellSwingTimer / (eventDurationSeconds + 1.2f));
                float swingAngle = Mathf.Sin(Time.time * 7.5f) * 28f * decay;
                bellPivot.localRotation = _bellInitialRot * Quaternion.Euler(swingAngle, 0f, 0f);
            }
            else
            {
                bellPivot.localRotation = Quaternion.Slerp(bellPivot.localRotation, _bellInitialRot, Time.deltaTime * 4f);
            }
        }

        public void ConfigureReferences(Transform bellPivotRef, GhostAI ghostRef, CameraController camRef, MobileInput inputRef)
        {
            bellPivot = bellPivotRef;
            ghostAI = ghostRef;
            cameraController = camRef;
            mobileInput = inputRef;
            if (bellPivot != null)
            {
                _bellInitialRot = bellPivot.localRotation;
            }
        }
    }
}
