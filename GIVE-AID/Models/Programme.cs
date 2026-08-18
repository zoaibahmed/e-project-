using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GiveAid.Models
{
    public class Programme
    {
        public int Id { get; set; }

        [Required]
        [StringLength(150)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [Display(Name = "NGO Partner")]
        public int NGOId { get; set; }

        [ForeignKey("NGOId")]
        public virtual NGO? NGO { get; set; }

        [Required]
        [StringLength(50)]
        public string Category { get; set; } = string.Empty; // Education, Healthcare, Children, Women, Youth, Elderly, Disabled, Emergency Relief, Community Development

        [Required]
        [StringLength(3000)]
        public string Description { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.DateTime)]
        [Display(Name = "Start Date")]
        public DateTime StartDate { get; set; }

        [Required]
        [DataType(DataType.DateTime)]
        [Display(Name = "End Date")]
        public DateTime EndDate { get; set; }

        [Required]
        [StringLength(200)]
        public string Location { get; set; } = string.Empty;

        [Range(1, 10000)]
        [Display(Name = "Max Participants")]
        public int MaxParticipants { get; set; } = 100;

        [StringLength(255)]
        [Display(Name = "Banner Image")]
        public string? ImagePath { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation
        public virtual ICollection<ProgrammeRegistration> Registrations { get; set; } = new List<ProgrammeRegistration>();
        public virtual ICollection<GalleryImage> GalleryImages { get; set; } = new List<GalleryImage>();
    }
}
