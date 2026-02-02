using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DotNetCore.EventBus.Infrastructure.Results
{
    /// <summary>
    /// 结果消息（泛型）
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public class ResultMessage<T> : ResultMessage
    {
        public T Data { get; set; }

        public ResultMessage<T> SetSuccess(T data)
        {
            SetSuccess();
            Data = data;
            return this;
        }

        public new ResultMessage<T> SetFail(string errCode, string msg)
        {
            base.SetFail(errCode, msg);
            return this;
        }

        public new ResultMessage<T> SetFail(string msg)
        {
            base.SetFail(msg);
            return this;
        }
    }

    /// <summary>
    /// 结果消息
    /// </summary>
    public class ResultMessage
    {
        public string Code { get; set; } = "fail";


        public string Msg { get; set; } = "";


        public string Err_Code { get; set; } = "";


        public ResultMessage SetCode(string code)
        {
            Code = code;
            return this;
        }

        public ResultMessage SetMessage(string msg)
        {
            Msg = msg;
            return this;
        }

        public ResultMessage SetSuccess()
        {
            Code = "success";
            Msg = "ok";
            return this;
        }

        public bool IsSuccess()
        {
            return Code == "success";
        }

        public ResultMessage SetFail(string errCode, string msg)
        {
            Code = "fail";
            Msg = msg;
            Err_Code = errCode;
            return this;
        }

        public ResultMessage SetFail(string msg)
        {
            Code = "fail";
            Msg = msg;
            Err_Code = string.Empty;
            return this;
        }
    }
}
