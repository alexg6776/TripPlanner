using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace TripPlanner.Models
{
    public class TripParticipant
    {
        public int TripId { get; set; }

        public virtual Trip? Trip { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        public virtual IdentityUser? User { get; set; }

        public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
    }
}
