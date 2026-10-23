using GSM.Models;
using GSM.Resolvers;
using MessagePack;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace GSM.Core
{
    internal class GSMRequestResolver : IGSMRequestResolver
    {
        public void Resolve(RequestInfo requestInfo, List<EventItem> input)
        {
            var byteContent = MessagePackSerializer.Serialize(input);
            requestInfo.SetBodyRaw(byteContent);
            requestInfo.SetMessagePackContentType();
        }
        public void Resolve(RequestInfo requestInfo, LoginInfo input)
        {
            var byteContent = MessagePackSerializer.Serialize(input);
            requestInfo.SetBodyRaw(byteContent);
            requestInfo.SetMessagePackContentType();
        }

        public void Resolve(RequestInfo requestInfo, ISerializableObject input)
        {
            byte[] byteContent = Encoding.UTF8.GetBytes(JsonUtility.ToJson(input));
            requestInfo.SetBodyRaw(byteContent);
        }
    }
}
