using UnityEngine;
using Raatiya.CameraSystem;
using Raatiya.Player;

namespace Raatiya.Horror
{
    /// <summary>
    /// Simple Season 1 shadow ghost AI:
    /// - Starts dormant inside locked Ward No. 9.
    /// - When the ghanti rings, teleports to a random dark corner of the haveli and hunts the player.
    /// - Freezes immediately while the player's torch light shines directly on it.
    /// - Touches player -> heavy damage, screen shake, red flash, eerie sting sound.
    /// </summary>
    public class GhostAI : MonoBehaviour
    {
        public enum GhostState
        {
            DormantInWard,
            Hunting,
            Frozen
        }

        [Header("Scene References")]
        [SerializeField] private Transform playerTransform;
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private TorchController playerTorch;
        [SerializeField] private CameraController cameraController;
        [SerializeField] private Transform[] darkSpawnPoints;

        [Header("Ghost Movement")]
        [SerializeField] private float moveSpeed = 2.6f;
        [SerializeField] private float turnSpeed = 5f;
        [SerializeField] private float groundY = 0f;

        [Header("Freeze & Attack")]
        [SerializeField] private float freezeMaxDistance = 20f;
        [SerializeField] private float freezeConeAngle = 25f;
        [SerializeField] private float unfreezeDelay = 0.35f;
        [SerializeField] private float attackRange = 1.6f;
        [SerializeField] private float attackDamage = 24f;
        [SerializeField] private float attackCooldown = 1.8f;

        [Header("Audio (Optional — auto-generated if empty)")]
        [SerializeField] private AudioClip customHitClip;
        [SerializeField] private AudioClip customFreezeClip;

        private AudioSource _sfxSource;
        private AudioClip _hitClip;
        private AudioClip _freezeClip;

        private GhostState _state = GhostState.DormantInWard;
        private Vector3 _wardPosition;
        private Quaternion _wardRotation;
        private Vector3 _frozenBasePos;
        private float _unfreezeTimer;
        private float _nextAttackTime;
        private float _lastFreezeSoundTime = -10f;
        private int _lastSpawnIndex = -1;

        public GhostState CurrentState => _state;
        public bool IsFrozen => _state == GhostState.Frozen;
        public bool IsHunting => _state == GhostState.Hunting;

        private void Awake()
        {
            _wardPosition = transform.position;
            _wardRotation = transform.rotation;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;
            _sfxSource.volume = 0.75f;

            _hitClip = customHitClip != null ? customHitClip : ProceduralAudio.CreateGhostHitClip();
            _freezeClip = customFreezeClip != null ? customFreezeClip : ProceduralAudio.CreateGhostFreezeClip();
        }

        private void OnEnable()
        {
            if (playerHealth != null)
            {
                playerHealth.OnRespawned += ResetToWard;
            }
        }

        private void OnDisable()
        {
            if (playerHealth != null)
            {
                playerHealth.OnRespawned -= ResetToWard;
            }
        }

        private void Update()
        {
            if (playerTransform == null) return;

            if (_state == GhostState.DormantInWard)
            {
                // Subtle eerie floating breath inside Ward No. 9
                float bob = Mathf.Sin(Time.time * 1.6f) * 0.06f;
                transform.position = _wardPosition + Vector3.up * bob;
                return;
            }

            if (playerHealth != null && playerHealth.IsDead)
            {
                return;
            }

            // Check if player's torch beam hits the ghost directly
            bool hitByTorch = playerTorch != null &&
                              playerTorch.IsShiningOnTarget(transform, freezeMaxDistance, freezeConeAngle);

            if (hitByTorch)
            {
                if (_state != GhostState.Frozen)
                {
                    _state = GhostState.Frozen;
                    _frozenBasePos = transform.position;

                    if (Time.time - _lastFreezeSoundTime > 1.2f && _freezeClip != null)
                    {
                        _lastFreezeSoundTime = Time.time;
                        _sfxSource.PlayOneShot(_freezeClip, 0.5f);
                    }
                }

                _unfreezeTimer = unfreezeDelay;
                // Subtle shudder while trapped in torch light
                Vector3 jitter = new Vector3(
                    Mathf.Sin(Time.time * 42f) * 0.04f,
                    0f,
                    Mathf.Cos(Time.time * 38f) * 0.04f
                );
                transform.position = _frozenBasePos + jitter;
                return;
            }

            // Brief pause right after torch moves away
            if (_state == GhostState.Frozen)
            {
                _unfreezeTimer -= Time.deltaTime;
                if (_unfreezeTimer > 0f)
                {
                    return;
                }
                _state = GhostState.Hunting;
                transform.position = _frozenBasePos;
            }

            HuntPlayer();
        }

