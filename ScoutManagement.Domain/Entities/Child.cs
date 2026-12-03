namespace ScoutManagement.Domain.Entities
{
    public sealed class Child
    {
        public Guid Id { get; private set; } = Guid.NewGuid();

        public string Name { get; private set; } = string.Empty;

        public string Address { get; private set; } = string.Empty;

        public SchoolStage SchoolStage { get; private set; }

        public DateOnly? DateOfBirth { get; private set; }

        public string? PersonalPhoneNumber { get; private set; }

        public string? GuardianPhoneNumber { get; private set; }

        public string? Notes { get; private set; }

        public Guid StageId { get; private set; }

        public Stage Stage { get; private set; } = null!;

        private Child()
        {
        }

        public Child(
            string name,
            string address,
            SchoolStage schoolStage,
            Guid stageId,
            DateOnly? dateOfBirth = null,
            string? personalPhoneNumber = null,
            string? guardianPhoneNumber = null,
            string? notes = null)
        {
            Update(
                name,
                address,
                schoolStage,
                stageId,
                dateOfBirth,
                personalPhoneNumber,
                guardianPhoneNumber,
                notes);
        }

        public void Update(
            string name,
            string address,
            SchoolStage schoolStage,
            Guid stageId,
            DateOnly? dateOfBirth,
            string? personalPhoneNumber,
            string? guardianPhoneNumber,
            string? notes)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Child name is required.", nameof(name));

            if (string.IsNullOrWhiteSpace(address))
                throw new ArgumentException("Address is required.", nameof(address));

            if (stageId == Guid.Empty)
                throw new ArgumentException("Stage is required.", nameof(stageId));

            if (!Enum.IsDefined(schoolStage))
                throw new ArgumentOutOfRangeException(nameof(schoolStage));

            if (string.IsNullOrWhiteSpace(personalPhoneNumber) &&
                string.IsNullOrWhiteSpace(guardianPhoneNumber))
            {
                throw new ArgumentException(
                    "At least one phone number is required.");
            }

            Name = name.Trim();
            Address = address.Trim();
            SchoolStage = schoolStage;
            StageId = stageId;
            DateOfBirth = dateOfBirth;
            PersonalPhoneNumber = NormalizeOptional(personalPhoneNumber);
            GuardianPhoneNumber = NormalizeOptional(guardianPhoneNumber);
            Notes = NormalizeOptional(notes);
        }

        private static string? NormalizeOptional(string? value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? null
                : value.Trim();
        }
    }

}
