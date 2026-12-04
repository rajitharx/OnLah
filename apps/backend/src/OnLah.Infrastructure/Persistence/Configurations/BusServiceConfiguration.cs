using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnLah.Domain.BusNetwork;

namespace OnLah.Infrastructure.Persistence.Configurations;

internal sealed class BusServiceConfiguration : IEntityTypeConfiguration<BusService>
{
    public void Configure(EntityTypeBuilder<BusService> builder)
    {
        builder.ToTable("BusServices");
        builder.HasKey(s => new { s.ServiceNo, s.Direction });
        builder.Property(s => s.ServiceNo).HasMaxLength(10).IsRequired();
        builder.Property(s => s.Operator).HasMaxLength(10).IsRequired();
        builder.Property(s => s.Category).HasMaxLength(20).IsRequired();
        builder.Property(s => s.OriginCode).HasMaxLength(5).IsRequired();
        builder.Property(s => s.DestinationCode).HasMaxLength(5).IsRequired();
        builder.Property(s => s.AmPeakFreq).HasMaxLength(20);
        builder.Property(s => s.AmOffpeakFreq).HasMaxLength(20);
        builder.Property(s => s.PmPeakFreq).HasMaxLength(20);
        builder.Property(s => s.PmOffpeakFreq).HasMaxLength(20);
        builder.Property(s => s.LoopDesc).HasMaxLength(200);
    }
}
