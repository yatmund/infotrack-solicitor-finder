using InfoTrack.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace InfoTrack.Infrastructure.Persistence;

public sealed class SolicitorDbContext(DbContextOptions<SolicitorDbContext> options) : DbContext(options)
{
    /// <summary>Embedding dimension for the all-MiniLM-L6-v2 model used by semantic search.</summary>
    public const int EmbeddingDimensions = 384;

    public DbSet<SolicitorRecordEntity> Solicitors => Set<SolicitorRecordEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // pgvector: provides the `vector` column type and cosine/L2 distance operators.
        modelBuilder.HasPostgresExtension("vector");

        modelBuilder.Entity<SolicitorRecordEntity>(solicitor =>
        {
            solicitor.ToTable("solicitors");
            solicitor.HasKey(s => s.Id);
            solicitor.Property(s => s.Name).HasMaxLength(512).IsRequired();
            solicitor.Property(s => s.Location).HasMaxLength(256).IsRequired();
            solicitor.Property(s => s.Address).HasMaxLength(1024);
            solicitor.Property(s => s.PhoneNumber).HasMaxLength(64);
            solicitor.Property(s => s.Website).HasMaxLength(1024);
            solicitor.Property(s => s.ProfilePath).HasMaxLength(1024);
            solicitor.Property(s => s.QualityMarks).IsRequired();
            solicitor.Property(s => s.Embedding).HasColumnType($"vector({EmbeddingDimensions})");

            // One row per firm: upsert key.
            solicitor.HasIndex(s => new { s.Location, s.Name }).IsUnique();

            // Approximate nearest-neighbour index for cosine-distance semantic search.
            solicitor.HasIndex(s => s.Embedding)
                .HasMethod("hnsw")
                .HasOperators("vector_cosine_ops");
        });
    }
}
