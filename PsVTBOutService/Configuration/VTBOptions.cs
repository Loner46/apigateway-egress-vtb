namespace PsVTBOutService.Configuration;

/// <summary>Настройки подключения к VTB API.</summary>
public class VTBOptions
{
    public string BaseUrl { get; set; }
    public string BaseUrlSecured { get; set; }
    public string TokenUrl { get; set; }
    public required string ClientId { get; set; }
    public required string ClientSecret { get; set; }
    public required string ServiceId { get; set; }
    public required string XIBMClientId { get; set; }
    public bool UseEncryption { get; set; }
    public required int ExpireCacheTimeSeconds { get; set; }
    public required int ExpireRedisCacheTimeSeconds { get; set; }
    public List<CertificateOptions> AuthCertificates { get; set; } = new();
    public List<CertificateOptions> ApiBaseCertificates { get; set; } = new();
    public string PartnerPublicKeyPath { get; set; } = string.Empty; // .pfx с публичным ключом партнёра
    public string BankPrivateKeyPath { get; set; } = string.Empty; // .cer / .pem приватный ключ Банка
}

public class CertificateOptions
{
    public string Crt { get; set; } = string.Empty;
    public string SubcaSSLRSA2024 { get; set; } = string.Empty;
    public string CrtPath { get; set; } = string.Empty;
    public string SubcaSSLRSA2024Path { get; set; } = string.Empty;
}
