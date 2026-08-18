using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GiveAid.Models
{
    public class QueryReply
    {
        public int Id { get; set; }

        [Required]
        public int QueryId { get; set; }

        [ForeignKey("QueryId")]
        public virtual Query? Query { get; set; }

        [Required]
        public string AdminUserId { get; set; } = string.Empty;

        [ForeignKey("AdminUserId")]
        public virtual ApplicationUser? AdminUser { get; set; }

        [Required]
        [StringLength(2000)]
        public string ReplyMessage { get; set; } = string.Empty;

        public DateTime RepliedAt { get; set; } = DateTime.UtcNow;
    }
}
