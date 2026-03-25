using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NFCPay.Application.Abstractions;
using NFCPay.Infrastructure.Persistence;
using NFCPay.Infrastructure.Repositories;
using NFCPay.Infrastructure.Stores;

namespace NFCPay.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        var connectionString = config.GetConnectionString("Postgres");
        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            services.AddDbContext<NFCPayDbContext>(o => o.UseNpgsql(connectionString));
        }
        else
        {
            // For local/unit usage without Postgres
            services.AddDbContext<NFCPayDbContext>(o => o.UseInMemoryDatabase("nfcpay"));
        }

        services.AddScoped<IPaymentIntentRepository, EfPaymentIntentRepository>();
        services.AddScoped<IPaymentAttemptRepository, EfPaymentAttemptRepository>();
        services.AddScoped<IWalletRepository, EfWalletRepository>();
        services.AddScoped<ILedgerRepository, EfLedgerRepository>();
        services.AddScoped<IDeviceRepository, EfDeviceRepository>();

        services.AddSingleton<IReplayProtector, InMemoryReplayProtector>();
        services.AddSingleton<IIdempotencyStore, InMemoryIdempotencyStore>();

        return services;
    }
}

