using System.ComponentModel.DataAnnotations;

namespace ScoutManagement.Web.Models.Sessions
{
    public sealed class OpenSessionRequest
    {
        [Required(ErrorMessage = "Sessions.SectorRequired")]
        public Guid? StageId { get; set; }
    }
}
