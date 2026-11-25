using System;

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
        public float hardMinimum;
        public float softMinimum;
        public float preferred;
        public float softMaximum;
        public float hardMaximum;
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
