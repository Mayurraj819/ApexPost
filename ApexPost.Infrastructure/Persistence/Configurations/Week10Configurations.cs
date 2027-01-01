using ApexPost.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ApexPost.Infrastructure.Persistence.Configurations;

public sealed class IdempotencyKeyConfiguration : IEntityTypeConfiguration<IdempotencyKey>
{
    public void Configure(EntityTypeBuilder<IdempotencyKey> b)
    {
        b.ToTable("IdempotencyKeys");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Actor).HasMaxLength(100);
        b.Property(x => x.RequestHash).HasMaxLength(64).IsUnicode(false);
        b.Property(x => x.ContentType).HasMaxLength(200);
        b.Property(x => x.Location).HasMaxLength(500);
    }
}

public sealed class CounterIntakeConfiguration : IEntityTypeConfiguration<CounterIntake>
{
    public void Configure(EntityTypeBuilder<CounterIntake> b)
    {
        b.ToTable("Intakes");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.HasIndex(x => x.IdempotencyKey).IsUnique();
        b.HasIndex(x => x.TrackingNumber);
        b.Property(x => x.TrackingNumber).HasMaxLength(12).IsUnicode(false);
        b.Property(x => x.Condition).HasMaxLength(20);
        b.Property(x => x.Notes).HasMaxLength(2000);
    }
}
