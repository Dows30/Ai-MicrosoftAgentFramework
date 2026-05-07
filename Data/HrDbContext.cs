using Microsoft.EntityFrameworkCore;

namespace HrConsoleBot.Data;

public class HrDbContext : DbContext
{
    private readonly string _connectionString;

    public HrDbContext(string connectionString)
    {
        _connectionString = connectionString;
    }

    public DbSet<MstEmployee> Employees { get; set; }
    public DbSet<RefPosition> Positions { get; set; }
    public DbSet<RefDepartment> Departments { get; set; }
    public DbSet<LeaveBalanceHeader> LeaveHeaders { get; set; }
    public DbSet<LeaveBalanceDetail> LeaveDetails { get; set; }
    public DbSet<RefLeaveType> LeaveTypes { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            optionsBuilder.UseSqlServer(_connectionString);
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // No keyless entities anymore, but we can configure decimal precision if needed
        modelBuilder.Entity<MstEmployee>()
            .Property(e => e.EmployeeID)
            .HasColumnType("numeric(18, 0)");
    }
}
