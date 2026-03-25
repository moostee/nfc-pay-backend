using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NFCPay.Application.Abstractions;
using NFCPay.Application.Services;

namespace NFCPay.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services, IConfiguration config)
    {
        services.AddSingleton<IClock, SystemClock>();

        // MVP: HMAC key(s) from config. If absent, generate a stable dev key.
        var keyId = config["Signing:KeyId"] ?? "dev-1";
        var keyMaterial = config["Signing:HmacKeyBase64"];
        byte[] keyBytes;
        if (!string.IsNullOrWhiteSpace(keyMaterial))
        {
            keyBytes = Convert.FromBase64String(keyMaterial);
        }
        else
        {
            keyBytes = System.Text.Encoding.UTF8.GetBytes("nfcpay-dev-key-change-me");
        }

        services.AddSingleton<IPaymentIntentSigner>(sp => new HmacPaymentIntentSigner(new Dictionary<string, byte[]>
        {
            [keyId] = keyBytes
        }));

        services.AddScoped(sp => new PaymentService(
            sp.GetRequiredService<IPaymentIntentRepository>(),
            sp.GetRequiredService<IPaymentAttemptRepository>(),
            sp.GetRequiredService<IWalletRepository>(),
            sp.GetRequiredService<ILedgerRepository>(),
            sp.GetRequiredService<IReplayProtector>(),
            sp.GetRequiredService<IDeviceRepository>(),
            sp.GetRequiredService<IClock>(),
            sp.GetRequiredService<IPaymentIntentSigner>(),
            signingKeyId: keyId));

        return services;
    }
}

