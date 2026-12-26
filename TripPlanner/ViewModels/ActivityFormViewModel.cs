using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using TripPlanner.Models;
using TripPlanner.Validation;

namespace TripPlanner.ViewModels
{
    public class ActivityFormViewModel
    {
        public int Id { get; set; }

        [Required]
        public int TripId { get; set; }

        public string? TripTitle { get; set; }

        [Required(ErrorMessage = "Titlul activității este obligatoriu.")]
        [StringLength(150, ErrorMessage = "Titlul nu poate depăși 150 de caractere.")]
        [Display(Name = "Titlu")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Descrierea activității este obligatorie.")]
        [StringLength(2000, ErrorMessage = "Descrierea nu poate depăși 2000 de caractere.")]
        [Display(Name = "Descriere")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Statusul activității este obligatoriu.")]
        [Display(Name = "Status")]
        public ActivityStatus Status { get; set; } = ActivityStatus.Todo;

        [Required(ErrorMessage = "Data de început este obligatorie.")]
        [DataType(DataType.DateTime)]
        [Display(Name = "Data de început")]
        public DateTime StartDate { get; set; }

        [Required(ErrorMessage = "Data de finalizare este obligatorie.")]
        [DataType(DataType.DateTime)]
        [Display(Name = "Data de finalizare")]
        [DateAfter(nameof(StartDate), AllowEqual = false, ErrorMessage = "Data de finalizare trebuie să fie după data de început.")]
        public DateTime EndDate { get; set; }

        [Display(Name = "Responsabil (opțional)")]
        public string? AssignedUserId { get; set; }

        public List<SelectListItem> AvailableParticipants { get; set; } = new();
    }
}
