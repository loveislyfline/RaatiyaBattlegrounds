using UnityEngine;
using Raatiya.Player;

namespace Raatiya.CameraSystem
{
    /// <summary>
    /// Smooth PUBG Mobile-style third-person over-the-shoulder camera.
    /// Prevents clipping inside walls using SphereCast collision and supports screen shake.
    /// </summary>
    public class CameraController : MonoBehaviour
    {
        [Header("Target & Input")]
        [SerializeField] private Transform target;
        [SerializeField] private PlayerMovement playerMovement;
        [SerializeField] private MobileInput mobileInput;

        [Header("TPP Framing")]
        [SerializeField] private float distance = 4.6f;
        [SerializeField] private float minDistance = 1.0f;
        [SerializeField] private float shoulderRightOffset = 0.65f;
        [SerializeField] private float fallbackPivotHeight = 1.55f;

        [Header("Rotation & Damping")]
        [SerializeField] private float yaw = 0f;
        [SerializeField] private float pitch = 14f;
        [SerializeField] private float minPitch = -32f;
        [SerializeField] private float maxPitch = 62f;
        [SerializeField] private float lookSmoothing = 14f;
        [SerializeField] private float followSmoothTime = 0.08f;

        [Header("Wall Collision")]
        [SerializeField] private float collisionRadius = 0.28f;
        [SerializeField] private float wallPadding = 0.2f;

        private float _smoothYaw;
        private float _smoothPitch;
        private Vector3 _currentPivot;
        private Vector3 _pivotVelocity;
        private float _currentDistance;

        private float _shakeIntensity;
        private float _shakeTimeRemaining;
        private float _shakeDuration = 0.01f;

        private void Start()
        {
            _smoothYaw = yaw;
            _smoothPitch = pitch;
            _currentDistance = distance;

            if (target != null)
            {
                _currentPivot = GetPivotPosition();
            }
        }

        private void LateUpdate()
        {
            if (target == null) return;

            // 1. Read look input from touch drag pad or PC locked mouse
            if (mobileInput != null)
            {
                Vector2 lookDelta = mobileInput.ConsumeLookDelta();
                yaw += lookDelta.x;
                pitch -= lookDelta.y;
                pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
            }

            // Smooth yaw and pitch damping
            _smoothYaw = Mathf.LerpAngle(_smoothYaw, yaw, Time.deltaTime * lookSmoothing);
            _smoothPitch = Mathf.Lerp(_smoothPitch, pitch, Time.deltaTime * lookSmoothing);

            Quaternion camRotation = Quaternion.Euler(_smoothPitch, _smoothYaw, 0f);

            // 2. Smoothly follow shoulder pivot behind character
            Vector3 desiredPivot = GetPivotPosition();
            _currentPivot = Vector3.SmoothDamp(_currentPivot, desiredPivot, ref _pivotVelocity, followSmoothTime);

            Vector3 shoulderOffset = camRotation * new Vector3(shoulderRightOffset, 0f, 0f);
            Vector3 pivotWithShoulder = _currentPivot + shoulderOffset;

            // Check shoulder offset itself doesn't push camera pivot into a wall
            Vector3 shoulderDir = shoulderOffset;
            if (shoulderDir.sqrMagnitude > 0.0001f)
            {
                float shoulderDist = shoulderDir.magnitude;
                if (TryGetClosestWallHit(_currentPivot, shoulderDir.normalized, shoulderDist, out float hitDist))
                {
                    pivotWithShoulder = _currentPivot + shoulderDir.normalized * Mathf.Max(0f, hitDist - wallPadding);
                }
            }

            // 3. Back camera off & prevent going inside walls using SphereCast
            Vector3 desiredBackDir = camRotation * Vector3.back;
            float targetDistance = distance;

            if (TryGetClosestWallHit(pivotWithShoulder, desiredBackDir, distance, out float wallDist))
            {
                targetDistance = Mathf.Clamp(wallDist - wallPadding, minDistance, distance);
            }

            // Pull in quickly on collision, drift back smoothly when clear
            float distSpeed = targetDistance < _currentDistance ? 22f : 8f;
            _currentDistance = Mathf.Lerp(_currentDistance, targetDistance, Time.deltaTime * distSpeed);

            Vector3 finalPos = pivotWithShoulder + desiredBackDir * _currentDistance;

            // 4. Apply screen shake (ghost hit / bell toll)
            if (_shakeTimeRemaining > 0f)
            {
                _shakeTimeRemaining -= Time.deltaTime;
                float fade = Mathf.Clamp01(_shakeTimeRemaining / _shakeDuration);
                Vector3 shakeOffset = Random.insideUnitSphere * (_shakeIntensity * fade);
                finalPos += shakeOffset;
            }

            transform.SetPositionAndRotation(finalPos, camRotation);
        }

        private Vector3 GetPivotPosition()
        {
            float height = playerMovement != null ? playerMovement.CurrentEyeHeight : fallbackPivotHeight;
            return target.position + Vector3.up * height;
        }

        private bool TryGetClosestWallHit(Vector3 origin, Vector3 direction, float maxDist, out float closestDistance)
        {
            closestDistance = maxDist;
            bool found = false;

            RaycastHit[] hits = Physics.SphereCastAll(
                origin,
                collisionRadius,
                direction,
                maxDist,
                ~0,
                QueryTriggerInteraction.Ignore
            );

            for (int i = 0; i < hits.Length; i++)
            {
                Transform hitTr = hits[i].transform;
                // Ignore the player's own colliders
                if (target != null && (hitTr == target || hitTr.IsChildOf(target)))
                {
                    continue;
                }

                if (hits[i].distance > 0.01f && hits[i].distance < closestDistance)
                {
                    closestDistance = hits[i].distance;
                    found = true;
                }
            }

            return found;
        }

        /// <summary>Triggers temporary camera shake for horror hits and bell tolls.</summary>
        public void TriggerShake(float intensity, float duration)
        {
            _shakeIntensity = Mathf.Max(_shakeIntensity, intensity);
            _shakeDuration = Mathf.Max(0.05f, duration);
            _shakeTimeRemaining = Mathf.Max(_shakeTimeRemaining, duration);
        }

        public void SetInitialYaw(float newYaw)
        {
            yaw = newYaw;
            _smoothYaw = newYaw;
        }

        public void ConfigureReferences(Transform targetRef, PlayerMovement movementRef, MobileInput inputRef)
        {
            target = targetRef;
            playerMovement = movementRef;
            mobileInput = inputRef;
        }
    }
}
