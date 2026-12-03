using System.ComponentModel;

namespace PsVTBOutService.Models.Common
{
    public enum DeliveryType
    {
        CARD,
        ACCOUNT,
        CASH,
        PHONE,
        PAYMENT,
        QR,
        MOBILE
    }
    public enum CurrencyType : short
    {
        RUB = 1,
        TJS = 2
    }
    public enum StatusType : short
    {
        InProgress = 1,
        Success = 2,
        Failed = 3
    }
    public enum ResultType : short
    {
        NotLiveness = -3,
        Blocked = -2,
        Failed = -1,
        Success = 1,
        SmsNotReceivable = 2,
        SendToRegula = 3,
    }

    public class TransactionStatus
    {
        public readonly string PREPARED_AND_HOLD = "PREPARED_AND_HOLD";
        public readonly string EXECUTE_IN_PROCESS = "EXECUTE_IN_PROCESS";
        public readonly string EXECUTE_SUCCESS = "EXECUTE_SUCCESS";
        public readonly string EXECUTE_ERROR = "EXECUTE_ERROR";
    }
}
