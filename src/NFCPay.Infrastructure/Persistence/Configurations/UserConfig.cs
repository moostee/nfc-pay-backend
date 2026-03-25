using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NFCPay.Domain.Entities;
using NFCPay.Domain.Ids;

namespace NFCPay.Infrastructure.Persistence.Configurations;

public sealed class UserConfig : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.ToTable("users");
        b.HasKey(x => x.Id);

        b.Property(x => x.Id)
            .HasConversion(v => v.Value, v => new UserId(v))
            .ValueGeneratedNever();

        b.Property(x => x.Role).IsRequired();
        b.Property(x => x.CreatedAt).IsRequired();
        b.Property(x => x.Email);
        b.Property(x => x.Phone);
    }
}

