using System.ComponentModel.DataAnnotations;

namespace TripPlanner.Models
{
    public class MediaItem
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public MediaType MediaType { get; set; }

        [Required(ErrorMessage = "Calea sau URL-ul media este obligatoriu.")]
        [StringLength(500, ErrorMessage = "Calea sau URL-ul nu poate depăși 500 de caractere.")]
        public string UrlOrPath { get; set; } = string.Empty;

        [Required]
        public int ActivityId { get; set; }

        public virtual Activity? Activity { get; set; }
    }
}
