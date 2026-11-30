using System;
using UnityEngine;

namespace Eva.PersonalSpace
{
    public enum PersonalSpaceMotion
    {
        Hold,
        Retreat,
        Approach
    }

    [Serializable]
    public struct PersonalSpaceDistances
    {
        [Tooltip("Below this distance (m), EVA starts retreating immediately.")]
        public float hardMinimum;
        [Tooltip("Below this distance (m), EVA retreats if you stay this close for the reaction delay.")]
        public float softMinimum;
        [Tooltip("Target distance (m). EVA stops approaching or retreating when it reaches this distance.")]
        public float preferred;
        [Tooltip("Above this distance (m), EVA approaches if you stay this far away for the reaction delay.")]
        public float softMaximum;
        [Tooltip("Above this distance (m), EVA starts approaching immediately.")]
        public float hardMaximum;
        [Tooltip("Time in seconds you must remain outside a soft threshold before EVA reacts. Hard thresholds are immediate.")]
        public float reactionDelay;

        public static PersonalSpaceDistances Default => new PersonalSpaceDistances
        {
            hardMinimum = 0.8f,
            softMinimum = 1.2f,
            preferred = 1.6f,
            softMaximum = 2.0f,
            hardMaximum = 3.5f,
            reactionDelay = 0.4f
        };

        internal PersonalSpaceDistances Ordered()
        {
            var distances = this;
            distances.hardMinimum = Math.Max(0f, hardMinimum);
            distances.softMinimum = Math.Max(distances.hardMinimum, softMinimum);
            distances.preferred = Math.Max(distances.softMinimum, preferred);
            distances.softMaximum = Math.Max(distances.preferred, softMaximum);
            distances.hardMaximum = Math.Max(distances.softMaximum, hardMaximum);
            distances.reactionDelay = Math.Max(0f, reactionDelay);
            return distances;
        }
    }

    [Serializable]
    public struct PersonalSpaceProfile
    {
        [Tooltip("Distance thresholds, preferred distance and reaction delay for this profile.")]
        public PersonalSpaceDistances distances;
        [Tooltip("EVA's movement speed toward you, in metres per second.")]
        public float approachSpeed;
        [Tooltip("EVA's movement speed away from you, in metres per second.")]
        public float retreatSpeed;

        public PersonalSpaceProfile(PersonalSpaceDistances distances, float approachSpeed, float retreatSpeed)
        {
            this.distances = distances;
            this.approachSpeed = approachSpeed;
            this.retreatSpeed = retreatSpeed;
        }

        public PersonalSpaceProfile Normalized()
        {
            return new PersonalSpaceProfile(distances.Ordered(),
                Math.Max(0f, approachSpeed), Math.Max(0f, retreatSpeed));
        }
    }

    internal sealed class PersonalSpacePolicy
    {
        internal PersonalSpaceMotion Motion { get; private set; }

        private PersonalSpaceMotion pending;
        private float timeOutsideComfortZone;

        internal PersonalSpaceMotion Step(
            float distance, float deltaTime, PersonalSpaceDistances distances)
        {
            if (distance < distances.hardMinimum)
            {
                Reset();
                return Motion = PersonalSpaceMotion.Retreat;
            }

            if (distance > distances.hardMaximum)
            {
                Reset();
                return Motion = PersonalSpaceMotion.Approach;
            }

            if (Motion == PersonalSpaceMotion.Retreat && distance < distances.preferred)
                return Motion;
            if (Motion == PersonalSpaceMotion.Approach &&
                distance > distances.preferred)
                return Motion; ;

            Motion = PersonalSpaceMotion.Hold;
            var wanted = PersonalSpaceMotion.Hold;
            if (distance < distances.softMinimum)
                wanted = PersonalSpaceMotion.Retreat;
            else if (distance > distances.softMaximum)
                wanted = PersonalSpaceMotion.Approach;

            if (wanted == PersonalSpaceMotion.Hold)
            {
                Reset();
                return Motion;
            }

            if (pending != wanted)
            {
                pending = wanted;
                timeOutsideComfortZone = 0f;
            }

            timeOutsideComfortZone += deltaTime;
            if (timeOutsideComfortZone >= distances.reactionDelay)
            {
                Reset();
                Motion = wanted;
            }

            return Motion;
        }

        internal void Reset()
        {
            Motion = PersonalSpaceMotion.Hold;
            pending = PersonalSpaceMotion.Hold;
            timeOutsideComfortZone = 0f;
        }
    }
}
