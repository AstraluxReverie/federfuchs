using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Federfuchs.Native.VeroQualia;
using Object=UnityEngine.Object;

namespace Federfuchs.Native.Editor
{
    // Tests the real scene touch dispatcher, not a physical finger event or a substitute scene.
    [InitializeOnLoad]
    internal static class CanonicalShopCupboardProof
    {
        const string Key="Federfuchs.QA.OneShotCabinetAndDrawer";
        static CanonicalShopCupboardProof()=>EditorApplication.playModeStateChanged+=Watch;

        [MenuItem("Federfuchs/QA/Probe four cupboards and drawers in private Play Mode")]
        static void Start()
        {
            var s=SceneManager.GetActiveScene();
            Demand(!EditorApplication.isPlayingOrWillChangePlaymode&&SceneManager.sceneCount==1&&s.isLoaded&&
                !s.isDirty&&PrivateVeroQualia.SceneEligible(s),"Open a saved private shop candidate.");
            PrivateFederfuchsShopAcceptance.RequireAssembled(s);
            Demand(!EditorSettings.enterPlayModeOptionsEnabled||
                !EditorSettings.enterPlayModeOptions.HasFlag(EnterPlayModeOptions.DisableSceneReload),"Enable scene reload first.");
            if(!EditorUtility.DisplayDialog("Private cabinet test","Run cabinet and drawer interactions? Changes are not saved.","Run","Cancel"))return;
            SessionState.SetString(Key,s.path);
            EditorApplication.EnterPlaymode();
        }

        static void Watch(PlayModeStateChange e)
        {
            if(e==PlayModeStateChange.EnteredPlayMode)
            {
                var s=SessionState.GetString(Key,"");SessionState.EraseString(Key);
                if(s.Length>0)Run(s);
            }
            else if(e==PlayModeStateChange.EnteredEditMode)SessionState.EraseString(Key);
        }

