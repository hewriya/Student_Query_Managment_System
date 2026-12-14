using Microsoft.EntityFrameworkCore;
using SQMS.Models;

namespace SQMS.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users { get; set; } = null!;

        public DbSet<Department> Departments { get; set; } = null!;

        public DbSet<QueryCategory> QueryCategories { get; set; } = null!;

        public DbSet<Query> Queries { get; set; } = null!;

        public DbSet<QueryResponse> QueryResponses { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<User>()
                .Property(user => user.Role)
                .HasConversion<string>();

            modelBuilder.Entity<Query>()
                .Property(query => query.Status)
                .HasConversion<string>();

            modelBuilder.Entity<Query>()
                .Property(query => query.Priority)
                .HasConversion<string>();

            modelBuilder.Entity<User>()
                .HasIndex(user => user.Email)
                .IsUnique();

            // User-to-Department relationship for staff members.
            modelBuilder.Entity<User>()
                .HasOne(user => user.Department)
                .WithMany(department => department.StaffMembers)
                .HasForeignKey(user => user.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);

            // User-to-Query relationship for the student who submitted the query.
            modelBuilder.Entity<Query>()
                .HasOne(query => query.Student)
                .WithMany(user => user.StudentQueries)
                .HasForeignKey(query => query.StudentId)
                .OnDelete(DeleteBehavior.Restrict);

            // User-to-Query relationship for the staff member assigned to the query.
            modelBuilder.Entity<Query>()
                .HasOne(query => query.AssignedStaff)
                .WithMany(user => user.AssignedQueries)
                .HasForeignKey(query => query.AssignedStaffId)
                .OnDelete(DeleteBehavior.Restrict);

            // Department-to-Query relationship.
            modelBuilder.Entity<Query>()
                .HasOne(query => query.Department)
                .WithMany(department => department.Queries)
                .HasForeignKey(query => query.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);

            // QueryCategory-to-Query relationship.
            modelBuilder.Entity<Query>()
                .HasOne(query => query.Category)
                .WithMany(category => category.Queries)
                .HasForeignKey(query => query.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            // Query-to-QueryResponse relationship.
            modelBuilder.Entity<QueryResponse>()
                .HasOne(response => response.Query)
                .WithMany(query => query.Responses)
                .HasForeignKey(response => response.QueryId)
                .OnDelete(DeleteBehavior.Restrict);

            // User-to-QueryResponse relationship for the response author.
            modelBuilder.Entity<QueryResponse>()
                .HasOne(response => response.Responder)
                .WithMany(user => user.QueryResponses)
                .HasForeignKey(response => response.ResponderId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}