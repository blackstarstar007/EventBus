using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DotNetCore.EventBus.Infrastructure.Results
{
    public class ResultData
    {
        protected const string OK = "OK";

        public string Code { get; set; }

        public string Msg { get; set; }

        public ResultData()
        {
            Code = "";
            Msg = "";
        }

        public ResultData SetCodeMsg(string code, string msg)
        {
            Code = code;
            Msg = msg;
            return this;
        }

        public ResultData SetOK(string msg = "")
        {
            return SetCodeMsg("OK", msg);
        }

        public bool IsOK()
        {
            return Code == "OK";
        }
    }
}
