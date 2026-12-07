using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Federfuchs.Native.VeroQualia;

namespace Federfuchs.Native.Editor
{
    // Warm stained-glass lanterns, not additional realtime lights or interactables.
    internal static class CanonicalShopBookcaseLanterns
    {
        internal const string MountName="Bücherwand · Zwei kleine Honigglaslaternen";
        static readonly Vector3[] Stations={new(.117f,1.183f,.875f),new(.117f,1.674f,.663f)};
        internal static bool TryMount(Transform furnishings,Material palette)
        {
            if(!furnishings||!palette||!palette.shader||palette.shader.name!="Universal Render Pipeline/Lit"||
                EditorApplication.isPlayingOrWillChangePlaymode||
                !PrivateVeroQualia.SceneEligible(furnishings.gameObject.scene))return false;
            var anchor=furnishings.Find("eg-shop-west-bookshelf");
            if(!anchor||anchor.childCount<1||
                Vector3.Distance(anchor.position,new Vector3(-12.1f,.175f,5.20f))>.004f||
                Quaternion.Angle(anchor.rotation,Quaternion.identity)>.01f||
                Vector3.Distance(anchor.lossyScale,Vector3.one)>.002f)return false;
            var cabinet=anchor.Cast<Transform>().FirstOrDefault(t=>t.Find("Gerundete Bekrönung"));
            if(!cabinet||cabinet.Find(MountName)||!cabinet.TryGetComponent<BoxCollider>(out var shell)||!shell.enabled||shell.isTrigger||
                Vector3.Distance(cabinet.position,anchor.position)>.007f)return false;

            var floors=cabinet.Cast<Transform>().Where(t=>t.name=="Fachboden").ToArray();
            if(floors.Length!=9)return false;
            var possible=cabinet.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled&&!r.forceRenderingOff).ToArray();
            foreach(var station in Stations)
            {
                var trays=floors.Where(t=>Mathf.Abs(t.localPosition.y+t.localScale.y*.5f-station.y)<.001f&&
                    Mathf.Abs(t.localPosition.z-.769f)<.001f).ToArray();
                if(trays.Length!=1)return false;
                var floor=trays[0];
                if(Mathf.Abs(station.x-floor.localPosition.x)+.051f>floor.localScale.x*.5f||
                    Mathf.Abs(station.z-floor.localPosition.z)+.051f>floor.localScale.z*.5f)return false;
                var occupancy=new Bounds(cabinet.TransformPoint(station+Vector3.up*.116f),new Vector3(.102f,.226f,.102f));
                if(possible.Any(r=>r.transform!=floor&&r.bounds.Intersects(occupancy)))return false;
                if(occupancy.max.x>shell.bounds.max.x-.04f)return false;
            }
            var folder=Path.GetDirectoryName(cabinet.gameObject.scene.path)?.Replace('\\','/');
            if(string.IsNullOrEmpty(folder))return false;
            var saved=new List<string>();
            GameObject holder=null;
            try
            {
                var material=Mat("Shop lantern aged metal",new Color(.31f,.19f,.069f),.68f);
                var ochre=Mat("Shop lantern ochre glass",new Color(.40f,.17f,.024f),.0f);
                var gold=Mat("Shop lantern warm glass",new Color(.56f,.295f,.055f),.0f);
                Glow(ochre,new Color(.30f,.106f,.012f));Glow(gold,new Color(.49f,.193f,.026f));
                var mesh=Build();
                if(mesh.vertexCount>900||mesh.bounds.size.x>.10f||mesh.bounds.size.z>.10f||mesh.bounds.max.y>.224f)
                {UnityEngine.Object.DestroyImmediate(mesh);throw new InvalidOperationException("Lantern mesh exceeds its shelf envelope.");}
                Save(mesh,"Shop lantern paired geometry.asset");
                holder=new GameObject(MountName);holder.transform.SetParent(cabinet,false);
                foreach(var station in Stations)
                {
                    var g=new GameObject("Laterne");g.transform.SetParent(holder.transform,false);g.transform.localPosition=station;
                    g.AddComponent<MeshFilter>().sharedMesh=mesh;
                    g.AddComponent<MeshRenderer>().sharedMaterials=new[]{material,ochre,gold};
                }
                return true;
            }
            catch(Exception e)
            {
                if(holder)UnityEngine.Object.DestroyImmediate(holder);
                foreach(var path in saved)AssetDatabase.DeleteAsset(path);
                Debug.LogWarning("Federfuchs: Regallaternen nicht montiert: "+e.Message);return false;
            }

            Material Mat(string label,Color c,float metal)
            {
                var m=new Material(palette.shader){name=label,color=c};
                m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",.27f);
                Save(m,label+".mat");return m;
            }
            void Glow(Material m,Color color)
            {
                m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",color);
                m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;
                EditorUtility.SetDirty(m);
            }
            void Save(UnityEngine.Object asset,string label)
            {
                var path=folder+"/"+label;
                if(AssetDatabase.LoadMainAssetAtPath(path))
                {UnityEngine.Object.DestroyImmediate(asset);throw new InvalidOperationException("Lantern asset already exists.");}
                AssetDatabase.CreateAsset(asset,path);saved.Add(path);
            }
        }

        static Mesh Build()
        {
            var v=new List<Vector3>();var indices=new[]{new List<int>(),new List<int>(),new List<int>()};
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int mat)
            {
                int i=v.Count;v.AddRange(new[]{a,b,c,d});indices[mat].AddRange(new[]{i,i+1,i+2,i,i+2,i+3});
            }
            Vector3 P(float r,float y,int k,float f=0)
            {
                float a=(k+.5f+f)*Mathf.PI/4f;
                return new Vector3(r*Mathf.Cos(a),y,r*Mathf.Sin(a));
            }
            void Shell(float y0,float r0,float y1,float r1,int mat)
            {
                for(int i=0;i<8;i++)Quad(P(r0,y0,i),P(r1,y1,i),P(r1,y1,i+1),P(r0,y0,i+1),mat);
            }
            Shell(0,.032f,.009f,.047f,0);Shell(.009f,.047f,.018f,.047f,0);Shell(.018f,.047f,.034f,.038f,0);
            Shell(.148f,.038f,.159f,.045f,0);Shell(.159f,.045f,.187f,.023f,0);Shell(.187f,.023f,.193f,.009f,0);
            for(int i=0;i<8;i++)
            {
                Quad(P(.039f,.034f,i),P(.039f,.149f,i),P(.039f,.149f,i+1),P(.039f,.034f,i+1),i%3==0?1:2);
                Quad(P(.040f,.029f,i,-.038f),P(.040f,.152f,i,-.038f),P(.040f,.152f,i,.038f),P(.040f,.029f,i,.038f),0);
            }
            // Small open ring over the lid; curved but bounded.
            for(int i=0;i<12;i++)
            {
                float a=i*Mathf.PI/6,b=(i+1)*Mathf.PI/6;
                Vector3 R(float t,float r)=>new Vector3(r*Mathf.Cos(t),.206f+r*Mathf.Sin(t),0);
                Quad(R(a,.010f),R(a,.015f),R(b,.015f),R(b,.010f),0);
                Quad(R(b,.010f),R(b,.015f),R(a,.015f),R(a,.010f),0);
            }
            var mesh=new Mesh{name="Achteckige Honigglaslaterne",subMeshCount=3};
            mesh.SetVertices(v);for(int i=0;i<3;i++)mesh.SetTriangles(indices[i],i);
            mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
    }
}
