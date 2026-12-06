using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace TripPlanner.Models
{
    public class Trip : IValidatableObject
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Titlul călătoriei este obligatoriu.")]
        [StringLength(150, ErrorMessage = "Titlul nu poate depăși 150 de caractere.")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Destinația este obligatorie.")]
        [StringLength(150, ErrorMessage = "Destinația nu poate depăși 150 de caractere.")]
        public string Destination { get; set; } = string.Empty;

        [Required(ErrorMessage = "Descrierea este obligatorie.")]
        [StringLength(2000, ErrorMessage = "Descrierea nu poate depăși 2000 de caractere.")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Data de început este obligatorie.")]
        [DataType(DataType.Date)]
        public DateTime StartDate { get; set; }

        [Required(ErrorMessage = "Data de sfârșit este obligatorie.")]
        [DataType(DataType.Date)]
        public DateTime EndDate { get; set; }

        [Required]
        public string OrganizerId { get; set; } = string.Empty;

        public virtual IdentityUser? Organizer { get; set; }

        public virtual ICollection<TripParticipant> Participants { get; set; } = new List<TripParticipant>();

        public virtual ICollection<Activity> Activities { get; set; } = new List<Activity>();

        public virtual ICollection<AiTripSummary> AiSummaries { get; set; } = new List<AiTripSummary>();

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (EndDate.Date < StartDate.Date)
            {
                yield return new ValidationResult(
                    "Data de sfârșit nu poate fi înaintea datei de început.",
                    [nameof(EndDate)]);
            }
        }
    }
}
