using System;
using System.Collections.Generic;
using System.Text;

namespace ScoutManagement.Domain.Entities
{
    public sealed class Stage
    {
        public Guid Id { get; private set; } = Guid.NewGuid();
        public string Name { get; private set; } = string.Empty;
        private Stage()
        {
        }
        public Stage(string name)
        {
            Rename(name);
        }

        public void Rename(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Stage name is required.", nameof(name));
            Name = name.Trim();
        }
    }
}
