using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
namespace Federfuchs.Native
{
    // Bridge pilot for exactly one reading lamp. An already authorized native
    // transport must supply the pairing capability. Nothing is auto-connected.
    public sealed class RoomLampPilot : MonoBehaviour,IPrivateRoomAuthority
    {
        public RoomRendererBridge RendererBridge;
        public Light ReadingLamp;
        [Serializable] public sealed class Packet
        {
            public string room,session,requestId,desired,mac;
            public long issuedAt,expiresAt;
        }
        [Serializable] public sealed class Evidence
        {
            public string room,session,requestId,observed,mac;
            public long completedAt;
        }
        readonly Dictionary<string,Packet> active=new Dictionary<string,Packet>(StringComparer.Ordinal);
        byte[] key;string room,session;
        Func<bool> pairedAndGranted;
        static string Number(long n)=>n.ToString(CultureInfo.InvariantCulture);
        static bool Id(string s)
        {
            if(string.IsNullOrEmpty(s)||s.Length<20||s.Length>72)return false;
            foreach(char c in s)
                if(!(c>='a'&&c<='z'||c>='A'&&c<='Z'||c>='0'&&c<='9'||c=='_'||c=='-'))return false;
            return true;
        }
        bool Granted()
        {
            try{return key!=null&&isActiveAndEnabled&&pairedAndGranted!=null&&pairedAndGranted();}
            catch{return false;}
        }
        public bool BindPairedHost(string roomId,string sessionId,byte[] sessionKey,Func<bool> trustedGrant)
        {
            if(key!=null||!RendererBridge||!ReadingLamp||!Id(roomId)||!Id(sessionId)||sessionKey==null||sessionKey.Length!=32||trustedGrant==null)return false;
            room=roomId;session=sessionId;key=(byte[])sessionKey.Clone();pairedAndGranted=trustedGrant;
            if(!Granted()){Forget();return false;}
            try{RendererBridge.Bind(this,room,session);return true;}
            catch{Forget();return false;}
        }
        public void Close(){if(key!=null&&RendererBridge)RendererBridge.Unbind();Forget();}
        void OnDisable()=>Close();
        void Forget(){if(key!=null)Array.Clear(key,0,key.Length);key=null;active.Clear();pairedAndGranted=null;room=null;session=null;}
        string Mac(string kind,params string[] items)
        {
            using(var h=new HMACSHA256(key))
            {
                var bytes=h.ComputeHash(Encoding.UTF8.GetBytes("ff-lamp-v1|"+kind+"|"+string.Join("|",items)));
                var value=new StringBuilder(64);
                foreach(var b in bytes)value.Append(b.ToString("x2",CultureInfo.InvariantCulture));
                return value.ToString();
            }
        }
        static bool EqualHash(string a,string b)
        {
            if(a==null||b==null||a.Length!=64||b.Length!=64)return false;
            int diff=0;for(int i=0;i<64;i++)diff|=a[i]^b[i];return diff==0;
        }
        bool Valid(Packet p)
        {
            long now=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            return Granted()&&p!=null&&p.room==room&&p.session==session&&Id(p.requestId)&&
              (p.desired=="on"||p.desired=="off")&&p.issuedAt>=0&&p.issuedAt<=now&&now<p.expiresAt&&p.expiresAt-p.issuedAt<=15000&&
              EqualHash(p.mac,Mac("command",p.room,p.session,p.requestId,p.desired,Number(p.issuedAt),Number(p.expiresAt)));
        }
        static string ActionFor(Packet p)=>p.desired=="on"?"lights.reader.on":"lights.reader.off";
        public bool Allows(RoomActionRequest r)=>r!=null&&active.TryGetValue(r.RequestId,out var p)&&Valid(p)&&
            r.Action==ActionFor(p)&&r.RoomId==room&&r.SessionId==session&&r.IssuedAt==p.issuedAt&&r.ExpiresAt==p.expiresAt;
        public bool TryApply(Packet wire,Action<Evidence> sendEvidence)
        {
            if(!ReadingLamp||!RendererBridge||sendEvidence==null||!Valid(wire)||active.Count>0)return false;
            var p=new Packet {room=wire.room,session=wire.session,requestId=wire.requestId,desired=wire.desired,
                issuedAt=wire.issuedAt,expiresAt=wire.expiresAt,mac=wire.mac};
            active.Add(p.requestId,p);
            var r=new RoomActionRequest(p.requestId,ActionFor(p),p.room,p.session,p.issuedAt,p.expiresAt);
            bool queued=RendererBridge.Submit(r,result=>{
                active.Remove(p.requestId);
                if(result.Status!="applied"||!Valid(p)||!ReadingLamp)return;
                string observed=ReadingLamp.enabled?"on":"off";
                if(observed!=p.desired)return;
                var e=new Evidence {room=room,session=session,requestId=p.requestId,observed=observed,completedAt=result.CompletedAt};
                e.mac=Mac("state",e.room,e.session,e.requestId,e.observed,Number(e.completedAt));
                sendEvidence(e);
            });
            if(!queued)active.Remove(p.requestId);
            return queued;
        }
    }
}
