using System.ComponentModel.DataAnnotations;

namespace ScoutManagement.Web.Models.Stages
{
    public sealed class UpdateStageRequest
    {
        [Required(ErrorMessage = "SectorNameRequired")]
        [StringLength(100, ErrorMessage = "SectorNameMaxLength")]
        [RegularExpression(
           @"^[\u0621-\u063A\u0641-\u064A]+(?: [\u0621-\u063A\u0641-\u064A]+)*$" , 
            ErrorMessage = "SectorNameArabicOnly")]
        public string Name { get; set; } = string.Empty;
    }
}