        static async void Run(string path)
        {
            GameObject obstacle=null;
            try
            {
                await Awaitable.NextFrameAsync();
                var s=SceneManager.GetActiveScene();
                Demand(SceneManager.sceneCount==1&&s.path==path&&PrivateVeroQualia.SceneEligible(s)&&Time.timeScale>0f,"Exact private candidate required.");
                var world=s.GetRootGameObjects().Single(r=>r.name=="Canonical structure (geometry checkpoint)");
                var walker=world.GetComponentsInChildren<TouchWalk>().Single();
                var input=walker.GetComponent<CanonicalTourInput>();
                var visitor=walker.GetComponent<CharacterController>();
                var cabinet=world.GetComponentsInChildren<CanonicalShopCupboardsUse>().Single();
                var drawers=cabinet.GetComponent<CanonicalShopDrawersUse>();
                Demand(walker.isActiveAndEnabled&&visitor&&visitor.enabled&&input&&walker.View&&input.View==walker.View&&
                    cabinet.Doors?.Length==4&&drawers&&drawers.Fronts?.Length==4,"Actual visitor and four door pairs required.");
                var cast=typeof(CanonicalTourInput).GetMethod("TryAt",BindingFlags.Instance|BindingFlags.NonPublic);
                var start=typeof(CanonicalTourInput).GetField("start",BindingFlags.Instance|BindingFlags.NonPublic);
                Demand(cast!=null&&start!=null,"Private touch dispatcher contract changed.");
                input.enabled=false;var cam=walker.View;
                var doors=cabinet.Doors.OrderBy(p=>p.Tap.bounds.center.x).ToArray();
                var trays=drawers.Fronts.OrderBy(p=>p.Tap.bounds.center.x).ToArray();
                var rest=doors.Select(p=>p.Hinge.localRotation).ToArray();
                for(int i=0;i<doors.Length;i++)
                {
                    var q=doors[i];var tray=trays[i];var trayHome=tray.Hull.transform.localPosition;
                    visitor.enabled=false;
                    visitor.transform.position=new Vector3(q.Tap.bounds.center.x,cabinet.transform.position.y+.02f,2.10f);
                    visitor.enabled=true;Physics.SyncTransforms();
                    for(int k=0;k<8&&!visitor.isGrounded;k++)visitor.Move(Vector3.down*.02f);
                    Demand(visitor.isGrounded,"Staff witness was not grounded.");
                    var artPos=q.Pieces.Select(a=>q.Hinge.InverseTransformPoint(a.position)).ToArray();
                    var artRot=q.Pieces.Select(a=>Quaternion.Inverse(q.Hinge.rotation)*a.rotation).ToArray();
                    if(i==0)
                    {
                        var ray=Aim(q.Tap.bounds.center-Vector3.up*.015f,out var p);
                        obstacle=Box(ray.GetPoint(.34f),.10f);Physics.SyncTransforms();
                        Demand(Hit(ray)==obstacle.GetComponent<Collider>(),"Front obstruction was not the nearest hit.");
                        Dispatch(p);await Awaitable.WaitForSecondsAsync(.12f);
                        Demand(Quaternion.Angle(rest[i],q.Hinge.localRotation)<.01f,"A tap went through a solid.");
                        Object.Destroy(obstacle);await Awaitable.NextFrameAsync();obstacle=null;
                        Vector3 block=q.Hinge.TransformPoint(Quaternion.AngleAxis(q.OpenDegrees*.60f,Vector3.up)*(Vector3.right*.29f));
                        Demand(cabinet.transform.InverseTransformPoint(block).z<-.5f,"Arc obstacle did not enter staff apron.");
                        obstacle=Box(block,.055f);
                        Tap(q.Tap,q.Hull);await Awaitable.WaitForSecondsAsync(.12f);
                        Demand(Quaternion.Angle(rest[i],q.Hinge.localRotation)<.01f&&cabinet.Status.Contains("Schwenkbereich"),"Occupied swing did not stop.");
                        Object.Destroy(obstacle);await Awaitable.NextFrameAsync();obstacle=null;
                    }
                    Tap(tray.Tap,tray.Hull);
                    await Until(()=>Vector3.Distance(trayHome,tray.Hull.transform.localPosition)>.079f,"drawer extended 80 mm");
                    Tap(q.Tap,q.Hull);
                    var open=rest[i]*Quaternion.AngleAxis(q.OpenDegrees,Vector3.up);
                    await Until(()=>Quaternion.Angle(q.Hinge.localRotation,open)<.08f,"door opened 65 degrees with drawer extended");
                    for(int j=0;j<2;j++)
                        Demand(Vector3.Distance(q.Pieces[j].position,q.Hinge.TransformPoint(artPos[j]))<.002f&&
                            Quaternion.Angle(q.Pieces[j].rotation,q.Hinge.rotation*artRot[j])<.08f,"Visible piece diverged from hinge.");
                    Demand(Vector3.Distance(trayHome,tray.Hull.transform.localPosition)>.079f,"Cupboard moved the drawer.");
                    for(int j=0;j<doors.Length;j++)if(j!=i)
                        Demand(Quaternion.Angle(doors[j].Hinge.localRotation,rest[j])<.08f,"Wrong cupboard moved.");
                    Tap(q.Tap,q.Hull);
                    await Until(()=>Quaternion.Angle(q.Hinge.localRotation,rest[i])<.08f,"cupboard returned");
                    Tap(tray.Tap,tray.Hull);
                    await Until(()=>Vector3.Distance(trayHome,tray.Hull.transform.localPosition)<.001f,"drawer returned");
                }
                Debug.Log("FEDERFUCHS_PRIVATE_CUPBOARD_DRAWER_PLAY_OK: four independent real input and hinge pairs, occlusion verified. No physical touch device claim.");

                Ray Aim(Vector3 goal,out Vector2 p)
                {
                    cam.transform.rotation=Quaternion.LookRotation(goal-cam.transform.position,Vector3.up);
                    var pixel=cam.WorldToScreenPoint(goal);p=pixel;
                    Demand(pixel.z>0&&Screen.safeArea.Contains(p),"Tap outside actual game camera.");
                    Physics.SyncTransforms();return cam.ScreenPointToRay(p);
                }
                Collider Hit(Ray r)=>Physics.SphereCast(r,.035f,out var h,2.4f,~0,QueryTriggerInteraction.Collide)?h.collider:null;
                void Dispatch(Vector2 p){start.SetValue(input,p);cast.Invoke(input,new object[]{p});}
                void Tap(BoxCollider zone,BoxCollider hull)
                {
                    var r=Aim(zone.bounds.center-Vector3.up*.012f,out var p);var h=Hit(r);
                    Demand(h==zone||h==hull,"Wrong nearest physical hit: "+(h?h.name:"none"));Dispatch(p);
                }
            }
            catch(Exception e){Debug.LogError("FEDERFUCHS_PRIVATE_CUPBOARD_DRAWER_PLAY_FAILED: "+e);}
            finally{if(obstacle)Object.Destroy(obstacle);if(EditorApplication.isPlaying)EditorApplication.ExitPlaymode();}
        }

        static GameObject Box(Vector3 p,float size)
        {
            var go=new GameObject("QA obstruction (temporary)");
            go.transform.position=p;go.AddComponent<BoxCollider>().size=Vector3.one*size;return go;
        }
        static async Awaitable Until(Func<bool> done,string label)
        {
            float end=Time.realtimeSinceStartup+5f;
            while(EditorApplication.isPlaying&&!done()&&Time.realtimeSinceStartup<end)await Awaitable.NextFrameAsync();
            Demand(done(),"Did not reach: "+label);
        }
        static void Demand(bool b,string error){if(!b)throw new InvalidOperationException(error);}
    }
}
