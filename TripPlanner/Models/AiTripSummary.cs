using System.ComponentModel.DataAnnotations;

namespace TripPlanner.Models
{
    public class AiTripSummary
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Conținutul rezumatului este obligatoriu.")]
        public string Content { get; set; } = string.Empty;

        public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;

        [Required]
        public int TripId { get; set; }

        public virtual Trip? Trip { get; set; }
    }
}
