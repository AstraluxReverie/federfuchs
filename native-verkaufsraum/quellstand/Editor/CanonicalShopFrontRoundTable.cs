using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Federfuchs.Native.VeroQualia;
using Object=UnityEngine.Object;

namespace Federfuchs.Native.Editor
{
    internal static class CanonicalShopFrontRoundTable
    {
        internal const string Name="Eingang · runder Nussbaum-Büchertisch";
        static readonly Vector3 Station=new(-1.55f,.175f,4.75f);
        const float Radius=.34f, Top=.780f, MaxContent=.960f;
        internal static bool TryMount(Transform world,Transform furnishings,Material palette)
        {
            if(!world||!furnishings||!palette||!palette.shader||palette.shader.name!="Universal Render Pipeline/Lit"||
                EditorApplication.isPlayingOrWillChangePlaymode||!PrivateVeroQualia.SceneEligible(world.gameObject.scene)||
                furnishings.Find(Name))return false;
            var ground=world.Find("Erdgeschoss");var plate=ground?ground.Find("EG · Bodenplatte"):null;
            var floor=plate?plate.GetComponent<MeshCollider>():null;
            if(!floor||!floor.enabled||floor.isTrigger)return false;
            var scene=world.gameObject.scene.GetPhysicsScene();
            Physics.SyncTransforms();
            var around=new Collider[20];
            if(!scene.IsValid())return false;
            // Keep the entry clearance reserve and support every radial sample on the true existing slab.
            int contacts=scene.OverlapBox(Station+Vector3.up*.62f,new Vector3(.66f,.60f,.66f),around,Quaternion.identity,~0,QueryTriggerInteraction.Ignore);
            if(contacts>=around.Length||around.Take(contacts).Any(x=>x))return false;
            for(int i=0;i<16;i++)
            {
                float a=i*Mathf.PI/8f;
                var point=Station+Vector3.up*.024f+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*Radius;
                if(!floor.Raycast(new Ray(point,Vector3.down),out var hit,.031f)||Mathf.Abs(hit.point.y-Station.y)>.002f||
                    Vector3.Dot(hit.normal,Vector3.up)<.99f)return false;
            }
            string folder=Path.GetDirectoryName(world.gameObject.scene.path)?.Replace('\\','/');
            if(string.IsNullOrEmpty(folder))return false;
            var wood=AssetDatabase.LoadAssetAtPath<Material>(folder+"/Shop profile walnut.mat");
            if(!wood||wood.shader!=palette.shader)return false;
            var saved=new List<string>();GameObject root=null;
            try
            {
                var mesh=Profile();Save(mesh,"Shop round front table lathe.asset");
                root=new GameObject(Name);root.transform.SetParent(furnishings,false);root.transform.position=Station;
                root.AddComponent<MeshFilter>().sharedMesh=mesh;
                root.AddComponent<MeshRenderer>().sharedMaterial=wood;
                var solid=root.AddComponent<BoxCollider>();solid.center=Vector3.up*Top*.5f;
                solid.size=new Vector3(2f*Radius,Top,2f*Radius);
                var green=Tint("Calfskin forest cover",new Color(.083f,.147f,.10f));
                var red=Tint("Calfskin wine cover",new Color(.235f,.075f,.058f));
                var paper=Tint("Deckled ivory page block",new Color(.48f,.405f,.285f));
                Book("Buch · Bordeaux",new Vector3(-.085f,Top,.045f),.223f,.158f,-13f,red);
                Book("Buch · Waldgrün",new Vector3(-.087f,Top+.048f,.047f),.192f,.135f,8f,green);
                Book("Buch · Einzelband",new Vector3(.116f,Top,-.088f),.161f,.123f,11f,green);
                foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>())
                {
                    var b=renderer.bounds;
                    if(b.min.y<Station.y-.001f||b.max.y>Station.y+MaxContent+.001f||
                        Mathf.Max(Mathf.Abs(b.min.x-Station.x),Mathf.Abs(b.max.x-Station.x),
                            Mathf.Abs(b.min.z-Station.z),Mathf.Abs(b.max.z-Station.z))>Radius+.002f)
                        throw new InvalidOperationException("Book display exceeds its bounded envelope.");
                }
                return true;

                void Book(string label,Vector3 at,float w,float d,float yaw,Material cover)
                {
                    var anchor=new GameObject(label).transform;anchor.SetParent(root.transform,false);
                    anchor.SetLocalPositionAndRotation(at,Quaternion.Euler(0,yaw,0));
                    Block("Deckel unten",.004f,new Vector3(w,.008f,d),cover);
                    Block("Sichtbare Seiten",.024f,new Vector3(w-.012f,.032f,d-.009f),paper);
                    Block("Deckel oben",.044f,new Vector3(w,.008f,d),cover);
                    void Block(string name,float y,Vector3 size,Material mat)
                    {
                        var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);obj.name=name;obj.transform.SetParent(anchor,false);
                        obj.transform.localPosition=Vector3.up*y;obj.transform.localScale=size;
                        Object.DestroyImmediate(obj.GetComponent<Collider>());
                        obj.GetComponent<MeshRenderer>().sharedMaterial=mat;
                    }
                }
                Material Tint(string name,Color c)
                {
                    var m=new Material(palette.shader){name=name,color=c};m.SetFloat("_Smoothness",.22f);
                    Save(m,"Front round table "+name+".mat");return m;
                }
                void Save(Object item,string label)
                {
                    var path=folder+"/"+label;
                    if(AssetDatabase.LoadMainAssetAtPath(path)){Object.DestroyImmediate(item);throw new InvalidOperationException(label);}
                    AssetDatabase.CreateAsset(item,path);
                    if(!AssetDatabase.Contains(item)){Object.DestroyImmediate(item);throw new InvalidOperationException(label);}
                    saved.Add(path);
                }
            }
            catch(Exception e)
            {
                if(root)Object.DestroyImmediate(root);
                foreach(var path in saved)AssetDatabase.DeleteAsset(path);
                Debug.LogWarning("Runder Büchertisch blieb unmontiert: "+e.Message);
                return false;
            }
        }

        static Mesh Profile()
        {
            var profile=new[]{new Vector2(.235f,0),new(.25f,.022f),new(.25f,.045f),
                new(.18f,.064f),new(.089f,.108f),new(.059f,.153f),new(.047f,.23f),new(.043f,.40f),
                new(.057f,.55f),new(.082f,.61f),new(.14f,.649f),new(.26f,.676f),new(.31f,.70f),
                new(.313f,.729f),new(.333f,.743f),new(.34f,.758f),new(.329f,Top)};
            const int segments=36,ring=segments+1;
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var ix=new List<int>();
            for(int y=0;y<profile.Length;y++)for(int x=0;x<=segments;x++)
            {
                float u=x/(float)segments,a=2*Mathf.PI*u;
                vertices.Add(new Vector3(profile[y].x*Mathf.Cos(a),profile[y].y,profile[y].x*Mathf.Sin(a)));
                uv.Add(new Vector2(u*2f,profile[y].y/.78f));
                if(x==segments||y==profile.Length-1)continue;
                int t=y*ring+x;
                ix.AddRange(new[]{t,t+ring,t+1,t+1,t+ring,t+ring+1});
            }
            Cap(profile[0],false);Cap(profile[profile.Length-1],true);
            var m=new Mesh{name="Gedrechselter Fuß, Tellerkante und Tischplatte"};
            m.SetVertices(vertices);m.SetUVs(0,uv);m.SetTriangles(ix,0);m.RecalculateNormals();
            m.RecalculateTangents();m.RecalculateBounds();return m;

            void Cap(Vector2 rim,bool top)
            {
                // Duplicate the rim so the two horizontal walnut faces have planar (not height-only) UVs.
                int center=vertices.Count;vertices.Add(Vector3.up*rim.y);uv.Add(new Vector2(.5f,.5f));
                int start=vertices.Count;
                for(int i=0;i<segments;i++)
                {
                    float a=2*Mathf.PI*i/segments,x=rim.x*Mathf.Cos(a),z=rim.x*Mathf.Sin(a);
                    vertices.Add(new Vector3(x,rim.y,z));uv.Add(new Vector2(x/(2f*Radius)+.5f,z/(2f*Radius)+.5f));
                    int now=start+i,next=start+(i+1)%segments;
                    if(top)ix.AddRange(new[]{center,next,now});else ix.AddRange(new[]{center,now,next});
                }
            }
        }
    }
}
