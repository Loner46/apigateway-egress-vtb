using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Vasl.OutService.Core.Models
{
    public class PSRequest
    {
        public int Id { get; set; }

        public int IncomePartnerId { get; set; }

        public string CallsigNumber { get; set; }

        public decimal Amount { get; set; }

        public decimal AmountTJS { get; set; }

        public string ServiceId { get; set; }

        public string ProviderId { get; set; }

        public string? AdditionalField { get; set; }

        public string? Region { get; set; }

        public string GateWay { get; set; }

        public int LocalServiceId { get; set; }

        public string? PartnerTransactionId { get; set; }

        public DateTime CreatedDate { get; set; }
        public string? Key { get; set; }

        public List<Param>? Params { get; set; }

        public Param GetParamsByName(string CommentName, List<Param> ParamsList)
        {
            string CommentName2 = CommentName;
            var @params = new Param();
            return ParamsList.Where((Param a) => a.Comment == CommentName2).FirstOrDefault();
        }
    }

    public class Param
    {
        public string Comment { get; set; }
        public string Values { get; set; }
    }
}
