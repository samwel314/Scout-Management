namespace ScoutManagement.Domain.Entities
{
    public sealed class Attendance
    {
        public Guid Id { get; private set; } = Guid.NewGuid();

        public Guid SessionId { get; private set; }

        public Guid ChildId { get; private set; }

        public int PointsAwarded { get; private set; }

        public DateTime AttendedAt { get; private set; }

        public Session Session { get; private set; } = null!;

        public Child Child { get; private set; } = null!;

        private Attendance()
        {
        }

        public Attendance(
            Guid sessionId,
            Guid childId,
            int pointsAwarded,
            DateTime attendedAt)
        {
            if (sessionId == Guid.Empty)
                throw new ArgumentException("Session ID cannot be empty.", nameof(sessionId));

            if (childId == Guid.Empty)
                throw new ArgumentException("Child ID cannot be empty.", nameof(childId));

            if (pointsAwarded <= 0)
                throw new ArgumentOutOfRangeException(
                    nameof(pointsAwarded),
                    "Attendance points must be greater than zero.");

            SessionId = sessionId;
            ChildId = childId;
            PointsAwarded = pointsAwarded;
            AttendedAt = attendedAt;
        }
    }
}
