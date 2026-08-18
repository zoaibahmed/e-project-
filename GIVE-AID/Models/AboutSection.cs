using System;
using System.ComponentModel.DataAnnotations;

namespace GiveAid.Models
{
    public class AboutSection
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string SectionKey { get; set; } = string.Empty; // WhatWeDo, Mission, Achievements, CareerSummary, SupportersSummary

        [Required]
        [StringLength(150)]
        public string Title { get; set; } = string.Empty;

        [StringLength(255)]
        public string? Subtitle { get; set; }

        [Required]
        [StringLength(4000)]
        public string Content { get; set; } = string.Empty;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
