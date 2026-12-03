namespace Vasl.OutService.Core.Configuration;

/// <summary>Настройки ядра out-сервиса (аутентификация Vasl, маршрутизация).</summary>
public sealed class VaslOutServiceOptions
{
    public const string SectionName = "VaslOutService";

    /// <summary>Секретные ключи партнёров: partnerId → secret_key (для проверки подписи Key).</summary>
    public Dictionary<int, string> PartnerSecrets { get; set; } = new();

    /// <summary>Префикс маршрута для эндпоинтов (по умолчанию пусто → /checkaccount, /pay, ...).</summary>
    public string RoutePrefix { get; set; } = string.Empty;

    /// <summary>Проверять подпись Key. Отключать только для локальной отладки.</summary>
    public bool ValidateSignature { get; set; } = true;
}
