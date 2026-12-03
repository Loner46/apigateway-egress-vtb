namespace Vasl.OutService.Core.Enums;

/// <summary>Результат операции по протоколу Vasl.</summary>
public enum VaslResult
{
    Fail = -1,
    Success = 1
}

/// <summary>Статус транзакции по протоколу Vasl (checkpaymentstatus).</summary>
public enum VaslTransactionStatus
{
    InProcess = 1,
    Success = 2,
    Canceled = 3
}
