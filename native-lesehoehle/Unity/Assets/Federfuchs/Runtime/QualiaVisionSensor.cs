using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace Federfuchs.Qualia.Experimental {
    // Dedicated, explicitly bound scene-only cameras. Never use device/webcam or screen capture.
    [DisallowMultipleComponent]
    public sealed class QualiaVisionSensor : MonoBehaviour {
        Camera first,external;
        VisionCoordinator coordinator;
        Func<double> clock;
        Func<Viewpoint,bool> consent;
        public void Bind(VisionCoordinator target,Camera firstPerson,Camera outside,Func<double> monotonicClock,Func<Viewpoint,bool> permission){
            if(target==null||!firstPerson||!outside||firstPerson==outside||monotonicClock==null||permission==null||firstPerson.enabled||outside.enabled||firstPerson.targetTexture||outside.targetTexture)throw new ArgumentException("Dedicated disabled cameras required");
            Unbind();coordinator=target;first=firstPerson;external=outside;clock=monotonicClock;consent=permission;
        }
        public bool Capture(Viewpoint view,int width=640,int height=360){
            if(coordinator==null||!consent(view)||width<1||width>1024||height<1||height>1024)return false;
            var camera=view==Viewpoint.FirstPerson?first:external;
            if(!camera||camera.enabled||camera.targetTexture)return false;
            var request=coordinator.Request(view,clock());if(request==null)return false;
            RenderTexture rt=null;Texture2D image=null;var previous=RenderTexture.active;
            try{
                rt=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32);
                if(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset){
                    var renderRequest=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};
                    if(!RenderPipeline.SupportsRenderRequest(camera,renderRequest)){coordinator.Cancel();return false;}
                    RenderPipeline.SubmitRenderRequest(camera,renderRequest);
                }else if(GraphicsSettings.currentRenderPipeline==null){camera.targetTexture=rt;camera.Render();}
                else{coordinator.Cancel();return false;}
                RenderTexture.active=rt;
                image=new Texture2D(width,height,TextureFormat.RGB24,false);
                image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();
                if(!consent(view)){coordinator.Cancel();return false;}
                double now=clock();
                bool accepted=coordinator.AcceptFrame(new VisionFrame{RequestId=request.Id,BodyId=request.BodyId,ContextId=request.ContextId,View=view,CapturedAt=now,Width=width,Height=height,Png=image.EncodeToPNG()},now);
                if(!accepted)coordinator.Cancel();return accepted;
            }catch{coordinator.Cancel();throw;}
            finally{camera.targetTexture=null;RenderTexture.active=previous;if(image)Destroy(image);if(rt)RenderTexture.ReleaseTemporary(rt);}
        }
        public void Unbind(){coordinator?.Cancel();coordinator=null;first=null;external=null;clock=null;consent=null;}
        void OnDisable()=>Unbind();
    }
}