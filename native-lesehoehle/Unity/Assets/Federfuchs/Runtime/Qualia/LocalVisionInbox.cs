using System;
namespace Federfuchs.Qualia.Experimental {
    // One ephemeral scene image. Explicit local user export or authorized host consumption only.
    public sealed class LocalVisionInbox : IVisionPort {
        readonly Func<Viewpoint,bool> allowed;
        VisionFrame frame;
        public LocalVisionInbox(Func<Viewpoint,bool> allowed){this.allowed=allowed??throw new ArgumentNullException(nameof(allowed));}
        public bool Submit(VisionFrame value){
            Clear();
            if(value==null||value.Png==null||!allowed(value.View))return false;
            frame=value;return true;
        }
        public VisionFrame Take(){
            if(frame==null)return null;
            if(!allowed(frame.View)){Clear();return null;}
            var result=frame;frame=null;return result;
        }
        public void Clear(){if(frame?.Png!=null)Array.Clear(frame.Png,0,frame.Png.Length);frame=null;}
    }
}