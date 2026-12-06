using System;
using System.IO;
using UnityEngine;
namespace Federfuchs.Qualia.Experimental {
    // Explicitly installed in a real agent scene. No invented avatar or automatic uploads.
    [DisallowMultipleComponent]
    public sealed class QualiaVisionRuntime : MonoBehaviour {
        public Transform AgentRoot, EyeAnchor;
        public Camera ExternalCamera;
        public string AgentId="vero", RoomId="nook";
        public LayerMask SceneLayers;
        public bool AllowFirstPerson, AllowExternal;
        ResearchSession session;
        VisionCoordinator coordinator;
        LocalVisionInbox inbox;
        QualiaVisionSensor sensor;
        Camera eye;
        bool Allowed(Viewpoint v)=>isActiveAndEnabled&&(v==Viewpoint.FirstPerson?AllowFirstPerson:AllowExternal);
        double Clock()=>Time.realtimeSinceStartupAsDouble;
        public void Initialize(ResearchSession shared){
            if(shared==null||!AgentRoot||!EyeAnchor||!EyeAnchor.IsChildOf(AgentRoot)||!ExternalCamera||ExternalCamera.enabled||ExternalCamera.targetTexture||SceneLayers.value==0)throw new InvalidOperationException("Bind actual agent, eyes, dedicated disabled external camera and scene-only layers.");
            Shutdown();session=shared;
            var go=new GameObject("Qualia dedicated eye camera");go.transform.SetParent(EyeAnchor,false);
            eye=go.AddComponent<Camera>();eye.enabled=false;eye.fieldOfView=65;eye.nearClipPlane=.045f;eye.cullingMask=SceneLayers;
            ExternalCamera.cullingMask=SceneLayers;
            inbox=new LocalVisionInbox(Allowed);coordinator=new VisionCoordinator(session,Allowed,inbox);
            sensor=gameObject.AddComponent<QualiaVisionSensor>();sensor.Bind(coordinator,eye,ExternalCamera,Clock,Allowed);
        }
        public bool Capture(Viewpoint view){
            if(session==null||!AgentRoot||!sensor||!Allowed(view)||session.CurrentContext!=RoomId)return false;
            inbox.Clear();coordinator.Cancel();
            var p=AgentRoot.position;double now=Clock();
            if(!session.AcceptBody(new BodyObservation{BodyId=AgentId,RoomId=RoomId,X=p.x,Y=p.y,Z=p.z,ObservedAt=now}))return false;
            return sensor.Capture(view);
        }
        public VisionFrame TakeFrame()=>inbox?.Take();
        // Local file export only, explicitly called by owner; never uploads, never executes from Update.
        public string ExportFrame(){
            var f=TakeFrame();if(f==null)return null;
            try{
                if(!Allowed(f.View))return null;
                string dir=Path.Combine(Application.persistentDataPath,"QualiaVision");Directory.CreateDirectory(dir);
                string path=Path.Combine(dir,f.RequestId+".png");
                using(var stream=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))stream.Write(f.Png,0,f.Png.Length);
                return path;
            }finally{Array.Clear(f.Png,0,f.Png.Length);}
        }
        public VisualInterpretation AcceptInterpretation(string id,string description,double confidence)=>coordinator?.AcceptInterpretation(id,description,confidence,Clock());
        public void Revoke(){AllowFirstPerson=false;AllowExternal=false;inbox?.Clear();coordinator?.Cancel();}
        void Shutdown(){inbox?.Clear();coordinator?.Cancel();if(sensor){sensor.Unbind();Destroy(sensor);}if(eye)Destroy(eye.gameObject);sensor=null;eye=null;session=null;coordinator=null;inbox=null;}
        void OnDisable(){Revoke();Shutdown();}
    }
}