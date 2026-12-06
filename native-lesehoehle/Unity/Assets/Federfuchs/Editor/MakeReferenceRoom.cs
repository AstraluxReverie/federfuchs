using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System;
using System.Linq;

namespace Federfuchs.Native.Editor
{
    internal static class MakeReferenceRoom
    {
        [MenuItem("Federfuchs/Create Reference-First Reading Room")]
        public static void Build()
        {
            if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset))
                throw new InvalidOperationException("Use an active Unity 6 URP template.");
            const string root="Assets/Federfuchs";
            const string path=root+"/Art/reference-interactive-room.glb";
            const string target=root+"/ReferenceFirst.unity";
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(!prefab)throw new InvalidOperationException("glTFast did not import the new GLB.");
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var art=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);
            var all=art.GetComponentsInChildren<Transform>(true);
            Transform Find(string n)=>all.SingleOrDefault(x=>x.name==n)??throw new InvalidOperationException("Missing marker "+n);
            var origin=Find("FF_SPACE_ORIGIN").position;
            var right=Find("FF_SPACE_RIGHT").position-origin;
            var depth=Find("FF_SPACE_DEPTH").position-origin;
            if(Mathf.Abs(right.magnitude-1)>.02f||Mathf.Abs(depth.magnitude-1)>.02f||Mathf.Abs(Vector3.Dot(right,depth))>.02f)
                throw new InvalidOperationException("Room scale or axes differ.");
            Vector3 P(float x,float y,float z)=>origin+x*right+y*depth+z*Vector3.up;
            void Collider(string n,float x0,float x1,float y0,float y1,float height,float baseY=0)
            {
                var o=new GameObject("Collision "+n);
                o.transform.position=P((x0+x1)/2,(y0+y1)/2,baseY+height/2);
                o.transform.rotation=Quaternion.LookRotation(depth,Vector3.up);
                o.AddComponent<BoxCollider>().size=new Vector3(x1-x0,height,y1-y0);
            }
            Collider("floor",-3.35f,3.35f,0,6.5f,.14f,-.14f);
            Collider("left wall",-3.42f,-3.35f,0,6.5f,3.68f);
            Collider("right wall",3.35f,3.42f,0,6.5f,3.68f);
            Collider("front limit",-3.42f,3.42f,-.07f,0,3.68f);
            Collider("glass/rear wall",-3.42f,3.42f,6.40f,6.50f,3.68f);
            Collider("bookshelf",-3.35f,-2.90f,.12f,6.20f,3.65f);
            Collider("sofa",-2.17f,-1.087f,1.31f,3.78f,1.05f);
            Collider("draped blanket",-2.02f,-.775f,1.24f,1.975f,.91f);
            Collider("side table",-2.28f,-1.82f,.47f,.93f,.62f);
            Collider("sofa lamp base",-1.773f,-1.427f,.847f,1.193f,.075f);
            Collider("sofa lamp stem",-1.622f,-1.578f,.998f,1.042f,1.48f,.075f);
            Collider("table",-.258f,.80f,1.74f,3.36f,.51f);
            Collider("pouf",.87f,1.87f,.47f,1.41f,.70f);
            Collider("record console",2.14f,3.20f,.25f,2.38f,1.15f);
            Collider("window seat",-2.565f,.645f,5.60f,6.32f,.74f);
            Collider("reader chair",.258f,1.039f,4.165f,4.938f,1.04f);
            Collider("reader table",.125f,.615f,4.875f,5.364f,.75f);
            Collider("diagonal hearth protected footprint",1.324f,3.357f,4.628f,6.443f,3.65f);
            Collider("wood basket",2.14f,2.77f,4.68f,5.13f,.32f);
            var rig=new GameObject("Offline visitor");
            rig.transform.position=P(-.36f,.38f,.016f);
            Vector3 toward=P(.1f,5.5f,.016f);
            rig.transform.LookAt(toward,Vector3.up);
            var chara=rig.AddComponent<CharacterController>();chara.height=1.65f;chara.radius=.22f;chara.center=new Vector3(0,.825f,0);
            var eyes=new GameObject("View");eyes.transform.SetParent(rig.transform,false);eyes.transform.localPosition=Vector3.up*1.55f;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            var camera=eyes.AddComponent<Camera>();camera.tag="MainCamera";camera.fieldOfView=65;camera.nearClipPlane=.045f;camera.farClipPlane=60;
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.07f,.065f,.061f);
            eyes.AddComponent<AudioListener>();
            Light Lamp(string name,Vector3 p,float power,float range,Color color)
            {
                var o=new GameObject(name);o.transform.position=p;
                var l=o.AddComponent<Light>();l.type=LightType.Point;l.intensity=power;l.range=range;l.color=color;return l;
            }
            var controls=rig.AddComponent<ReferenceRoomControls>();
            var walking=rig.AddComponent<TouchWalk>();walking.View=camera;walking.ReferenceControls=controls;
            controls.Platter=Find("RecordPlatterPivot");controls.ToneArm=Find("RecordToneArmPivot");
            controls.Needle=Find("Schwarzer Tonabnehmer");
            controls.CabinetDoorLeft=Find("RecordCabinetDoor_L");controls.CabinetDoorRight=Find("RecordCabinetDoor_R");
            controls.Flames=all.Where(o=>o.name.StartsWith("FF ruhiges Kaminfeuer")).ToArray();
            if(controls.Flames.Length==0)throw new InvalidOperationException("Missing new flame geometry.");
            controls.Ceiling=Lamp("Deckenlampe",P(-.28f,3.75f,2.72f),3f,6f,new Color(1,.75f,.45f));
            controls.Sofa=Lamp("Sofalampe",Find("FF_SofaLamp sichtbare Birne").position,1.25f,2.6f,new Color(1,.68f,.39f));
            controls.Window=Lamp("Kamin-Leselampe",P(.32f,5.21f,1.045f),1.18f,2.4f,new Color(1,.72f,.41f));
            Lamp("Plattenschrankleuchte",P(2.97f,1.91f,1.14f),.51f,1.35f,new Color(1,.69f,.37f));
            controls.Hearth=Lamp("Kaminlicht",Find("FF_FIRE").position,2.2f,3.6f,new Color(1,.39f,.17f));
            var audio=new GameObject("Lokaler Plattenspieler");audio.transform.position=controls.Platter.position;
            controls.Music=audio.AddComponent<AudioSource>();controls.Music.playOnAwake=false;controls.Music.loop=true;controls.Music.spatialBlend=.82f;
            controls.Music.minDistance=1;controls.Music.maxDistance=8;controls.Music.rolloffMode=AudioRolloffMode.Linear;
            controls.Tracks=new[]{"foxtrott","gleiten","jazz","morgen","nacht","walzer"}
                .Select(n=>AssetDatabase.LoadAssetAtPath<AudioClip>(root+"/Reference/"+n+".mp3")).ToArray();
            if(controls.Tracks.Any(x=>!x))throw new InvalidOperationException("Missing embedded test music.");
            controls.UseObjectControls=true;
            var router=rig.AddComponent<RoomActionRouter>();
            router.Controls=controls;router.View=camera;
            var rendererBridge=rig.AddComponent<RoomRendererBridge>();rendererBridge.Router=router;
            var lampPilot=rig.AddComponent<RoomLampPilot>();lampPilot.RendererBridge=rendererBridge;lampPilot.ReadingLamp=controls.Window;
            var bookReader=rig.AddComponent<RoomReadingInteraction>();router.Reader=bookReader;
            var seat=rig.AddComponent<RoomSeatInteraction>();seat.Walk=walking;seat.View=camera;
            seat.RoomOrigin=Find("FF_SPACE_ORIGIN");seat.RoomRight=Find("FF_SPACE_RIGHT");seat.RoomDepth=Find("FF_SPACE_DEPTH");router.Seat=seat;
            var touch=rig.AddComponent<RoomObjectTouch>();touch.View=camera;touch.Controls=controls;touch.Router=router;touch.Reader=bookReader;
            walking.Objects=touch;walking.Reader=bookReader;
            var lid=rig.AddComponent<RecordLidInteraction>();lid.Cover=Find("RecordDustCoverHinge");lid.Controls=controls;router.Lid=lid;
            var window=rig.AddComponent<RoomWindowInteraction>();window.ViewBackdrop=Find("Forest from the window");
            window.WindowLight=Lamp("Fensterdämmerung",P(-.93f,6.34f,2.4f),1.25f,3.8f,new Color(.96f,.78f,.59f));router.WindowAction=window;
            router.ConsoleLamp=GameObject.Find("Plattenschrankleuchte").GetComponent<Light>();
            router.ShelfLights=new[]{1.05f,3.54f,5.17f}.Select(y=>Lamp("Regalleuchte",P(-2.66f,y,2.68f),.56f,2.2f,new Color(1,.75f,.48f))).ToArray();
            Transform Group(string label,Transform pivot,params Transform[] parts)
            {
                var parent=new GameObject(label).transform;parent.SetPositionAndRotation(pivot.position,Quaternion.identity);
                foreach(var part in parts)part.SetParent(parent,true);
                return parent;
            }
            var mug=Find("Hollow hand-glazed ceramic mug");
            var mugParts=all.Where(o=>o==mug || o.name=="Attached ceramic mug handle" || o.name=="Visible coffee surface below real lip" ||
                o.name=="Orange fox ears" || o.name=="Cream fox cheeks" || o.name.StartsWith("Fine dark fox face mark")).ToArray();
            var mugGroup=Group("Tasse als benutzbare Einheit",mug,mugParts);
            var blanket=Find("Burgunderwolldecke über naher Armlehne");
            var blanketGroup=Group("Decke als benutzbare Einheit",blanket,all.Where(o=>o==blanket||o.name.StartsWith("Wolldecke · gefasster seitlicher Strickrand")).ToArray());
            var wick=Find("Dark wick in side table candle");
            var flameParent=new GameObject("Schaltbare Beistelltisch-Kerze");
            flameParent.transform.position=wick.position+Vector3.up*.015f;
            var spark=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            spark.name="Echter kleiner Kerzenglimmpunkt";
            UnityEngine.Object.DestroyImmediate(spark.GetComponent<Collider>());
            spark.transform.SetParent(flameParent.transform,false);spark.transform.localScale=new Vector3(.012f,.026f,.012f);
            var fireShader=Shader.Find("Universal Render Pipeline/Unlit");
            if(fireShader)
            {
                const string candleMat=root+"/GeneratedCandle.mat";
                var m=AssetDatabase.LoadAssetAtPath<Material>(candleMat);
                if(!m){m=new Material(fireShader);AssetDatabase.CreateAsset(m,candleMat);}
                m.SetColor("_BaseColor",new Color(1,.61f,.22f));
                spark.GetComponent<Renderer>().sharedMaterial=m;EditorUtility.SetDirty(m);
            }
            var glow=flameParent.AddComponent<Light>();glow.type=LightType.Point;glow.range=.46f;glow.intensity=.34f;glow.color=new Color(1,.58f,.24f);
            var props=rig.AddComponent<RoomPropInteraction>();props.View=camera;props.Targets=new[]{mugGroup,blanketGroup,flameParent.transform};router.Props=props;
            void Hit(Vector3 p,Vector3 s,string action,string label,string extra="",string extraLabel="")
            {
                var obj=new GameObject("Touch "+action);obj.transform.SetPositionAndRotation(p,Quaternion.LookRotation(depth,Vector3.up));
                var zone=obj.AddComponent<BoxCollider>();zone.isTrigger=true;zone.size=s;
                var hit=obj.AddComponent<RoomHotspot>();hit.Action=action;hit.Label=label;hit.ExtraAction=extra;hit.ExtraLabel=extraLabel;
            }
            Hit(P(-1.54f,2.48f,.64f),new Vector3(1.0f,.90f,2.50f),"seat.sofa","Hinsetzen");
            Hit(P(-.9f,5.80f,.58f),new Vector3(3.0f,.52f,.56f),"seat.window","Fenstersitz","reading.window","Buch lesen");
            Hit(P(1.37f,.94f,.48f),new Vector3(.9f,.72f,.86f),"seat.pouf","Auf den Pouf setzen");
            Hit(P(.65f,4.52f,.64f),new Vector3(.78f,.96f,.71f),"seat.chair","In den Sessel setzen");
            Hit(P(-2.95f,3.06f,1.52f),new Vector3(.27f,2.55f,5.60f),"reading.shelf","Ein Buch aussuchen","lights.shelves","Regallicht");
            Hit(P(.41f,5.10f,.695f),new Vector3(.29f,.19f,.24f),"reading.table","Buch lesen");
            Hit(P(-.93f,6.29f,2.01f),new Vector3(2.2f,2.3f,.23f),"window.view","Fensteraussicht wechseln");
            Hit(Find("FF gewölbte, rauchgetönte Kaminglasscheibe").GetComponent<Renderer>().bounds.center,new Vector3(.9f,.93f,.56f),"hearth.toggle","Feuer an / aus","hearth.wood","Holz nachlegen");
            Hit(controls.Hearth.transform.position+P(.12f,-.58f,-.56f)-origin,new Vector3(.66f,.32f,.46f),"hearth.wood","Holz nachlegen");
            Hit(Find("FF_Pendant · Gerollter Messingrand").position,new Vector3(.85f,.28f,.85f),"lights.pendant","Deckenlicht");
            Hit(Find("FF_SofaLamp sichtbare Birne").position,new Vector3(.42f,.42f,.42f),"lights.sofa","Sofalampe");
            Hit(Find("FF_ReaderLamp sichtbare Birne").position,new Vector3(.34f,.34f,.34f),"lights.reader","Leselampe");
            Hit(Find("FF_ConsoleLamp visible bulb").position,new Vector3(.31f,.31f,.31f),"lights.console","Lampe am Plattenspieler");
            Hit(controls.Platter.position,new Vector3(.53f,.18f,.46f),"record.play","Abspielen / pausieren","record.next","Platte wechseln");
            Hit(lid.Cover.position+Vector3.up*.19f,new Vector3(.55f,.34f,.2f),"record.cover","Haube anlehnen / öffnen");
            Hit(P(2.42f,1.40f,.48f),new Vector3(.61f,.62f,.98f),"record.cabinet","Schranktüren");
            Hit(mug.GetComponent<Renderer>().bounds.center,new Vector3(.28f,.28f,.24f),"prop.mug","Tasse greifen / abstellen");
            Hit(P(-1.43f,1.46f,.58f),new Vector3(.85f,.86f,.45f),"prop.throw","Decke richten");
            Hit(wick.position,new Vector3(.26f,.26f,.26f),"prop.candle","Kerze anzünden / löschen");

            // The release bundle deliberately does not distribute Vero's private model.
            if (AssetDatabase.LoadMainAssetAtPath("Assets/Federfuchs/Art/Veronimus-Standing.glb"))
                PlaceApprovedVero.Place(scene,origin,right,depth);
            else
                Debug.Log("Optional private standing avatar not installed; public room builds without it.");
            RenderSettings.ambientMode=AmbientMode.Flat;
            RenderSettings.ambientLight=new Color(.20f,.21f,.24f);
            if(!EditorSceneManager.SaveScene(scene,target))throw new InvalidOperationException("Could not save.");
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(target,true)};
            Debug.Log("FEDERFUCHS_REFERENCE_SCENE_READY");
        }
    }
}
