using GSM.Formatters;
using GSM.Models;
using GSM.Resolvers;
using MessagePack;

namespace GSM.Core
{
    internal class MessagePackFormatter<T> : IResponseFormatter<T>
    {
        public T Deserialize(byte[] buffer)
        {
            var result = MessagePackSerializer.Deserialize<T>(buffer);
            return result;
        }
    }
    internal class GSMResponseResolver : IGSMResponseResolver
    {
        private MessagePackFormatter<LoginResponse> loginResponseJsonFormatter = new MessagePackFormatter<LoginResponse>();
        private MailBoxItemFormatter mailboxFormatter = new MailBoxItemFormatter();
        public IResponseFormatter<LoginResponse> GetLoginResponseFormatter()
        {
            return loginResponseJsonFormatter;
        }

        public IResponseFormatter<MailBoxItem[]> GetMailBoxResponseFormatter()
        {
            return mailboxFormatter;
        }
    }
}
