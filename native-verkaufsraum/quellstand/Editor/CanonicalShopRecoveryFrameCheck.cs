using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Federfuchs.Native.VeroQualia;
using Object=UnityEngine.Object;

namespace Federfuchs.Native.Editor
{
    // One opt-in genuine scene witness. Does not publish or substitute an image.
    internal static class CanonicalShopRecoveryFrameCheck
    {
        [Serializable] sealed class Record { public string name,mode,sha256; public Vector3 eye,target;public int w,h;public bool entranceStagedOpen,salonStagedOpen;public float verticalFov,sunIntensity;public Color ambient; }
        [Serializable] sealed class Witness { public string scene,sourceHash,scope,unity,graphics;public bool lioOriginalGeometryPresent;public Record[] frames; }
        [MenuItem("Federfuchs/QA/Eight private recovered shop views")]
        public static void Check()
        {
            var scene=SceneManager.GetActiveScene();
            if(Application.isBatchMode&&Environment.GetEnvironmentVariable("FEDERFUCHS_STRICT_PRIVATE_SHOP_CAPTURE")!="disposable-editor-test-copy")
                throw new InvalidOperationException("Private isolated editor capture requires opt-in.");
            if(EditorApplication.isPlayingOrWillChangePlaymode || !PrivateVeroQualia.SceneEligible(scene)||scene.isDirty||
                SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null||GraphicsSettings.currentRenderPipeline is not UniversalRenderPipelineAsset)
                throw new InvalidOperationException("Saved private scene and real URP renderer required.");
            var world=scene.GetRootGameObjects().Single(r=>r.name=="Canonical structure (geometry checkpoint)").transform;
            var day=world.Find("Shop Lighting · Day");var night=world.Find("Shop Lighting · Evening");
            var furnishings=world.Find("Canonical furnishings & authoring anchors");
            if(!day||!night||day.gameObject.activeSelf==night.gameObject.activeSelf||!furnishings||
               !furnishings.Find("eg-checkout/Verkaufsraum · geschwungener Tresen")||
               !furnishings.Find("eg-checkout/Lio · Messingleselampe")||
               !furnishings.Find("eg-shop-west-bookshelf")||!world.Find(CanonicalShopStreetRecovery.ObjectName))
                throw new InvalidOperationException("Measured authoring objects and two real lighting modes required.");
            // The title of the counter view does not prove that the original resident imported.
            var residents=world.GetComponentsInChildren<LioResident>(false);
            var checkout=furnishings.Find("eg-checkout");
            bool lioOriginalGeometryPresent=checkout&&residents.Length==1&&
                residents[0].isActiveAndEnabled&&residents[0].transform.parent==checkout&&
                residents[0].GetComponentsInChildren<Renderer>(false).Any(IsImportedLioGeometry);
            if(!lioOriginalGeometryPresent)Debug.LogWarning("Lio original geometry not verified; view 04 is not resident evidence.");
            if(!day.GetComponentsInChildren<Light>(true).Any(x=>x.enabled&&x.intensity>0)||
               !night.GetComponentsInChildren<Light>(true).Any(x=>x.enabled&&x.intensity>0))
                throw new InvalidOperationException("Both modes must actually emit light.");
            var entrance=world.GetComponentsInChildren<CanonicalPortalPair>(true).Single();
            var leaves=new[]{entrance.First,entrance.Second};
            if(leaves.Any(p=>!p||p.Sealed||!p.Leaf||!p.LeafCollider||
                !p.LeafCollider.enabled||p.LeafCollider.isTrigger||
                Quaternion.Angle(p.Leaf.localRotation,Quaternion.identity)>.01f||
                !p.LeafCollider.transform.Find(CanonicalShopEntranceJoinery.MountName))||
                leaves[0].PortalId!="street-left"||leaves[1].PortalId!="street-right"||
                Mathf.Abs(leaves[0].OpenAngleDegrees-90f)>.1f||Mathf.Abs(leaves[1].OpenAngleDegrees+90f)>.1f)
                throw new InvalidOperationException("The finished private entrance joinery is required.");
            var salon=world.GetComponentsInChildren<CanonicalPortal>(true).Single(p=>p.PortalId=="salon");
            if(salon.Sealed||!salon.Leaf||!salon.LeafCollider||!salon.LeafCollider.enabled||
                Mathf.Abs(salon.OpenAngleDegrees+90f)>.1f||Quaternion.Angle(salon.Leaf.localRotation,Quaternion.identity)>.01f)
                throw new InvalidOperationException("Approved Salon leaf must begin in its closed authoring pose.");
            var salonClosed=salon.Leaf.localRotation;
            var drapes=world.GetComponentsInChildren<CanonicalShopSalonDoorDrapes>(true);
            if(drapes.Length!=1)throw new InvalidOperationException("The private staged Salon needs the bound entry drapes.");
            var hingeRot=leaves.Select(p=>p.Leaf.localRotation).ToArray();
            var cam=world.GetComponentsInChildren<Camera>(true).Single(c=>c.isActiveAndEnabled&&c.cameraType==CameraType.Game&&c.targetTexture==null);
            var sunRoot=scene.GetRootGameObjects().SingleOrDefault(g=>g.name=="Temporary tour daylight");
            if(!sunRoot||!sunRoot.TryGetComponent<Light>(out var sun)||!sun.isActiveAndEnabled||
                sun.type!=LightType.Directional||RenderSettings.ambientMode!=AmbientMode.Flat)
                throw new InvalidOperationException("The private tour's known daylight and ambient baseline are required.");
            var savedAmbient=RenderSettings.ambientLight;
            var savedBackdrop=cam.backgroundColor;
            var savedSun=sun.intensity;
            var shot=new[]{
                ("01-Eingang",new Vector3(0f,1.825f,7.07462f),new Vector3(-.25f,1.70f,3.8f),false),
                ("02-Tresen-Rueckblick",new Vector3(3.08f,1.825f,2.38f),new Vector3(.66f,1.69f,7.42f),false),
                ("03-Verkaufsbereich-links",new Vector3(-5.84f,1.825f,5.75f),new Vector3(-9.5f,1.25f,3.8f),false),
                ("04-Tresen-und-Lio",new Vector3(3.08f,1.825f,4.33f),new Vector3(2.78f,1.52f,3.02f),false),
                ("05-Saloneingang",new Vector3(3.40f,1.68f,4.55f),new Vector3(6.22f,1.85f,3.21f),false),
                ("06-Regal-Material",new Vector3(-10.95f,1.81f,5.45f),new Vector3(-11.89f,1.51f,5.21f),false),
                ("07-Tag",new Vector3(-2.10f,1.825f,6.18f),new Vector3(-7.3f,1.5f,3.71f),false),
                ("08-Abend",new Vector3(-2.10f,1.825f,6.18f),new Vector3(-7.3f,1.5f,3.71f),true)
            };
            var sourceHash=Hash(File.ReadAllBytes(scene.path));
            var pos=cam.transform.localPosition;var rot=cam.transform.localRotation;
            float fov=cam.fieldOfView,aspect=cam.aspect;
            var before=RenderTexture.active;bool oldDay=day.gameObject.activeSelf,oldNight=night.gameObject.activeSelf;
            var frames=new List<(Record frame,byte[] png)>();
            try
            {
                foreach(var (label,eye,target,evening) in shot)
                {
                    // Pure editor composition: these are posed reference views, never proof of a functioning door.
                    bool entranceOpen=label=="01-Eingang"||label=="02-Tresen-Rueckblick";
                    for(int i=0;i<leaves.Length;i++)leaves[i].Leaf.localRotation=hingeRot[i]*
                        Quaternion.AngleAxis(entranceOpen?leaves[i].OpenAngleDegrees:0f,Vector3.up);
                    bool salonOpen=label=="05-Saloneingang";
                    salon.Leaf.localRotation=salonClosed*Quaternion.AngleAxis(salonOpen?salon.OpenAngleDegrees:0f,Vector3.up);
                    if(!drapes[0].SynchronizePose())throw new InvalidOperationException("Salon drape pose could not be staged.");
                    Physics.SyncTransforms();
                    if(Physics.CheckSphere(eye,.13f,~0,QueryTriggerInteraction.Ignore))
                        throw new InvalidOperationException("Camera view is obstructed: "+label);
                    day.gameObject.SetActive(!evening);night.gameObject.SetActive(evening);
                    cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(target-eye));
                    cam.fieldOfView=label=="01-Eingang"?76f:label=="05-Saloneingang"?68f:fov;
                    cam.aspect=16f/9f;
                    // Stage the actual warm fixtures against true lower ambient, not a local tint over daylight.
                    sun.intensity=evening?Mathf.Min(.09f,savedSun*.14f):savedSun;
                    RenderSettings.ambientLight=evening?new Color(.12f,.135f,.18f,1f):savedAmbient;
                    if(cam.clearFlags==CameraClearFlags.SolidColor)
                        cam.backgroundColor=evening?new Color(.045f,.055f,.085f,1f):savedBackdrop;
                    if(!TryEditorFrame(cam,out var png)||RenderTexture.active!=before||png==null||png.Length<100)
                        throw new InvalidOperationException("No valid URP frame: "+label);
                    var cpu=new Texture2D(2,2);
                    try
                    {
                        if(!cpu.LoadImage(png)||cpu.width!=ImageWidth||cpu.height!=ImageHeight)throw new InvalidOperationException("Unusable PNG");
                        var px=cpu.GetPixels32();
                        int lo=765,hi=0,bad=0,lit=0;
                        foreach(var p in px){int y=p.r+p.g+p.b;lo=Math.Min(lo,y);hi=Math.Max(hi,y);if(p.r>235&&p.g<20&&p.b>235)bad++;if(y>100)lit++;}
                        if(hi-lo<32||bad*100>px.Length||lit*50<px.Length)throw new InvalidOperationException("Blank/shader failure: "+label);
                    }
                    finally{Object.DestroyImmediate(cpu);}
                    frames.Add((new Record{name=label,mode=evening?"evening":"day",sha256=Hash(png),eye=eye,target=target,w=ImageWidth,h=ImageHeight,entranceStagedOpen=entranceOpen,salonStagedOpen=salonOpen,verticalFov=cam.fieldOfView,sunIntensity=sun.intensity,ambient=RenderSettings.ambientLight},png));
                }
            }
            finally
            {
                for(int i=0;i<leaves.Length;i++)leaves[i].Leaf.localRotation=hingeRot[i];
                salon.Leaf.localRotation=salonClosed;
                if(drapes[0])drapes[0].SynchronizePose();
                Physics.SyncTransforms();
                RenderTexture.active=before;
                cam.transform.SetLocalPositionAndRotation(pos,rot);
                cam.fieldOfView=fov;cam.aspect=aspect;
                cam.backgroundColor=savedBackdrop;
                RenderSettings.ambientLight=savedAmbient;
                sun.intensity=savedSun;
                day.gameObject.SetActive(oldDay);night.gameObject.SetActive(oldNight);
            }
            if(scene.isDirty||Hash(File.ReadAllBytes(scene.path))!=sourceHash||
                frames.Select(x=>x.frame.sha256).Distinct().Count()!=8||
                frames.Select(x=>(x.frame.w,x.frame.h)).Distinct().Count()!=1||
                !MeaningfullyMellower(frames[6].png,frames[7].png))
                throw new InvalidOperationException("Unstable/duplicate evidence or changed scene; files not written.");
            var final=Path.Combine(Path.GetTempPath(),"Federfuchs-Private-Shop-"+Guid.NewGuid().ToString("N"));
            var partial=final+".partial";
            Directory.CreateDirectory(partial);
            try
            {
                foreach(var (frame,png) in frames)File.WriteAllBytes(Path.Combine(partial,frame.name+".png"),png);
                File.WriteAllText(Path.Combine(partial,"evidence.json"),JsonUtility.ToJson(new Witness{scene=scene.path,sourceHash=sourceHash,
                    scope="native Unity editor only; entry, Salon and evening lighting staged, no Play Mode, iPhone, or visual approval",unity=Application.unityVersion,
                    graphics=SystemInfo.graphicsDeviceType.ToString(),lioOriginalGeometryPresent=lioOriginalGeometryPresent,frames=frames.Select(a=>a.frame).ToArray()},true));
                Directory.Move(partial,final);
            }
            catch {if(Directory.Exists(partial))Directory.Delete(partial,true);throw;}
            Debug.Log("Eight private editor views in "+final+"; human inspection and device proof remain.");
        }
        static bool IsImportedLioGeometry(Renderer r)
        {
            if(!r||!r.enabled||r.forceRenderingOff||!r.gameObject.activeInHierarchy)return false;
            const string original="Assets/Federfuchs/Art/Residents/Lio-Original.glb";
            // Current original is animated through rigid node transforms, not skinning.
            Mesh mesh=r is SkinnedMeshRenderer skin?skin.sharedMesh:
                r is MeshRenderer&&r.TryGetComponent<MeshFilter>(out var filter)?filter.sharedMesh:null;
            if(!mesh||mesh.vertexCount==0||AssetDatabase.GetAssetPath(mesh)!=original)return false;
            var prefabObject=PrefabUtility.GetCorrespondingObjectFromSource(r.gameObject);
            return !prefabObject||AssetDatabase.GetAssetPath(prefabObject)==original;
        }

