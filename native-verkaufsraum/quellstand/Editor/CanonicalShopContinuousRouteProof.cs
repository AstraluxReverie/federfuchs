using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Federfuchs.Native.VeroQualia;

namespace Federfuchs.Native.Editor
{
    // Isolated, opt-in and unsaved. Source witness until actually executed in Unity Play Mode.
    [InitializeOnLoad]
    internal static class CanonicalShopContinuousRouteProof
    {
        const string Pending="Federfuchs.QA.OneShotContinuousShopProof";
        const string World="Canonical structure (geometry checkpoint)";
        const float Level=.175f, Front=7.4246212f, SalonZ=2.61629509f, SalonWall=6.29325035f;
        static readonly Vector2 Outside=new(0,Front+1.35f), Inside=new(0,Front-.65f), BeyondLeaves=new(0f,6.12f);
        static readonly Vector2 WindowAisle=new(0f,6.25f), ShelfAisle=new(-11.35f,6.25f), ShelfReach=new(-11.35f,5.20f);
        static readonly Vector2 CounterTurn=new(4.65f,4f), CounterReturn=new(4.65f,1.90f), CounterRear=new(3.11127f,1.90f);
        static readonly Vector2 StaffSafe=new(4.55f,SalonZ), SalonSafe=new(7.14325f,SalonZ);
        static readonly Vector2 UpperMouth=new(-2.0502543f,.6328427f), LowerMouth=new(.35319805f,.6328427f);
        static CanonicalShopContinuousRouteProof()
        {
            EditorApplication.playModeStateChanged+=Watch;
        }

        [MenuItem("Federfuchs/QA/Probe continuous private shop and Salon route")]
        static void Start()
        {
            var scene=SceneManager.GetActiveScene();
            Demand(!EditorApplication.isPlayingOrWillChangePlaymode&&SceneManager.sceneCount==1&&
                scene.isLoaded&&!scene.isDirty&&PrivateVeroQualia.SceneEligible(scene),"Open only a saved private candidate.");
            FindWorld(scene);
            Demand(!EditorSettings.enterPlayModeOptionsEnabled||
                !EditorSettings.enterPlayModeOptions.HasFlag(EnterPlayModeOptions.DisableSceneReload),
                "Scene reload is required for this non-persistent probe.");
            if(!EditorUtility.DisplayDialog("Private shop walkthrough",
                "Run the street → west shelf → rear of checkout → Salon → both stairs approaches → street probe in Play Mode? No changes will be saved.",
                "Run probe","Cancel"))return;
            SessionState.SetString(Pending,scene.path);
            EditorApplication.EnterPlaymode();
        }

        static Transform FindWorld(Scene scene)
        {
            var world=scene.GetRootGameObjects().Single(r=>r.name==World).transform;
            var furnishings=world.Find("Canonical furnishings & authoring anchors");
            Demand(furnishings&&furnishings.Find("eg-shop-west-bookshelf")&&
                furnishings.Find(CanonicalShopFrontRoundTable.Name)&&furnishings.Find("eg-shop-left-reading-chair")&&
                furnishings.Find("rough2-shop-case")&&furnishings.GetComponentsInChildren<CanonicalShopLadderUse>().Length==1&&
                furnishings.Find("eg-checkout/"+CanonicalShopCheckoutRecovery.Name)&&
                world.Find("Salon · Bogen und gebundene Vorhänge"),"Missing joined private Verkaufsraum geometry.");
            return world;
        }

        static void Watch(PlayModeStateChange state)
        {
            if(state==PlayModeStateChange.EnteredPlayMode)
            {
                var wanted=SessionState.GetString(Pending,"");
                SessionState.EraseString(Pending);
                if(wanted.Length>0)Run(wanted);
            }
            else if(state==PlayModeStateChange.EnteredEditMode)SessionState.EraseString(Pending);
        }

