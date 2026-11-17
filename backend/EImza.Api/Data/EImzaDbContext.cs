using EImza.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace EImza.Api.Data;

public class EImzaDbContext(DbContextOptions<EImzaDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<CaCertificate> CaCertificates => Set<CaCertificate>();
    public DbSet<Certificate> Certificates => Set<Certificate>();
    public DbSet<Signature> Signatures => Set<Signature>();
    public DbSet<VerificationLog> VerificationLogs => Set<VerificationLog>();
    public DbSet<ActivityLog> ActivityLogs => Set<ActivityLog>();
    public DbSet<AppVersion> AppVersions => Set<AppVersion>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>(e =>
        {
            e.Property(x => x.Role).HasMaxLength(20);
            e.Property(x => x.Status).HasMaxLength(20);
            e.HasIndex(x => x.Username).IsUnique(); // null'lar PostgreSQL'de ayrı sayılır (imzacılarda null)
        });

        b.Entity<Certificate>(e =>
        {
            e.Property(x => x.Status).HasMaxLength(20);
            e.HasIndex(x => x.SerialNumber);
            e.HasOne(x => x.User)
                .WithMany(u => u.Certificates)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Signature>(e =>
        {
            e.Property(x => x.Algorithm).HasMaxLength(40);
            e.HasIndex(x => x.DocumentHash); // doğrulamada hızlı arama
            e.HasOne(x => x.User)
                .WithMany(u => u.Signatures)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Certificate)
                .WithMany(c => c.Signatures)
                .HasForeignKey(x => x.CertificateId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<VerificationLog>(e =>
        {
            e.Property(x => x.Result).HasMaxLength(20);
            e.HasIndex(x => x.DocumentHash);
        });

        b.Entity<ActivityLog>(e =>
        {
            e.Property(x => x.Detail).HasColumnType("jsonb");
            e.HasIndex(x => x.CreatedAt);
        });

        b.Entity<AppVersion>(e =>
        {
            e.HasIndex(x => x.Version).IsUnique();
        });
    }
}
