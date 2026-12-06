using System.ComponentModel.DataAnnotations;

namespace TripPlanner.ViewModels
{
    public class TripFormViewModel : IValidatableObject
    {
        public int? Id { get; set; }

        [Required(ErrorMessage = "Titlul călătoriei este obligatoriu.")]
        [StringLength(150, ErrorMessage = "Titlul nu poate depăși 150 de caractere.")]
        [Display(Name = "Titlu")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Destinația este obligatorie.")]
        [StringLength(150, ErrorMessage = "Destinația nu poate depăși 150 de caractere.")]
        [Display(Name = "Destinație")]
        public string Destination { get; set; } = string.Empty;

        [Required(ErrorMessage = "Descrierea este obligatorie.")]
        [StringLength(2000, ErrorMessage = "Descrierea nu poate depăși 2000 de caractere.")]
        [Display(Name = "Descriere")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Data de început este obligatorie.")]
        [DataType(DataType.Date)]
        [Display(Name = "Data de început")]
        public DateTime StartDate { get; set; } = DateTime.Today;

        [Required(ErrorMessage = "Data de sfârșit este obligatorie.")]
        [DataType(DataType.Date)]
        [Display(Name = "Data de sfârșit")]
        public DateTime EndDate { get; set; } = DateTime.Today.AddDays(1);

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
