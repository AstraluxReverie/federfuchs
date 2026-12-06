using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;
namespace Federfuchs.Native.Editor
{
    internal static class TestRoomLampPilot
    {
        static string Sign(byte[] key,params string[] fields)
        {
            using(var h=new HMACSHA256(key))
            {
                var sum=h.ComputeHash(Encoding.UTF8.GetBytes(string.Join("|",fields)));
                var value=new StringBuilder(64);
                foreach(var b in sum)value.Append(b.ToString("x2",CultureInfo.InvariantCulture));
                return value.ToString();
            }
        }
        [MenuItem("Federfuchs/Test Reading Lamp Pilot (Offline)")]
        public static void Smoke()
        {
            if(!EditorApplication.isPlaying)
                throw new InvalidOperationException("Run the generated offline room first. This fixture is not Veros chat.");
            var pilot=UnityEngine.Object.FindFirstObjectByType<RoomLampPilot>();
            if(!pilot||!pilot.ReadingLamp)throw new InvalidOperationException("Reading lamp binding not found.");
            var lamp=pilot.ReadingLamp;
            var prior=lamp.enabled;
            var key=new byte[32];using(var rng=RandomNumberGenerator.Create())rng.GetBytes(key);
            var p=new RoomLampPilot.Packet{
                room="smoke_room_"+Guid.NewGuid().ToString("N"),
                session="smoke_session_"+Guid.NewGuid().ToString("N"),
                requestId=Guid.NewGuid().ToString("N"),
                desired="on",issuedAt=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            };
            p.expiresAt=p.issuedAt+14000;
            if(!pilot.BindPairedHost(p.room,p.session,key,()=>true))
            {Array.Clear(key,0,key.Length);throw new InvalidOperationException("Pilot busy or unavailable. No existing session was replaced.");}
            lamp.enabled=false;
            bool finished=false;double until=EditorApplication.timeSinceStartup+5;
            void Complete(bool verified)
            {
                if(finished)return;
                finished=true;EditorApplication.update-=Timeout;
                if(lamp)lamp.enabled=prior;
                if(pilot)pilot.Close();
                Array.Clear(key,0,key.Length);
                if(verified)Debug.Log("FEDERFUCHS_OFFLINE_LAMP_LIGHT_OBSERVED_ON");
                else Debug.LogError("Lamp probe received no observed-state receipt.");
            }
            void Timeout(){if(!EditorApplication.isPlaying||EditorApplication.timeSinceStartup>=until)Complete(false);}
            p.mac=Sign(key,"ff-lamp-v1","command",p.room,p.session,p.requestId,p.desired,
                p.issuedAt.ToString(CultureInfo.InvariantCulture),p.expiresAt.ToString(CultureInfo.InvariantCulture));
            EditorApplication.update+=Timeout;
            if(!pilot.TryApply(p,e=>Complete(lamp&&lamp.enabled&&e.observed=="on"&&e.requestId==p.requestId&&
                e.mac==Sign(key,"ff-lamp-v1","state",e.room,e.session,e.requestId,e.observed,e.completedAt.ToString(CultureInfo.InvariantCulture)))))
                Complete(false);
        }
    }
}
