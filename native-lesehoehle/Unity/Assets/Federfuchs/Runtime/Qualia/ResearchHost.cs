using System;
using System.Collections.Generic;
namespace Federfuchs.Qualia.Experimental {
    // Optional host port. Implement using existing authenticated service; never write files here.
    public interface ICheckpointPort {
        SessionCheckpoint Load();
        bool TrySave(SessionCheckpoint checkpoint);
    }
    public sealed class ResearchHost {
        readonly ResearchSession session;
        readonly ICheckpointPort port;
        readonly AudiobookObservationAdapter media;
        public ResearchLifecycle Lifecycle {get;}
        public ResearchHost(ResearchSession session,ICheckpointPort port,Func<string,bool> mediaAllowed,Func<bool> idleAllowed){
            this.session=session??throw new ArgumentNullException(nameof(session));this.port=port;
            media=new AudiobookObservationAdapter(mediaAllowed);Lifecycle=new ResearchLifecycle(session,idleAllowed);
        }
        public Observation[] AcceptMedia(AudiobookStatus status)=>media.Accept(status);
        public bool Save()=>port!=null&&port.TrySave(session.CaptureCheckpoint());
        public bool Restore(){
            var checkpoint=port?.Load();if(checkpoint==null)return false;
            session.RestoreCheckpoint(checkpoint);media.Reset();Lifecycle.Wake();return true;
        }
    }
}