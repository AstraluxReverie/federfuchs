using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Federfuchs.Native.VeroQualia;

namespace Federfuchs.Native.Editor
{
    internal static class CanonicalShopReadingDecor
    {
        const string TextileName="Leseinsel · Wolltuch und Rückenkissen";
        const string PlantName="Leseinsel · kleiner Terrakottatopf";
        static readonly Vector3 TablePos=new(-7.50f,.175f,4.55f);
        static readonly Vector3 ChairPos=new(-7.50f,.175f,2.95f);

        internal static bool TryMount(Transform furnishings,Material palette)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || !furnishings || !palette || !palette.shader ||
               palette.shader.name!="Universal Render Pipeline/Lit" ||
               !PrivateVeroQualia.SceneEligible(furnishings.gameObject.scene))return false;
            var chairAnchor=furnishings.Find("eg-shop-left-reading-chair");
            var tableAnchor=furnishings.Find("rough-shop-display");
            if(!AnchorMatches(chairAnchor,ChairPos)||!AnchorMatches(tableAnchor,TablePos))return false;
            var chair=chairAnchor.Find("Provisorisch · Olivgrüner Lesesessel");
            var table=tableAnchor.Find("Provisorisch · Büchertisch");
            var arm=chair?chair.Find("Armauflage"):null;
            var back=chair?chair.Find("Abgerundete Rückenpolsterung"):null;
            var top=table?table.Find("Tischplatte"):null;
            if(!chair||!table||!arm||!back||!top||chair.Find(TextileName)||table.Find(PlantName)||
               !chair.TryGetComponent<BoxCollider>(out var seatBox)||!seatBox.enabled||seatBox.isTrigger||
               !table.TryGetComponent<BoxCollider>(out var topBox)||!topBox.enabled||topBox.isTrigger||
               !back.GetComponent<MeshRenderer>()||!top.GetComponent<MeshRenderer>()||!arm.GetComponent<MeshRenderer>()||
               Vector3.Distance(top.localScale,new Vector3(1.4504f,.08f,.799f))>.004f||
               Vector3.Distance(top.localPosition,new Vector3(0,.76f,0))>.005f||
               Mathf.Abs(arm.localPosition.y+.5f*arm.localScale.y-.5875f)>.003f)return false;
            Physics.SyncTransforms();
            var scene=table.gameObject.scene.GetPhysicsScene();
            var basePoint=table.TransformPoint(new Vector3(.508f,.80f,.226f));
            if(!scene.IsValid()||!scene.Raycast(basePoint+Vector3.up*.015f,Vector3.down,out var hit,.031f,~0,QueryTriggerInteraction.Ignore)||
               hit.collider!=topBox||Mathf.Abs(hit.point.y-basePoint.y)>.006f)return false;
            var folder=Path.GetDirectoryName(furnishings.gameObject.scene.path)?.Replace('\\','/');
            if(string.IsNullOrEmpty(folder))return false;
            var products=new List<string>();
            var textile=new GameObject(TextileName).transform;textile.SetParent(chair,false);
            var plant=new GameObject(PlantName).transform;plant.SetParent(table,false);plant.localPosition=new Vector3(.508f,.80f,.226f);
            try
            {
                var burgundy=Create("Bordeauxwolle",new Color(.31f,.075f,.096f),.22f);
                var ochre=Create("Bernsteinfarbener Kissenstoff",new Color(.47f,.27f,.10f),.26f);
                var clay=Create("Gebrannter Ton",new Color(.38f,.16f,.097f),.33f);
                var soil=Create("Dunkles Substrat",new Color(.11f,.07f,.041f),.18f);
                var foliage=Create("Mattes Efeugrün",new Color(.115f,.245f,.114f),.35f);
                // Right arm, flowing along inner edge; no cloth near the floor or open central seat.
                var throwMesh=ThrowMesh();
                Persist(throwMesh,"Leseinsel Wolldecke.asset");
                var fold=new GameObject("Gefalteter Wollüberwurf").transform;fold.SetParent(textile,false);
                fold.gameObject.AddComponent<MeshFilter>().sharedMesh=throwMesh;
                fold.gameObject.AddComponent<MeshRenderer>().sharedMaterial=burgundy;
                Shape(textile,PrimitiveType.Sphere,"Rückenkissen",new Vector3(-.14f,.547f,-.176f),
                    new Vector3(.202f,.241f,.082f),Quaternion.Euler(-14,0,-12),ochre);
                Shape(plant,PrimitiveType.Cylinder,"Terrakottagefäß",new Vector3(0,.044f,0),
                    new Vector3(.115f,.044f,.115f),Quaternion.identity,clay);
                Shape(plant,PrimitiveType.Cylinder,"Innenrand",new Vector3(0,.087f,0),
                    new Vector3(.123f,.007f,.123f),Quaternion.identity,clay);
                Shape(plant,PrimitiveType.Cylinder,"Sichtbare Erde",new Vector3(0,.094f,0),
                    new Vector3(.10f,.002f,.10f),Quaternion.identity,soil);
                for(int i=0;i<7;i++)
                {
                    float t=i*137.5f*Mathf.Deg2Rad;
                    float r=.034f+(i%3)*.008f;
                    var p=new Vector3(r*Mathf.Cos(t),.127f+(i%4)*.021f,r*Mathf.Sin(t));
                    var from=new Vector3(.006f*Mathf.Cos(t),.093f,.006f*Mathf.Sin(t));
                    var stem=p-from;
                    Shape(plant,PrimitiveType.Cylinder,"Blattstiel "+(i+1),from+stem*.48f,
                        new Vector3(.0038f,stem.magnitude*.51f,.0038f),
                        Quaternion.FromToRotation(Vector3.up,stem.normalized),foliage);
                    Shape(plant,PrimitiveType.Sphere,"Efeublatt "+(i+1),p,new Vector3(.040f,.011f,.069f),
                        Quaternion.Euler(13+i*5,i*137.5f,22),foliage);
                }
                // Validate rendered extents, not nominal dimensions, and never adjust existing colliders.
                if(!Within(textile,chair,new Vector3(-.41f,.275f,-.307f),new Vector3(.41f,.92f,.38f))||
                   !Within(plant,table,new Vector3(.38f,.799f,.14f),new Vector3(.623f,1.08f,.347f)))
                    throw new InvalidOperationException("Requisiten überschreiten die geprüften Hüllen.");
                return true;
            }
            catch(Exception e)
            {
                UnityEngine.Object.DestroyImmediate(textile.gameObject);
                UnityEngine.Object.DestroyImmediate(plant.gameObject);
                foreach(var path in products)AssetDatabase.DeleteAsset(path);
                Debug.LogWarning("Leseinsel-Dekor nicht montiert: "+e.Message);
                return false;
            }
            Material Create(string label,Color c,float rough)
            {
                var m=new Material(palette.shader){name=label,color=c};
                m.SetFloat("_Smoothness",rough);
                Persist(m,"Reading island "+label+".mat");
                return m;
            }
            void Persist(UnityEngine.Object asset,string label)
            {
                string path=folder+"/"+label;
                if(AssetDatabase.LoadMainAssetAtPath(path)){UnityEngine.Object.DestroyImmediate(asset);throw new InvalidOperationException("Asset existiert bereits.");}
                AssetDatabase.CreateAsset(asset,path);
                products.Add(path);
                if(!AssetDatabase.Contains(asset)){UnityEngine.Object.DestroyImmediate(asset);throw new InvalidOperationException("Asset nicht geschrieben.");}
            }
        }

        static bool AnchorMatches(Transform t,Vector3 position)=>
            t&&Vector3.Distance(t.position,position)<=.005f&&Quaternion.Angle(t.rotation,Quaternion.identity)<.01f&&
            Vector3.Distance(t.lossyScale,Vector3.one)<=.001f;

        static void Shape(Transform parent,PrimitiveType type,string label,Vector3 center,Vector3 size,Quaternion rotation,Material mat)
        {
            var o=GameObject.CreatePrimitive(type);
            o.name=label;o.transform.SetParent(parent,false);o.transform.SetLocalPositionAndRotation(center,rotation);
            o.transform.localScale=size;
            UnityEngine.Object.DestroyImmediate(o.GetComponent<Collider>());
            o.GetComponent<MeshRenderer>().sharedMaterial=mat;
        }

        static bool Within(Transform part,Transform origin,Vector3 min,Vector3 max)
        {
            foreach(var r in part.GetComponentsInChildren<MeshRenderer>())
            {
                var b=r.localBounds;var matrix=origin.worldToLocalMatrix*r.localToWorldMatrix;
                foreach(float x in new[]{b.min.x,b.max.x})
                foreach(float y in new[]{b.min.y,b.max.y})
                foreach(float z in new[]{b.min.z,b.max.z})
                {
                    var p=matrix.MultiplyPoint3x4(new Vector3(x,y,z));
                    if(p.x<min.x||p.y<min.y||p.z<min.z||p.x>max.x||p.y>max.y||p.z>max.z)return false;
                }
            }
            return true;
        }

        static Mesh ThrowMesh()
        {
            var profile=new[]{new Vector2(.222f,.348f),new Vector2(.224f,.408f),
                new Vector2(.232f,.497f),new Vector2(.246f,.556f),new Vector2(.270f,.593f),
                new Vector2(.311f,.604f),new Vector2(.355f,.600f),new Vector2(.376f,.591f)};
            int w=12;
            var v=new List<Vector3>();var indices=new List<int>();var uv=new List<Vector2>();
            for(int i=0;i<profile.Length;i++)
                for(int j=0;j<=w;j++)
                {
                    float t=j/(float)w;
                    v.Add(new Vector3(profile[i].x,profile[i].y+Mathf.Sin(t*5f*Mathf.PI)*.003f,.075f+t*.229f));
                    uv.Add(new Vector2(i/(float)(profile.Length-1),t));
                    if(i==0||j==0)continue;
                    int d=i*(w+1)+j,c=d-1,b=d-(w+1),a=b-1;
                    indices.AddRange(new[]{a,b,d,a,d,c});
                }
            int sideVertices=v.Count, sideIndices=indices.Count;
            v.AddRange(v.ToArray());uv.AddRange(uv.ToArray());
            for(int i=0;i<sideIndices;i+=3)
                indices.AddRange(new[]{indices[i+2]+sideVertices,indices[i+1]+sideVertices,indices[i]+sideVertices});
            var m=new Mesh{name="Wolle mit kleinem Faltenwurf"};
            m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(indices,0);m.RecalculateNormals();m.RecalculateBounds();
            return m;
        }
    }
}
