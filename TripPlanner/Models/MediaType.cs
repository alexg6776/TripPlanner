using System.ComponentModel.DataAnnotations;

namespace TripPlanner.Models
{
    public enum MediaType
    {
        [Display(Name = "Imagine")]
        Image = 0,

        [Display(Name = "Video încărcat")]
        VideoUpload = 1,

        [Display(Name = "Video integrat (Embed)")]
        VideoEmbed = 2
    }
}
