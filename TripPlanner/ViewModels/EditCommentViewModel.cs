using System.ComponentModel.DataAnnotations;

namespace TripPlanner.ViewModels
{
    public class EditCommentViewModel
    {
        [Required]
        public int Id { get; set; }

        [Required(ErrorMessage = "Comentariul nu poate fi gol.")]
        [StringLength(2000, ErrorMessage = "Comentariul nu poate depăși 2000 de caractere.")]
        public string Content { get; set; } = string.Empty;
    }
}
