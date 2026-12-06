using System;
using System.Collections.Generic;
namespace Federfuchs.Qualia.Experimental {
    public enum Viewpoint { FirstPerson, External }
    public sealed class VisionRequest {
        public string Id,BodyId,ContextId;
        public Viewpoint View;
        public long Generation;
        public double CreatedAt;
        public VisionRequest Copy()=>(VisionRequest)MemberwiseClone();
    }
    public sealed class VisionFrame {
        public string RequestId,BodyId,ContextId;
        public Viewpoint View;
        public double CapturedAt;
        public int Width,Height;
        public byte[] Png;
    }
    public sealed class VisualInterpretation {
        public string RequestId,Description;
        public string Origin=>"model-interpretation";
        public double Confidence;
    }
    // Local trusted host port. No network, disk, model credentials or implicit image retention.
    public interface IVisionPort { bool Submit(VisionFrame frame); }
    public sealed class VisionCoordinator {
        readonly ResearchSession session;
        readonly Func<Viewpoint,bool> allowed;
        readonly IVisionPort port;
        VisionRequest pending,submitted;
        readonly double timeout;
        public VisionCoordinator(ResearchSession session,Func<Viewpoint,bool> allowed,IVisionPort port,double timeout=30){
            this.session=session??throw new ArgumentNullException(nameof(session));
            this.allowed=allowed??throw new ArgumentNullException(nameof(allowed));
            this.port=port??throw new ArgumentNullException(nameof(port));
            if(!TimeValid(timeout)||timeout<=0)throw new ArgumentException("timeout");this.timeout=timeout;
        }
        static bool TimeValid(double n)=>!double.IsNaN(n)&&!double.IsInfinity(n)&&n>=0;
        bool Valid(VisionRequest r,double now){
            var b=session.Core.Body.Snapshot;
            return r!=null&&TimeValid(now)&&now>=r.CreatedAt&&now-r.CreatedAt<=timeout&&r.Generation==session.Generation&&r.ContextId==session.CurrentContext&&b!=null&&b.BodyId==r.BodyId&&allowed(r.View);
        }
        public VisionRequest Request(Viewpoint view,double now){
            if(!Enum.IsDefined(typeof(Viewpoint),view)||!TimeValid(now)||!allowed(view))return null;
            if(Valid(pending,now)||Valid(submitted,now))return null;
            Cancel();
            var b=session.Core.Body.Snapshot;
            if(b==null||string.IsNullOrWhiteSpace(session.CurrentContext)||b.ObservedAt>now||now-b.ObservedAt>timeout)return null;
            pending=new VisionRequest{Id=Guid.NewGuid().ToString("N"),BodyId=b.BodyId,ContextId=session.CurrentContext,View=view,Generation=session.Generation,CreatedAt=now};
            return pending.Copy();
        }
        static bool ValidPng(VisionFrame f){
            var p=f.Png;
            if(p==null||p.Length<33||p.Length>4000000||f.Width<1||f.Width>1024||f.Height<1||f.Height>1024)return false;
            byte[] signature={137,80,78,71,13,10,26,10};
            for(int i=0;i<8;i++)if(p[i]!=signature[i])return false;
            if(p[12]!=73||p[13]!=72||p[14]!=68||p[15]!=82)return false;
            int w=(p[16]<<24)|(p[17]<<16)|(p[18]<<8)|p[19],h=(p[20]<<24)|(p[21]<<16)|(p[22]<<8)|p[23];
            return w==f.Width&&h==f.Height;
        }
        public bool AcceptFrame(VisionFrame f,double now){
            if(!Valid(pending,now)){pending=null;return false;}
            if(f==null||f.RequestId!=pending.Id||f.BodyId!=pending.BodyId||f.ContextId!=pending.ContextId||f.View!=pending.View||!TimeValid(f.CapturedAt)||f.CapturedAt<pending.CreatedAt||f.CapturedAt>now||!ValidPng(f))return false;
            var r=pending;pending=null;
            // Host must validate/decode PNG fully and recheck consent before any external transmission.
            if(!port.Submit(new VisionFrame{RequestId=f.RequestId,BodyId=f.BodyId,ContextId=f.ContextId,View=f.View,CapturedAt=f.CapturedAt,Width=f.Width,Height=f.Height,Png=(byte[])f.Png.Clone()}))return false;
            submitted=r;return true;
        }
        public VisualInterpretation AcceptInterpretation(string id,string description,double confidence,double now){
            if(!Valid(submitted,now)){submitted=null;return null;}
            if(id!=submitted.Id||string.IsNullOrWhiteSpace(description)||description.Length>4000||!TimeValid(confidence)||confidence>1)return null;
            submitted=null;
            return new VisualInterpretation{RequestId=id,Description=description,Confidence=confidence};
        }
        public void Cancel(){pending=null;submitted=null;}
    }
}