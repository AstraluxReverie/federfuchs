using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using Federfuchs.Native.VeroQualia;

namespace Federfuchs.Native.Editor
{
    // Blockout book ladder follows the west shelf along Z only. No fabricated upper storey.
    internal static class CanonicalShopLadderMount
    {
        const string Name="Verkaufsraum · westliche Regalleiter";
        const float Floor=.175f, ShelfX=-12.1f, ShelfZ=5.20f, Travel=CanonicalShopLadderUse.Travel;
        static readonly Vector3 Rest=new(-11.756f,Floor,5.010f);
        static readonly Vector3 Center=new(0,1.005f,0), Size=new(.176f,1.95f,.38f);

        internal static bool TryMount(Transform furnishings,Material palette)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||!furnishings||!palette||
                !palette.shader||palette.shader.name!="Universal Render Pipeline/Lit"||
                !PrivateVeroQualia.SceneEligible(furnishings.gameObject.scene)||furnishings.Find(Name)||
                Vector3.Distance(furnishings.lossyScale,Vector3.one)>.001f||
                Quaternion.Angle(furnishings.rotation,Quaternion.identity)>.01f)return false;
            var scene=furnishings.gameObject.scene.GetPhysicsScene();
            if(!scene.IsValid())return false;
            Physics.SyncTransforms();
            var shelf=furnishings.GetComponentsInChildren<BoxCollider>(false).Where(b=>
              b.enabled&&!b.isTrigger&&Mathf.Abs(b.bounds.center.x-ShelfX)<.046f&&
              Mathf.Abs(b.bounds.center.z-ShelfZ)<.025f&&Mathf.Abs(b.bounds.min.y-Floor)<.012f&&
              b.bounds.size.x>.39f&&b.bounds.size.x<.49f&&
              b.bounds.size.z>2.25f&&b.bounds.size.z<2.39f&&b.bounds.size.y>2.20f).ToArray();
            if(shelf.Length!=1||shelf[0].bounds.max.x>Rest.x-Size.x*.5f-.006f)return false;
            // Preserve a visitor capsule on the verified shelf-approach line to the east.
            const float verifiedApproachX=-11.4175f, capsuleRadius=.22f;
            if(Rest.x+Size.x*.5f+.004f>=verifiedApproachX-capsuleRadius)return false;
            foreach(float slide in new[]{0f,Travel})
            {
                var drop=Rest+Vector3.forward*slide+Vector3.up*.12f;
                if(!scene.Raycast(drop,Vector3.down,out var hit,.19f,~0,QueryTriggerInteraction.Ignore)||
                    Mathf.Abs(hit.point.y-Floor)>.013f||hit.normal.y<.95f)return false;
            }
            var extent=Size*.5f+Vector3.one*.004f+Vector3.forward*(Travel*.5f);
            var hitBuffer=new Collider[32];
            if(scene.OverlapBox(Rest+Center+Vector3.forward*(Travel*.5f),extent,hitBuffer,Quaternion.identity,
                ~0,QueryTriggerInteraction.Ignore)!=0)return false;

            var fixedRail=new GameObject("Verkaufsraum · westliche Leiterführung").transform;
            fixedRail.SetParent(furnishings,false);
            // The roller's west edge overlaps the railing profile by 3 mm in X rather
            // than visibly floating 10 mm east of it. Ends leave room for both swept wheels.
            fixedRail.position=new Vector3(-11.844f,Floor+1.91f,ShelfZ);
            Color railBrass=new(.30f,.223f,.127f);
            bool rail=CanonicalProvisionalGeometry.Part(fixedRail,"Führungsschiene",Vector3.zero,
                new Vector3(.018f,.028f,.83f),palette,railBrass);
            foreach(float z in new[]{-.389f,.389f})
            {
                rail&=CanonicalProvisionalGeometry.Part(fixedRail,"Messing-Anschlag",new Vector3(0,0,z),
                    new Vector3(.037f,.045f,.017f),palette,railBrass);
                rail&=CanonicalProvisionalGeometry.Part(fixedRail,"Wandhalter",new Vector3(-.026f,0,z),
                    new Vector3(.064f,.024f,.043f),palette,railBrass);
            }
            if(!rail){Object.DestroyImmediate(fixedRail.gameObject);return false;}
            var root=new GameObject(Name).transform;
            root.SetParent(furnishings,false);root.position=Rest;
            Color walnut=new(.18f,.10f,.048f),gold=new(.40f,.27f,.10f);
            bool ok=true;
            void Wood(string label,Vector3 c,Vector3 size,Color tone,float tilt=0)
            {
                var node=CanonicalProvisionalGeometry.Part(root,label,c,size,palette,tone);
                if(!node){ok=false;return;}
                node.localRotation=Quaternion.Euler(0,0,tilt);
            }
            foreach(float z in new[]{-.163f,.163f})
            {
                Wood("Geneigter Leiterholm",new Vector3(0,1.005f,z),new Vector3(.033f,1.89f,.034f),walnut,3.8f);
                Wood("Laufrolle",new Vector3(-.065f,1.922f,z),new Vector3(.034f,.060f,.041f),gold);
                Wood("Fußkappe",new Vector3(.061f,.063f,z),new Vector3(.051f,.060f,.046f),gold);
            }
            for(int i=0;i<7;i++)
            {
                float y=.29f+i*.239f;
                Wood("Leitersprosse "+(i+1),new Vector3((1.005f-y)*.06642f,y,0),
                     new Vector3(.040f,.037f,.315f),walnut);
            }
            if(!ok){Object.DestroyImmediate(root.gameObject);Object.DestroyImmediate(fixedRail.gameObject);return false;}
            var solid=root.gameObject.AddComponent<BoxCollider>();solid.center=Center;solid.size=Size;
            var touch=new GameObject("Berührungsbereich").transform;
            touch.SetParent(root,false);touch.localPosition=new Vector3(.061f,1.21f,0);
            var tap=touch.gameObject.AddComponent<BoxCollider>();tap.size=new Vector3(.057f,.93f,.38f);tap.isTrigger=true;
            var use=root.gameObject.AddComponent<CanonicalShopLadderUse>();use.Solid=solid;use.TapTarget=tap;
            return true;
        }
    }
}
