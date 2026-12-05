using System.ComponentModel.DataAnnotations;

namespace TripPlanner.Models
{
    public enum ActivityStatus
    {
        [Display(Name = "De făcut")]
        Todo = 0,

        [Display(Name = "În desfășurare")]
        InProgress = 1,

        [Display(Name = "Finalizată")]
        Completed = 2
    }
}
