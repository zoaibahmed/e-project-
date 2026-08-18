using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GiveAid.Models
{
    public class GalleryImage
    {
        public int Id { get; set; }

        [Required]
        [StringLength(150)]
        public string Title { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Description { get; set; }

        [Required]
        [StringLength(255)]
        [Display(Name = "Image File")]
        public string ImagePath { get; set; } = string.Empty;

        public int? ProgrammeId { get; set; }

        [ForeignKey("ProgrammeId")]
        public virtual Programme? Programme { get; set; }

        [StringLength(50)]
        public string Category { get; set; } = "General";

        public int DisplayOrder { get; set; } = 0;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
