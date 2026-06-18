using Microsoft.EntityFrameworkCore;

namespace PCStoreManagement.Models
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // Khai báo các bảng dữ liệu sẽ được tạo trong SQL Server
        public DbSet<Category> Categories { get; set; }
        public DbSet<Computer> Computers { get; set; }
        public DbSet<ComputerSerial> ComputerSerials { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Cấu hình ràng buộc duy nhất (Unique) cho số Serial toàn hệ thống
            modelBuilder.Entity<ComputerSerial>()
                .HasIndex(s => s.SerialNumber)
                .IsUnique();
        }
    }
}