        static async void Run(string wanted)
        {
            try
            {
                await Awaitable.NextFrameAsync();
                var scene=SceneManager.GetActiveScene();
                Demand(EditorApplication.isPlaying&&SceneManager.sceneCount==1&&
                    scene.path==wanted&&PrivateVeroQualia.SceneEligible(scene),"Unexpected scene after Play Mode start.");
                var world=FindWorld(scene);
                var walker=world.GetComponentsInChildren<TouchWalk>().Single();
                var body=walker.GetComponent<CharacterController>();
                Demand(body&&body.enabled&&!body.isTrigger&&body.detectCollisions&&
                    Mathf.Abs(body.height-1.65f)<.001f&&Mathf.Abs(body.radius-.22f)<.001f&&
                    Mathf.Abs(body.stepOffset-.24f)<.001f&&Mathf.Abs(body.skinWidth-.025f)<.001f&&
                    Mathf.Abs(body.center.y-.825f)<.001f&&body.transform.lossyScale==Vector3.one,
                    "Unexpected capsule geometry.");
                var input=walker.GetComponent<CanonicalTourInput>();
                if(input)input.enabled=false;
                walker.enabled=false;
                var entry=world.GetComponentsInChildren<CanonicalPortalPair>().Single();
                var salon=world.GetComponentsInChildren<CanonicalPortal>().Single(p=>p.PortalId=="salon");
                Demand(entry.First&&entry.Second&&!entry.IsOpen&&!entry.IsMoving&&!salon.Sealed&&!salon.IsOpen&&
                    !salon.IsMoving&&salon.LeafCollider&&salon.LeafCollider.enabled&&!salon.LeafCollider.isTrigger,
                    "Street and Salon must begin closed with solid leaves.");
                Demand(entry.First.LeafCollider&&entry.Second.LeafCollider&&
                    entry.First.LeafCollider.transform.Find(CanonicalShopEntranceJoinery.MountName)&&
                    entry.Second.LeafCollider.transform.Find(CanonicalShopEntranceJoinery.MountName),
                    "The actual joinery and retained two leaves are required.");

                // Only this initial reset places the actor. No hops through the house.
                body.enabled=false;
                body.transform.position=At(Outside,Level+.045f);
                body.enabled=true;
                Physics.SyncTransforms();
                await Settle(body,"outside");
                Demand(entry.TryOpen(body.transform),"Paired entrance rejected the outside visitor.");
                await WaitState(()=>entry.IsOpen&&!entry.IsMoving,"entrance opened");
                await Drive(body,Inside,WindowAisle,ShelfAisle,ShelfReach);
                RequireFloor(body,"west shelf in front of actual ladder");
                await Drive(body,ShelfAisle,WindowAisle,BeyondLeaves,CounterTurn,CounterReturn,CounterRear);
                RequireFloor(body,"behind checkout on staff-facing side");
                await Drive(body,CounterReturn,new Vector2(4.65f,SalonZ),StaffSafe);
                RequireFloor(body,"shop-side Salon control");
                Demand(salon.TryOpen(body.transform),"Salon rejected the shop-side visitor outside its leaf sweep.");
                await WaitState(()=>salon.IsOpen&&!salon.IsMoving,"Salon opened");
                await Drive(body,SalonSafe);
                RequireFloor(body,"Salon far side");
                await Drive(body,StaffSafe);
                Demand(salon.TryClose(body.transform),"Salon did not accept close on the return.");
                await WaitState(()=>!salon.IsOpen&&!salon.IsMoving,"Salon closed");
                Demand(salon.LeafCollider.Raycast(new Ray(At(new Vector2(SalonWall-.8f,SalonZ),Level+.825f),
                    Vector3.right),out _,1.6f),"Closed Salon collider did not seal the tested centerline.");
                await Drive(body,new Vector2(4.55f,2f),new Vector2(0f,2f),UpperMouth);
                RequireFloor(body,"upper staircase mouth");
                await Drive(body,LowerMouth);
                RequireFloor(body,"cellar staircase mouth");
                await Drive(body,BeyondLeaves,Inside,Outside);
                RequireFloor(body,"street return");
                Demand(entry.TryClose(body.transform),"Paired entrance did not accept close after the return.");
                await WaitState(()=>!entry.IsOpen&&!entry.IsMoving,"entrance closed");
                Debug.Log("FEDERFUCHS_SHOP_CONTINUOUS_PLAY_QA_OK: street, west shelf, rear checkout, Salon round-trip, both EG stair mouths and street return. Editor capsule only; no stair flights, touch or iPhone proof.");
            }
            catch(Exception e){Debug.LogError("FEDERFUCHS_SHOP_CONTINUOUS_PLAY_QA_FAILED: "+e);}
            finally{if(EditorApplication.isPlaying)EditorApplication.ExitPlaymode();}
        }

        static async Awaitable WaitState(Func<bool> done,string label)
        {
            float until=Time.realtimeSinceStartup+8f;
            while(!done()&&EditorApplication.isPlaying&&Time.realtimeSinceStartup<until)
                await Awaitable.NextFrameAsync();
            Demand(done(),"Portal motion never reached: "+label);
            Physics.SyncTransforms();
        }

        static async Awaitable Settle(CharacterController body,string label)
        {
            for(int i=0;i<60&&!body.isGrounded;i++)
            {
                body.Move(Vector3.down*.02f);
                if(i%8==0)await Awaitable.NextFrameAsync();
            }
            RequireFloor(body,label);
        }

        static async Awaitable Drive(CharacterController body,params Vector2[] targets)
        {
            foreach(var target in targets)
            {
                int stalled=0;bool arrived=false;
                for(int i=0;i<1200;i++)
                {
                    Demand(EditorApplication.isPlaying,"Proof cancelled before arrival.");
                    Vector2 old=XZ(body.transform.position), step=target-old;
                    if(step.sqrMagnitude<=.02f*.02f){arrived=true;break;}
                    body.Move(At(Vector2.ClampMagnitude(step,.0276f),-.021f));
                    float progress=step.magnitude-Vector2.Distance(XZ(body.transform.position),target);
                    stalled=progress>.00025f?0:stalled+1;
                    Demand(stalled<55&&Mathf.Abs(body.transform.position.y-Level)<.11f,
                        $"Capsule stalled, climbed or fell near {body.transform.position} heading for {target}.");
                    if(i%10==0)await Awaitable.NextFrameAsync();
                }
                Demand(arrived,"Did not arrive at witness point "+target);
            }
        }

        static void RequireFloor(CharacterController body,string label) =>
            Demand(body.isGrounded&&Mathf.Abs(body.transform.position.y-Level)<.085f,
                   $"Expected EG footing at {label}; observed {body.transform.position}.");
        static Vector3 At(Vector2 p,float y)=>new(p.x,y,p.y);
        static Vector2 XZ(Vector3 p)=>new(p.x,p.z);
        static void Demand(bool value,string message){if(!value)throw new InvalidOperationException(message);}
    }
}
