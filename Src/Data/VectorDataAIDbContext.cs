using Microsoft.EntityFrameworkCore;
using VectorDataAI.Models;

namespace VectorDataAI.Data;

public class VectorDataAIDbContext : DbContext
{
    public VectorDataAIDbContext(DbContextOptions options) 
        : base(options)
    {
    }

    protected VectorDataAIDbContext()
    {
    }

    public DbSet<CloudService> CloudServices { get; set; }
}