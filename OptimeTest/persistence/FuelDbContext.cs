using Microsoft.EntityFrameworkCore;
using OptimeTest.Models;

namespace OptimeTest.persistence;

public class FuelDbContext:DbContext
{
    public FuelDbContext(DbContextOptions<FuelDbContext> opts) : base(opts) { }
    public DbSet<FuelRecord> FuelRecords { get; set; }
}