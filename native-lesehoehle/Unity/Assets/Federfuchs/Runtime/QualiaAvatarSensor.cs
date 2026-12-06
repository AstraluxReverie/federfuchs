using System;
using UnityEngine;
namespace Federfuchs.Qualia.Experimental {
    // Bind only to the actual authorized agent avatar, never the player camera by default.
    [DisallowMultipleComponent]
    public sealed class QualiaAvatarSensor : MonoBehaviour {
        ResearchSession session;
        Transform avatar;
        string identity;
        Func<string> room;
        Func<string> posture;
        Func<double> clock;
        public void Bind(ResearchSession target,Transform body,string bodyId,Func<string> roomId,Func<string> bodyPosture,Func<double> monotonicClock){
            if(target==null||!body||string.IsNullOrWhiteSpace(bodyId)||monotonicClock==null)throw new ArgumentException("avatar binding");
            Unbind();session=target;avatar=body;identity=bodyId;room=roomId;posture=bodyPosture;clock=monotonicClock;
        }
        public bool Sample(){
            if(session==null||!avatar)return false;
            var p=avatar.position;
            return session.AcceptBody(new BodyObservation{BodyId=identity,RoomId=room?.Invoke(),Posture=posture?.Invoke(),X=p.x,Y=p.y,Z=p.z,ObservedAt=clock()});
        }
        public void Unbind(){if(session!=null&&session.Core.Body.Snapshot?.BodyId==identity)session.Core.Body.Clear();session=null;avatar=null;identity=null;room=null;posture=null;clock=null;}
        void OnDisable()=>Unbind();
    }
}