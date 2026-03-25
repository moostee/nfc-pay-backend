using NFCPay.Domain.Enums;
using NFCPay.Domain.Ids;
using NFCPay.Domain.Primitives;

namespace NFCPay.Domain.Entities;

public sealed class User : Entity<UserId>
{
    private User()
    {
    }

    public User(UserId id, UserRole role, DateTimeOffset createdAt, string? email = null, string? phone = null) : base(id)
    {
        Role = role;
        CreatedAt = createdAt;
        Email = email;
        Phone = phone;
    }

    public UserRole Role { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public string? Email { get; private set; }
    public string? Phone { get; private set; }
}

