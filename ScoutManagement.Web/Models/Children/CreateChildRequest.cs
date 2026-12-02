
using System.ComponentModel.DataAnnotations;
using ScoutManagement.Domain.Entities;

namespace ScoutManagement.Web.Models.Children;

public sealed class CreateChildRequest : IValidatableObject
{
    [Required(ErrorMessage = "Children.NameRequired")]
    [StringLength(150, ErrorMessage = "Children.NameMaxLength")]
    [RegularExpression(
        @"^\s*\S+(?:\s+\S+){2,3}\s*$",
        ErrorMessage = "Children.NameFullName")]
    public string Name { get; set; } = string.Empty;
    //[Required (ErrorMessage = "Children.StageRequired")]
    public Guid StageId { get; set; }

    [Required(ErrorMessage = "Children.AddressRequired")]
    public string Address { get; set; } = string.Empty;

    [EnumDataType(
        typeof(SchoolStage),
        ErrorMessage = "Children.SchoolStageRequired")]
    public SchoolStage SchoolStage { get; set; }

    public DateTime? DateOfBirth { get; set; }

    [RegularExpression(
        @"^01[0125]\d{8}$",
        ErrorMessage = "Children.PersonalPhoneInvalid")]
    public string? PersonalPhoneNumber { get; set; }

    [RegularExpression(
        @"^01[0125]\d{8}$",
        ErrorMessage = "Children.GuardianPhoneInvalid")]
    public string? GuardianPhoneNumber { get; set; }

    public string? Notes { get; set; }

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (StageId == Guid.Empty)
        {
            yield return new ValidationResult(
                "Children.StageRequired",
                [nameof(StageId)]);
        }

        if (DateOfBirth.HasValue &&
            DateOfBirth.Value.Date > DateTime.Today)
        {
            yield return new ValidationResult(
                "Children.DateOfBirthFuture",
                [nameof(DateOfBirth)]);
        }

        if (string.IsNullOrWhiteSpace(PersonalPhoneNumber) &&
            string.IsNullOrWhiteSpace(GuardianPhoneNumber))
        {
            yield return new ValidationResult(
                "Children.PhoneRequired",
                [
                    nameof(PersonalPhoneNumber),
                    nameof(GuardianPhoneNumber)
                ]);
        }
    }
}
