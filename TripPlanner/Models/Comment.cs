using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace TripPlanner.Models
{
    public class Comment
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Comentariul nu poate fi gol.")]
        [StringLength(2000, ErrorMessage = "Comentariul nu poate depăși 2000 de caractere.")]
        public string Content { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [Required]
        public int ActivityId { get; set; }

        public virtual Activity? Activity { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        public virtual IdentityUser? User { get; set; }
    }
}
