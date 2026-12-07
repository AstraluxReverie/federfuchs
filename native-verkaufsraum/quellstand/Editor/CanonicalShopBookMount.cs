using System.Linq;
using UnityEditor;
using UnityEngine;
using Federfuchs.Native.VeroQualia;

namespace Federfuchs.Native.Editor
{
    internal static class CanonicalShopBookMount
    {
        const string WeatherAnchor="eg-shop-book-wet-alley",AtlasAnchor="eg-shop-book-gassenatlas";
        internal static bool TryMount(Transform furnishings,Material palette)
        {
            if(!furnishings||!palette||!palette.shader||!PrivateVeroQualia.SceneEligible(furnishings.gameObject.scene)||
                EditorApplication.isPlayingOrWillChangePlaymode)return false;
            Physics.SyncTransforms();
            var shelves=furnishings.GetComponentsInChildren<BoxCollider>(false).Where(c=>
                c.enabled&&!c.isTrigger&&Mathf.Abs(c.bounds.center.x+12.1f)<.025f&&
                Mathf.Abs(c.bounds.center.z-5.2f)<.025f&&Mathf.Abs(c.bounds.min.y-.175f)<.025f&&
                c.bounds.size.x>=.40f&&c.bounds.size.x<=.49f&&
                c.bounds.size.z>=2.10f&&c.bounds.size.z<=2.40f&&c.bounds.size.y>=2.11f&&c.bounds.size.y<=2.30f).ToArray();
            if(shelves.Length!=1||furnishings.Find(WeatherAnchor)||furnishings.Find(AtlasAnchor))return false;
            var shelf=shelves[0];var stage=furnishings.gameObject.scene.GetPhysicsScene();
            if(!stage.IsValid())return false;
            var cabinet=furnishings.Find("eg-shop-west-bookshelf");
            if(!cabinet||!shelf.transform.IsChildOf(cabinet)||
                Quaternion.Angle(cabinet.rotation,Quaternion.identity)>.01f||
                Vector3.Distance(cabinet.lossyScale,Vector3.one)>.001f)return false;
            float face=shelf.bounds.max.x;
            float x=face-CanonicalShopBookUse.ShelfInwardX;
            if(face+CanonicalShopBookUse.MaxOutwardX> -11.65f)return false;
            var ladders=furnishings.GetComponentsInChildren<CanonicalShopLadderUse>(false);
            if(ladders.Length!=1||!ladders[0].Solid)return false;
            // Both slots must qualify before any object is created. The atlas
            // uses the omitted spine in the lower left bay, not the same board.
            if(!Slot(-.545f,1.183f,out var weather)||!Slot(-1.010f,.692f,out var atlas))return false;
            Build(WeatherAnchor,CanonicalShopBookUse.WeatherId,weather,new Color(.083f,.147f,.22f),
                new Color(.075f,.13f,.21f));
            Build(AtlasAnchor,CanonicalShopBookUse.AtlasId,atlas,new Color(.25f,.19f,.095f),
                new Color(.19f,.132f,.061f));
            return true;

            bool Slot(float lateral,float boardOffset,out Vector2 station)
            {
                station=default;
                float z=shelf.bounds.center.z+lateral;
                var supports=cabinet.GetComponentsInChildren<MeshRenderer>(false).Where(r=>r.name=="Fachboden"&&r.enabled&&
                    Mathf.Abs(r.bounds.max.y-(shelf.bounds.min.y+boardOffset))<.003f&&
                    r.bounds.min.x<x-.072f&&r.bounds.max.x>x+.072f&&
                    r.bounds.min.z<z-.075f&&r.bounds.max.z>z+.075f).ToArray();
                if(supports.Length!=1)return false;
                float board=supports[0].bounds.max.y;
                // The broad shelf collider does not encode the interior bays.
                var interior=new Bounds(new Vector3(face-.093f,board+.119f,z),new Vector3(.186f,.237f,.154f));
                if(cabinet.GetComponentsInChildren<MeshRenderer>(false).Any(r=>r.enabled&&r!=supports[0]&&
                    r.name!=CanonicalShopSpineArt.Name&&r.bounds.Intersects(interior)))return false;
                var hits=new Collider[12];
                var count=stage.OverlapBox(new Vector3(face+.100f,board+.118f,z),new Vector3(.10f,.117f,.078f),
                    hits,Quaternion.identity,~0,QueryTriggerInteraction.Ignore);
                if(count>=hits.Length||hits.Take(count).Any(c=>c&&c!=shelf))return false;
                // Ladder motion is always towards the higher end of the shelf.
                if(ladders[0].Solid.bounds.min.z<=z+.085f)return false;
                station=new Vector2(board+.1012f,z);
                return true;
            }

            void Build(string anchorName,string id,Vector2 station,Color binding,Color spine)
            {
                float y=station.x,z=station.y;
                var anchor=new GameObject(anchorName).transform;
                anchor.SetParent(furnishings,false);anchor.position=new Vector3(face+.034f,y,z);
                var volume=new GameObject("Buch · Regalseite").transform;volume.SetParent(anchor,false);
                volume.localPosition=new Vector3(x-anchor.position.x,0f,0f);
                volume.localRotation=Quaternion.Euler(0,90f,0);
                var cover=new GameObject("Buch · Deckelgelenk").transform;cover.SetParent(volume,false);
                cover.localPosition=new Vector3(.014f,0,-.061f);
                // Authored small comparison tint on the existing shared palette, no material asset overwrite.
                Part(volume,"Papierblock",new Vector3(0,0,.002f),new Vector3(.029f,.19f,.122f),new Color(.73f,.64f,.48f));
                Part(volume,"Buchrücken",new Vector3(-.007f,0,-.062f),new Vector3(.040f,.199f,.012f),spine);
                Part(cover,"Vorderer Einband",new Vector3(.010f,0,.063f),new Vector3(.012f,.202f,.131f),binding);
                var leaf=new GameObject("Buch · Seitenfalz").transform;
                leaf.SetParent(volume,false);leaf.localPosition=new Vector3(.0162f,0,-.061f);
                Part(leaf,"Einzelnes bewegliches Blatt",new Vector3(0,0,.063f),new Vector3(.0014f,.184f,.108f),new Color(.82f,.73f,.56f));
                Part(volume,"Hinterer Einband",new Vector3(-.018f,0,.0045f),new Vector3(.007f,.199f,.131f),binding);
                var hit=anchor.gameObject.AddComponent<BoxCollider>();hit.isTrigger=true;
                hit.size=new Vector3(.077f,.222f,.145f);hit.center=new Vector3(.007f,.012f,0);
                var use=anchor.gameObject.AddComponent<CanonicalShopBookUse>();
                use.BookId=id;use.TapTarget=hit;use.Volume=volume;use.Cover=cover;use.PageLeaf=leaf;
            }

            void Part(Transform parent,string name,Vector3 position,Vector3 size,Color tint)
            {
                var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.name=name;cube.transform.SetParent(parent,false);
                cube.transform.localPosition=position;cube.transform.localScale=size;
                UnityEngine.Object.DestroyImmediate(cube.GetComponent<Collider>());
                var r=cube.GetComponent<MeshRenderer>();r.sharedMaterial=palette;
                // Editor-created MPBs do not survive scene serialization; bake tint into vertex-color free shared material.
                // Keep source wood if an independent persistent tint material cannot be safely created.
                var dir=System.IO.Path.GetDirectoryName(furnishings.gameObject.scene.path)?.Replace('\\','/');
                if(string.IsNullOrEmpty(dir))return;
                var path=dir+"/Shop book "+ColorUtility.ToHtmlStringRGB(tint)+".mat";
                var m=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(!m){m=new Material(palette.shader){color=tint};AssetDatabase.CreateAsset(m,path);}
                if(m)r.sharedMaterial=m;
            }
        }
    }
}
