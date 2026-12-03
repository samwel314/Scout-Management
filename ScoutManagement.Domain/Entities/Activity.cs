namespace ScoutManagement.Domain.Entities
{
    public sealed class Activity
    {
        public Guid Id { get; private set; } = Guid.NewGuid();

        public string Name { get; private set; } = string.Empty;

        public int Points { get; private set; }

        public bool IsActive { get; private set; } = true;

        private Activity()
        {
        }

        public Activity(string name, int points)
        {
            Update(name, points);
        }

        public void Update(string name, int points)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Activity name is required.", nameof(name));

            if (name.Length > 100)
                throw new ArgumentException("Activity name cannot exceed 100 characters.", nameof(name));

            if (points <= 0)
                throw new ArgumentOutOfRangeException(nameof(points), "Activity points must be greater than zero.");

            Name = name.Trim();
            Points = points;
        }

        public void Deactivate()
        {
            IsActive = false;
        }

        public void Activate()
        {
            IsActive = true;
        }
    }

}
