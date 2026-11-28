using Microsoft.EntityFrameworkCore;
using Domain.Entities;
using Domain.Enums;
using ApplicationEntity = Domain.Entities.Application;

namespace Infrastructure.Data
{
    public class ApplicationContext : DbContext
    {
        public DbSet<Company> Companies { get; set; }
        public DbSet<User> Users { get; set; }

        public DbSet<Cv> Cvs { get; set; }

        public DbSet<Notification> Notifications { get; set; }
        public DbSet<Experience> Experiences { get; set; }
        public DbSet<Education> Educations { get; set; }
        public DbSet<ApplicationEntity> Applications { get; set; }
        public DbSet<ApplicationHistory> ApplicationHistories { get; set; }
        public DbSet<JobOffer> JobOffers { get; set; }

        public ApplicationContext(DbContextOptions<ApplicationContext> options)
            : base(options)
        {
        }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<JobOffer>()
                .Property(j => j.Salary)
                .HasColumnType("decimal(18,2)");

            // Application -> User
            modelBuilder.Entity<ApplicationEntity>()
                .HasOne<User>()
                .WithMany()
                .HasForeignKey(a => a.UserId);

            // Application -> JobOffer
            modelBuilder.Entity<ApplicationEntity>()
                .HasOne<JobOffer>()
                .WithMany()
                .HasForeignKey(a => a.OfferId);

            // ApplicationHistory -> Application
            modelBuilder.Entity<ApplicationHistory>()
                .HasOne<ApplicationEntity>()
                .WithMany()
                .HasForeignKey(h => h.ApplicationId);

            // ApplicationHistory -> User (ChangedByRecruiter)
            modelBuilder.Entity<ApplicationHistory>()
                .HasOne<User>()
                .WithMany()
                .HasForeignKey(h => h.ChangedByRecruiterId)
                .OnDelete(DeleteBehavior.Restrict);

            // Company -> User (CreatedByRecruiter)
            modelBuilder.Entity<Company>()
                .HasOne<User>()
                .WithMany()
                .HasForeignKey(c => c.CreatedByRecruiterId)
                .OnDelete(DeleteBehavior.Restrict);

            // Company -> User (ApprovedByAdmin, nullable)
            modelBuilder.Entity<Company>()
                .HasOne<User>()
                .WithMany()
                .HasForeignKey(c => c.ApprovedByAdminId)
                .OnDelete(DeleteBehavior.Restrict);

            // Cv -> User
            modelBuilder.Entity<Cv>()
                .HasOne<User>()
                .WithMany()
                .HasForeignKey(cv => cv.UserId);

            // Education -> User
            modelBuilder.Entity<Education>()
                .HasOne<User>()
                .WithMany()
                .HasForeignKey(e => e.UserId);

            // Experience -> User
            modelBuilder.Entity<Experience>()
                .HasOne<User>()
                .WithMany()
                .HasForeignKey(e => e.UserId);

            // JobOffer -> Company
            modelBuilder.Entity<JobOffer>()
                .HasOne<Company>()
                .WithMany()
                .HasForeignKey(j => j.CompanyId);

            // JobOffer -> User (CreatedByRecruiter)
            modelBuilder.Entity<JobOffer>()
                .HasOne<User>()
                .WithMany()
                .HasForeignKey(j => j.CreatedByRecruiterId)
                .OnDelete(DeleteBehavior.Restrict);

            // Notification -> User
            modelBuilder.Entity<Notification>()
                .HasOne<User>()
                .WithMany()
                .HasForeignKey(n => n.UserId);

            // Notification -> ApplicationHistory
            modelBuilder.Entity<Notification>()
                .HasOne<ApplicationHistory>()
                .WithMany()
                .HasForeignKey(n => n.ApplicationHistoryId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<User>().HasData(
            new
            {
                Id = 1,
                FirstName = "TestingStudentLastname",
                LastName = "TestingStudentLastname",
                Email = "admin@gmail.com",
                Password = "$2a$11$VllfdJbFyEm1wJEVYwO4c.uEH/s1D4RzAp7xPj65geW400ntJywQC",
                RegistrationDate = new DateTime(2026, 7, 1),
                Status = true,
                Role = UserRole.Admin
            });
        }


    }
}