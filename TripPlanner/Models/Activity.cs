using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace TripPlanner.Models
{
    public class Activity : IValidatableObject
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Titlul activității este obligatoriu.")]
        [StringLength(150, ErrorMessage = "Titlul nu poate depăși 150 de caractere.")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Descrierea activității este obligatorie.")]
        [StringLength(2000, ErrorMessage = "Descrierea nu poate depăși 2000 de caractere.")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Statusul activității este obligatoriu.")]
        public ActivityStatus Status { get; set; } = ActivityStatus.Todo;

        [Required(ErrorMessage = "Data de început este obligatorie.")]
        [DataType(DataType.DateTime)]
        public DateTime StartDate { get; set; }

        [Required(ErrorMessage = "Data de finalizare este obligatorie.")]
        [DataType(DataType.DateTime)]
        public DateTime EndDate { get; set; }

        [Required]
        public int TripId { get; set; }

        public virtual Trip? Trip { get; set; }

        public string? AssignedUserId { get; set; }

        public virtual IdentityUser? AssignedUser { get; set; }

        public virtual ICollection<MediaItem> MediaItems { get; set; } = new List<MediaItem>();

        public virtual ICollection<Comment> Comments { get; set; } = new List<Comment>();

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (EndDate <= StartDate)
            {
                yield return new ValidationResult(
                    "Data de finalizare trebuie să fie după data de început.",
                    [nameof(EndDate)]);
            }
        }
    }
}
