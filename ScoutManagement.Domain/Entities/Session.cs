namespace ScoutManagement.Domain.Entities
{
    public sealed class Session
    {
        public Guid Id { get; private set; } = Guid.NewGuid();

        public Guid StageId { get; private set; }

        public DateOnly SessionDate { get; private set; }

        public DateTime StartedAt { get; private set; }

        public DateTime? CompletedAt { get; private set; }

        public SessionStatus Status { get; private set; }

        public Stage Stage { get; private set; } = null!;

        private Session()
        {
        }

        public Session(Guid stageId, DateTime startedAt)
        {
            if (stageId == Guid.Empty)
                throw new ArgumentException("Stage ID cannot be empty.", nameof(stageId));

            StageId = stageId;
            StartedAt = startedAt;
            SessionDate = DateOnly.FromDateTime(startedAt);
            Status = SessionStatus.Running;
        }

        public void Complete(DateTime completedAt)
        {
            if (Status != SessionStatus.Running)
                throw new InvalidOperationException("Only running sessions can be completed.");

            if (completedAt < StartedAt.AddHours(1))
                throw new InvalidOperationException("A session must run for at least one hour.");

            Status = SessionStatus.Completed;
            CompletedAt = completedAt;
        }
    }
}
