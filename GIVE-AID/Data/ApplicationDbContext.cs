using GiveAid.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<NGO> NGOs { get; set; } = null!;
        public DbSet<Partner> Partners { get; set; } = null!;
        public DbSet<Cause> Causes { get; set; } = null!;
        public DbSet<Donation> Donations { get; set; } = null!;
        public DbSet<Programme> Programmes { get; set; } = null!;
        public DbSet<ProgrammeRegistration> ProgrammeRegistrations { get; set; } = null!;
        public DbSet<GalleryImage> GalleryImages { get; set; } = null!;
        public DbSet<FAQ> FAQs { get; set; } = null!;
        public DbSet<AboutSection> AboutSections { get; set; } = null!;
        public DbSet<TeamMember> TeamMembers { get; set; } = null!;
        public DbSet<Supporter> Supporters { get; set; } = null!;
        public DbSet<Career> Careers { get; set; } = null!;
        public DbSet<ContactMessage> ContactMessages { get; set; } = null!;
        public DbSet<Query> Queries { get; set; } = null!;
        public DbSet<QueryReply> QueryReplies { get; set; } = null!;
        public DbSet<Invite> Invites { get; set; } = null!;
        public DbSet<ChatMessage> ChatMessages { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Unique index for ProgrammeRegistration (Prevent duplicate registrations)
            builder.Entity<ProgrammeRegistration>()
                .HasIndex(pr => new { pr.UserId, pr.ProgrammeId })
                .IsUnique();

            // Configure Delete Behaviors to avoid cascade cycles
            builder.Entity<Donation>()
                .HasOne(d => d.User)
                .WithMany(u => u.Donations)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.Entity<Donation>()
                .HasOne(d => d.Cause)
                .WithMany(c => c.Donations)
                .HasForeignKey(d => d.CauseId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ProgrammeRegistration>()
                .HasOne(pr => pr.User)
                .WithMany(u => u.ProgrammeRegistrations)
                .HasForeignKey(pr => pr.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<ProgrammeRegistration>()
                .HasOne(pr => pr.Programme)
                .WithMany(p => p.Registrations)
                .HasForeignKey(pr => pr.ProgrammeId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Query>()
                .HasOne(q => q.User)
                .WithMany(u => u.Queries)
                .HasForeignKey(q => q.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<QueryReply>()
                .HasOne(qr => qr.Query)
                .WithMany(q => q.Replies)
                .HasForeignKey(qr => qr.QueryId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<QueryReply>()
                .HasOne(qr => qr.AdminUser)
                .WithMany()
                .HasForeignKey(qr => qr.AdminUserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ChatMessage>()
                .HasOne(c => c.Sender)
                .WithMany()
                .HasForeignKey(c => c.SenderId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ChatMessage>()
                .HasOne(c => c.Receiver)
                .WithMany()
                .HasForeignKey(c => c.ReceiverId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
