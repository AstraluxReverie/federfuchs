using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
namespace Federfuchs.Native
{
    // Private host must install its verified, current-world authority.
    // No listener, public hostname, secrets in scene, or claimed chat identity.
    public interface IPrivateRoomAuthority { bool Allows(RoomActionRequest request); }
    public sealed class RoomActionRequest
    {
        public readonly string RequestId,Action,RoomId,SessionId;
        public readonly long IssuedAt,ExpiresAt;
        public RoomActionRequest(string id,string action,string room,string session,long issued,long expiry)
        {RequestId=id;Action=action;RoomId=room;SessionId=session;IssuedAt=issued;ExpiresAt=expiry;}
    }
    public sealed class RoomActionReceipt
    {
        public readonly string RequestId,Action,RoomId,SessionId,Status,Result;
        public readonly long CompletedAt;
        public RoomActionReceipt(RoomActionRequest request,string status,string result,long now)
        {
            RequestId=request?.RequestId;Action=request?.Action;RoomId=request?.RoomId;SessionId=request?.SessionId;
            Status=status;Result=result;CompletedAt=now;
        }
    }
    [DisallowMultipleComponent]
    public sealed class RoomRendererBridge : MonoBehaviour
    {
        public RoomActionRouter Router;
        IPrivateRoomAuthority authority;
        string room,session;
        int mainThread, generation;
        bool busy;
        readonly Dictionary<string,long> used=new Dictionary<string,long>(StringComparer.Ordinal);
        void Awake()=>mainThread=Thread.CurrentThread.ManagedThreadId;
        static long Now()=>DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        bool Main()=>mainThread!=0&&Thread.CurrentThread.ManagedThreadId==mainThread;
        public void Bind(IPrivateRoomAuthority trusted,string roomId,string sessionId)
        {
            if(!Main()||busy||trusted==null||string.IsNullOrEmpty(roomId)||string.IsNullOrEmpty(sessionId))
                throw new InvalidOperationException("Bind only from the verified host on the renderer thread.");
            if(room!=roomId||session!=sessionId) { used.Clear();generation++; }
            authority=trusted;room=roomId;session=sessionId;
        }
        public void Unbind(){if(!Main())return;authority=null;generation++;}
        void OnDisable(){Unbind();StopAllCoroutines();busy=false;}
        bool Permitted(RoomActionRequest req)
        {
            long now=Now();
            if(req==null||string.IsNullOrEmpty(req.RequestId)||req.RequestId.Length<20||req.RequestId.Length>72||
               !RoomActionRouter.SharedWorldAction(req.Action)||authority==null||room!=req.RoomId||session!=req.SessionId||
               req.IssuedAt<0||now<req.IssuedAt||now>=req.ExpiresAt||req.ExpiresAt-req.IssuedAt>60000)return false;
            try{return authority.Allows(req);}catch{return false;}
        }
        public bool Submit(RoomActionRequest req,Action<RoomActionReceipt> reply)
        {
            // The currently connected private transport calls this on the Unity main thread.
            if(!Main()||!isActiveAndEnabled||reply==null)return false;
            if(busy||!Router||!Permitted(req)){reply(new RoomActionReceipt(req,"rejected","not_authorized_or_not_ready",Now()));return false;}
            var expired=new List<string>();
            foreach(var pair in used)if(pair.Value<=Now())expired.Add(pair.Key);
            foreach(var id in expired)used.Remove(id);
            if(used.ContainsKey(req.RequestId)||used.Count>=256){reply(new RoomActionReceipt(req,"rejected","duplicate_or_busy",Now()));return false;}
            used.Add(req.RequestId,req.ExpiresAt);busy=true;
            StartCoroutine(Apply(req,reply,generation));return true;
        }
        IEnumerator Apply(RoomActionRequest req,Action<RoomActionReceipt> reply,int boundGeneration)
        {
            string status="unconfirmed",result="not_settled";
            if(boundGeneration==generation&&Permitted(req)&&Router.Execute(req.Action))
            {
                result=Router.LastStatus;
                int revision=Router.Revision;float until=Time.unscaledTime+2.25f;
                yield return null;
                while(isActiveAndEnabled&&boundGeneration==generation&&Router.Revision==revision&&Permitted(req))
                {
                    if(Router.Settled(req.Action)){status="applied";break;}
                    if(Time.unscaledTime>=until)break;
                    yield return null;
                }
            }
            else {status="rejected";result=Router?Router.LastStatus:"room_unavailable";}
            busy=false;reply(new RoomActionReceipt(req,status,result,Now()));
        }
    }
}