        private void HuntPlayer()
        {
            Vector3 toPlayer = playerTransform.position - transform.position;
            toPlayer.y = 0f;
            float distance = toPlayer.magnitude;

            if (distance > 0.01f)
            {
                Vector3 desiredDir = toPlayer / distance;
                Vector3 moveDir = SteerAroundWalls(desiredDir);

                if (distance > attackRange * 0.72f)
                {
                    Vector3 nextPos = transform.position + moveDir * (moveSpeed * Time.deltaTime);
                    nextPos.y = groundY + Mathf.Sin(Time.time * 2.8f) * 0.08f;
                    transform.position = nextPos;
                }

                Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * turnSpeed);
            }

            // Touch damage check
            if (distance <= attackRange && Time.time >= _nextAttackTime)
            {
                _nextAttackTime = Time.time + attackCooldown;

                if (playerHealth != null)
                {
                    playerHealth.TakeDamage(attackDamage);
                }

                if (cameraController != null)
                {
                    cameraController.TriggerShake(0.32f, 0.45f);
                }

                if (_hitClip != null && _sfxSource != null)
                {
                    _sfxSource.PlayOneShot(_hitClip, 0.85f);
                }
            }
        }

        /// <summary>Simple raycast steering so the ghost smoothly slides around haveli walls/pillars.</summary>
        private Vector3 SteerAroundWalls(Vector3 desiredDir)
        {
            Vector3 origin = transform.position + Vector3.up * 0.9f;
            float checkDist = 1.6f;

            if (!IsBlocked(origin, desiredDir, checkDist))
            {
                return desiredDir;
            }

            float[] angles = { 35f, -35f, 70f, -70f, 105f, -105f };
            for (int i = 0; i < angles.Length; i++)
            {
                Vector3 candidate = Quaternion.Euler(0f, angles[i], 0f) * desiredDir;
                if (!IsBlocked(origin, candidate, checkDist))
                {
                    return candidate.normalized;
                }
            }

            return desiredDir;
        }

        private bool IsBlocked(Vector3 origin, Vector3 dir, float dist)
        {
            RaycastHit[] hits = Physics.RaycastAll(origin, dir, dist, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                Transform tr = hits[i].transform;
                if (tr == transform || tr.IsChildOf(transform)) continue;
                if (playerTransform != null && (tr == playerTransform || tr.IsChildOf(playerTransform))) continue;
                return true;
            }
            return false;
        }

        /// <summary>Called by GhantiEventManager whenever the bell rings.</summary>
        public void OnGhantiRang()
        {
            // Move ghost to a random dark corner of the haveli
            if (darkSpawnPoints != null && darkSpawnPoints.Length > 0)
            {
                int index = Random.Range(0, darkSpawnPoints.Length);
                if (darkSpawnPoints.Length > 1 && index == _lastSpawnIndex)
                {
                    index = (index + 1) % darkSpawnPoints.Length;
                }
                _lastSpawnIndex = index;

                Transform sp = darkSpawnPoints[index];
                if (sp != null)
                {
                    Vector3 pos = sp.position;
                    pos.y = groundY;
                    transform.position = pos;
                }
            }

            _state = GhostState.Hunting;
            _unfreezeTimer = 0f;
            _nextAttackTime = Time.time + 1.0f;
        }

        public void ResetToWard()
        {
            _state = GhostState.DormantInWard;
            transform.SetPositionAndRotation(_wardPosition, _wardRotation);
            _unfreezeTimer = 0f;
        }

        public void ConfigureReferences(
            Transform playerRef,
            PlayerHealth healthRef,
            TorchController torchRef,
            CameraController camRef,
            Transform[] spawnPoints)
        {
            playerTransform = playerRef;
            playerHealth = healthRef;
            playerTorch = torchRef;
            cameraController = camRef;
            darkSpawnPoints = spawnPoints;
        }
    }
}
