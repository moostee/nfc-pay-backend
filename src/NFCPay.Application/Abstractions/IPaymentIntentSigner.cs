namespace NFCPay.Application.Abstractions;

public interface IPaymentIntentSigner
{
    string Sign(string payloadBase64Url, string keyId);
    bool Verify(string payloadBase64Url, string signatureBase64Url, string keyId);
}

