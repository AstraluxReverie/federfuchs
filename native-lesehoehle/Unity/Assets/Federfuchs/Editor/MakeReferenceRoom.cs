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
            const string path=root+"/Art/reference-layout-correction.glb";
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
            Collider("sofa",-2.17f,-.77f,1.24f,3.78f,1.05f);
            Collider("side table",-2.28f,-1.82f,.47f,.93f,.62f);
            Collider("table",-.27f,.80f,1.74f,3.36f,.51f);
            Collider("pouf",.87f,1.87f,.47f,1.41f,.49f);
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
            controls.Sofa=Lamp("Sofalampe",P(-2.15f,1.02f,1.62f),1.25f,2.6f,new Color(1,.68f,.39f));
            controls.Window=Lamp("Kamin-Leselampe",P(.32f,5.21f,1.045f),1.18f,2.4f,new Color(1,.72f,.41f));
            Lamp("Plattenschrankleuchte",P(2.97f,1.91f,1.14f),.51f,1.35f,new Color(1,.69f,.37f));
            controls.Hearth=Lamp("Kaminlicht",Find("FF_FIRE").position,2.2f,3.6f,new Color(1,.39f,.17f));
            var audio=new GameObject("Lokaler Plattenspieler");audio.transform.position=controls.Platter.position;
            controls.Music=audio.AddComponent<AudioSource>();controls.Music.playOnAwake=false;controls.Music.loop=true;controls.Music.spatialBlend=.82f;
            controls.Music.minDistance=1;controls.Music.maxDistance=8;controls.Music.rolloffMode=AudioRolloffMode.Linear;
            controls.Tracks=new[]{"foxtrott","gleiten","jazz","morgen","nacht","walzer"}
                .Select(n=>AssetDatabase.LoadAssetAtPath<AudioClip>(root+"/Reference/"+n+".mp3")).ToArray();
            if(controls.Tracks.Any(x=>!x))throw new InvalidOperationException("Missing embedded test music.");
            RenderSettings.ambientMode=AmbientMode.Flat;
            RenderSettings.ambientLight=new Color(.20f,.21f,.24f);
            if(!EditorSceneManager.SaveScene(scene,target))throw new InvalidOperationException("Could not save.");
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(target,true)};
            Debug.Log("FEDERFUCHS_REFERENCE_SCENE_READY");
        }
    }
}
