using System.ComponentModel.DataAnnotations;

namespace TripPlanner.ViewModels
{
    public class AddCommentViewModel
    {
        [Required]
        public int ActivityId { get; set; }

        [Required(ErrorMessage = "Comentariul nu poate fi gol.")]
        [StringLength(2000, ErrorMessage = "Comentariul nu poate depăși 2000 de caractere.")]
        public string Content { get; set; } = string.Empty;
    }
}
