namespace ScoutManagement.Domain.Entities
{
    public sealed class ChildActivity
    {
        public Guid Id { get; private set; } = Guid.NewGuid();

        public Guid SessionId { get; private set; }

        public Guid ChildId { get; private set; }

        public Guid ActivityId { get; private set; }

        public int PointsAwarded { get; private set; }

        public DateTime RecordedAt { get; private set; }

        public Session Session { get; private set; } = null!;

        public Child Child { get; private set; } = null!;

        public Activity Activity { get; private set; } = null!;

        private ChildActivity()
        {
        }

        public ChildActivity(
            Guid sessionId,
            Guid childId,
            Guid activityId,
            int pointsAwarded,
            DateTime recordedAt)
        {
            if (sessionId == Guid.Empty)
                throw new ArgumentException("Session ID cannot be empty.", nameof(sessionId));

            if (childId == Guid.Empty)
                throw new ArgumentException("Child ID cannot be empty.", nameof(childId));

            if (activityId == Guid.Empty)
                throw new ArgumentException("Activity ID cannot be empty.", nameof(activityId));

            if (pointsAwarded <= 0)
                throw new ArgumentOutOfRangeException(
                    nameof(pointsAwarded),
                    "Activity points must be greater than zero.");

            SessionId = sessionId;
            ChildId = childId;
            ActivityId = activityId;
            PointsAwarded = pointsAwarded;
            RecordedAt = recordedAt;
        }
    }
}
