using UnityEngine;

namespace Eva.PersonalSpace
{
    [AddComponentMenu("EVA/Personal Space Controller")]
    [DisallowMultipleComponent]
    public sealed class PersonalSpaceController : MonoBehaviour
    {
        [Tooltip("Uses the active Main Camera when no target is assigned.")]
        [SerializeField] private Transform userPosition;

        [Header("Default distances in metres")]
        [Tooltip("Distance thresholds, preferred distance and reaction delay used for Neutral.")]
        [SerializeField] private PersonalSpaceDistances distances = PersonalSpaceDistances.Default;

        [Header("Movement")]
        [Tooltip("EVA's movement speed toward you, in metres per second.")]
        [Min(0f), SerializeField] private float approachSpeed = 0.7f;
        [Tooltip("EVA's movement speed away from you, in metres per second.")]
        [Min(0f), SerializeField] private float retreatSpeed = 0.85f;
        [Tooltip("Only colliders on these layers can stop a step.")]
        [SerializeField] private LayerMask obstacleLayers = Physics.DefaultRaycastLayers;

        private const float ArrivalTolerance = 0.001f;
        private const float Clearance = 0.025f;
        private const float CapsuleRadius = 0.22f;

        private readonly PersonalSpacePolicy policy = new PersonalSpacePolicy();
        private readonly RaycastHit[] obstacleHits = new RaycastHit[16];
        private Transform lastTarget;
        private Vector3 lastAway;
        private bool interactionActive = true;
        private PersonalSpaceProfile? profileOverride;

        public float CurrentDistance { get; private set; } = float.NaN;
        public PersonalSpaceMotion CurrentMotion => policy.Motion;
        public bool ObstacleAhead { get; private set; }

        public void SetProfileOverride(PersonalSpaceProfile? profile)
        {
            profileOverride = profile?.Normalized();
        }

        public void SetInteractionActive(bool active)
        {
            interactionActive = active;
            if (!active)
                ResetMotion();
        }

        private void LateUpdate()
        {
            var target = ResolveTarget();
            if (!interactionActive || target == null || target == transform || target.IsChildOf(transform))
            {
                ResetMotion();
                CurrentDistance = float.NaN;
                return;
            }

            if (lastTarget != target)
            {
                ResetMotion();
                lastTarget = target;
            }

            Vector3 away = transform.position - target.position;
            away.y = 0f;
            CurrentDistance = away.magnitude;
            if (CurrentDistance > ArrivalTolerance)
                lastAway = away / CurrentDistance;

            PersonalSpaceDistances limits = profileOverride?.distances ?? distances.Ordered();
            PersonalSpaceMotion motion = policy.Step(CurrentDistance, Time.deltaTime, limits);
            if (motion == PersonalSpaceMotion.Hold)
            {
                ObstacleAhead = false;
                return;
            }

            bool retreat = motion == PersonalSpaceMotion.Retreat;
            Vector3 direction = lastAway;
            if (direction == Vector3.zero)
            {
                direction = Vector3.ProjectOnPlane(-transform.forward, Vector3.up).normalized;
                if (direction == Vector3.zero)
                    direction = Vector3.back;
            }

            if (!retreat)
                direction = -direction;

            float remaining = Mathf.Abs(limits.preferred - CurrentDistance);
            float speed = retreat
                ? profileOverride?.retreatSpeed ?? retreatSpeed
                : profileOverride?.approachSpeed ?? approachSpeed;
            float requested = Mathf.Min(remaining, speed * Time.deltaTime);
            float allowed = LimitStep(target, direction, requested);
            ObstacleAhead = allowed < requested;
            transform.position += direction * allowed;
            CurrentDistance = Vector3.ProjectOnPlane(transform.position - target.position, Vector3.up).magnitude;

            if (!ObstacleAhead && Mathf.Abs(CurrentDistance - limits.preferred) <= ArrivalTolerance)
                policy.Reset();
        }

        private Transform ResolveTarget()
        {
            if (userPosition != null)
                return userPosition.gameObject.activeInHierarchy ? userPosition : null;

            Camera camera = Camera.main;
            return camera != null ? camera.transform : null;
        }

        private float LimitStep(Transform target, Vector3 direction, float requested)
        {
            if (requested <= 0f || obstacleLayers.value == 0)
                return requested;

            Vector3 start = transform.position + Vector3.up * 0.32f;
            Vector3 end = transform.position + Vector3.up * 1.4f;
            int hitCount = Physics.CapsuleCastNonAlloc(start, end, CapsuleRadius, direction,
                obstacleHits, requested + Clearance, obstacleLayers, QueryTriggerInteraction.Ignore);

            // An overflowing buffer may omit the closest obstacle.
            if (hitCount == obstacleHits.Length)
                return 0f;

            float allowed = requested;
            for (int i = 0; i < hitCount; i++)
            {
                Transform hit = obstacleHits[i].transform;
                if (hit == null || hit == transform || hit.IsChildOf(transform) ||
                    hit == target || hit.IsChildOf(target))
                    continue;

                allowed = Mathf.Min(allowed, Mathf.Max(0f, obstacleHits[i].distance - Clearance));
            }

            return allowed;
        }

        private void OnDisable()
        {
            ResetMotion();
            CurrentDistance = float.NaN;
        }

        private void ResetMotion()
        {
            policy.Reset();
            lastTarget = null;
            lastAway = Vector3.zero;
            ObstacleAhead = false;
        }

        private void OnValidate()
        {
            distances = distances.Ordered();
        }
    }
}