        const int ImageWidth=1536,ImageHeight=864;
        // Fixed private comparison frames, deliberately not the 480px runtime chat projection.
        static bool TryEditorFrame(Camera cam,out byte[] png)
        {
            png=null;
            if(Application.isPlaying||!cam||cam.targetTexture||
                SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)return false;
            var previous=RenderTexture.active;
            RenderTexture target=null;
            Texture2D texture=null;
            try
            {
                target=RenderTexture.GetTemporary(ImageWidth,ImageHeight,24,RenderTextureFormat.ARGB32);
                var request=new UniversalRenderPipeline.SingleCameraRequest{destination=target};
                if(!RenderPipeline.SupportsRenderRequest(cam,request))return false;
                RenderPipeline.SubmitRenderRequest(cam,request);
                RenderTexture.active=target;
                texture=new Texture2D(ImageWidth,ImageHeight,TextureFormat.RGB24,false);
                texture.ReadPixels(new Rect(0,0,ImageWidth,ImageHeight),0,0,false);
                png=texture.EncodeToPNG();
                return png!=null&&png.Length>100;
            }
            finally
            {
                RenderTexture.active=previous;
                if(target)RenderTexture.ReleaseTemporary(target);
                if(texture)Object.DestroyImmediate(texture);
            }
        }

        static bool MeaningfullyMellower(byte[] daylight,byte[] night)
        {
            Texture2D a=null,b=null;
            try
            {
                a=new Texture2D(2,2);b=new Texture2D(2,2);
                if(!a.LoadImage(daylight)||!b.LoadImage(night)||a.width!=b.width||a.height!=b.height)
                    return false;
                var day=a.GetPixels32();var eve=b.GetPixels32();
                int darker=0,brighter=0;
                for(int i=0;i<day.Length;i++)
                {
                    int diff=day[i].r+day[i].g+day[i].b-eve[i].r-eve[i].g-eve[i].b;
                    if(diff>=27)darker++;else if(diff<=-27)brighter++;
                }
                // Same lens and pose, enough materially changed pixels to disallow trivial bit changes.
                return darker*10>=day.Length&&darker>=brighter;
            }
            finally
            {
                if(a)Object.DestroyImmediate(a);if(b)Object.DestroyImmediate(b);
            }
        }

        static string Hash(byte[] bytes)
        {
            using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();
        }
    }
}
