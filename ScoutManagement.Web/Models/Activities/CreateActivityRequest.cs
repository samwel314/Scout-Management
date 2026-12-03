using System.ComponentModel.DataAnnotations;

namespace ScoutManagement.Web.Models.Activities
{
    public sealed class CreateActivityRequest
    {
        [Required(ErrorMessage = "Activities.NameRequired")]
        [StringLength(100, ErrorMessage = "Activities.NameMaxLength")]
        public string Name { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "Activities.PointsRange")]
        public int Points { get; set; }
    }
}
