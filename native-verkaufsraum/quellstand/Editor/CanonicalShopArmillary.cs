using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Federfuchs.Native.VeroQualia;

namespace Federfuchs.Native.Editor
{
    // Private static centerpiece on the measured display table, not a clickable object.
    internal static class CanonicalShopArmillary
    {
        internal const string MountName="Büchertisch · Kleine Messing-Armillarsphäre";
        static readonly Vector3 Station=new(-.118f,.80f,.163f);
        static readonly Vector3 HalfExtents=new(.081f,.122f,.081f);
        internal static bool TryMount(Transform furnishings,Material palette)
        {
            if(!furnishings||!palette||!palette.shader||palette.shader.name!="Universal Render Pipeline/Lit"||
                EditorApplication.isPlayingOrWillChangePlaymode||
                !PrivateVeroQualia.SceneEligible(furnishings.gameObject.scene))return false;
            var table=furnishings.Find("rough-shop-display/Provisorisch · Büchertisch");
            var top=table?table.Find("Tischplatte"):null;
            var owned=table?table.Find("Büchertisch · Einbände und Fundstücke"):null;
            if(!table||!top||!owned||table.Find(MountName)||!table.TryGetComponent<BoxCollider>(out var solid)||
                !solid.enabled||solid.isTrigger||!top.TryGetComponent<MeshFilter>(out var topMesh)||!topMesh.sharedMesh||
                topMesh.sharedMesh.name!="Büchertisch · weiches Oval"||
                Quaternion.Angle(table.rotation,Quaternion.identity)>.01f||
                Vector3.Distance(table.lossyScale,Vector3.one)>.002f||
                Vector3.Distance(table.position,new Vector3(-7.50f,.175f,4.55f))>.005f)return false;
            var origin=table.TransformPoint(Station);
            var budget=new Bounds(origin+Vector3.up*(HalfExtents.y+.003f),2f*HalfExtents);
            var scene=table.gameObject.scene.GetPhysicsScene();
            Physics.SyncTransforms();
            if(!scene.IsValid())return false;
            foreach(float x in new[]{-1f,0f,1f})foreach(float z in new[]{-1f,0f,1f})
                if(!scene.Raycast(origin+new Vector3(.06f*x,.018f,.06f*z),Vector3.down,out var hit,.031f,~0,QueryTriggerInteraction.Ignore)||
                    hit.collider!=solid||Mathf.Abs(hit.point.y-origin.y)>.005f)return false;
            var hits=new Collider[16];
            int count=scene.OverlapBox(budget.center,budget.extents,hits,Quaternion.identity,~0,QueryTriggerInteraction.Ignore);
            if(count>=hits.Length||hits.Take(count).Any(c=>c&&c!=solid))return false;
            // Each display material is batched across multiple props; audit its real triangles, not the broad renderer boxes.
            foreach(var filter in owned.GetComponentsInChildren<MeshFilter>(false))
            {
                if(!filter.sharedMesh||!filter.sharedMesh.isReadable)return false;
                var mesh=filter.sharedMesh;
                var points=mesh.vertices.Select(p=>filter.transform.TransformPoint(p)).ToArray();
                var ix=mesh.triangles;
                for(int i=0;i<ix.Length;i+=3)
                {
                    var b=new Bounds(points[ix[i]],Vector3.zero);b.Encapsulate(points[ix[i+1]]);b.Encapsulate(points[ix[i+2]]);
                    if(b.Intersects(budget))return false;
                }
            }
            var folder=Path.GetDirectoryName(table.gameObject.scene.path)?.Replace('\\','/');
            if(string.IsNullOrEmpty(folder))return false;
            var saved=new List<string>();
            GameObject holder=null;
            try
            {
                var m=MeshForInstrument();
                if(m.vertexCount>2300||m.bounds.min.y<-.001f||
                    Mathf.Abs(m.bounds.min.x)>HalfExtents.x||m.bounds.max.x>HalfExtents.x||
                    Mathf.Abs(m.bounds.min.z)>HalfExtents.z||m.bounds.max.z>HalfExtents.z||m.bounds.max.y>.244f)
                {UnityEngine.Object.DestroyImmediate(m);return false;}
                Save(m,"Shop armillary mesh.asset");
                var mats=new[]{Mat("Aged cast brass",new Color(.44f,.271f,.103f),.68f,.40f),
                    Mat("Armillary dark foot",new Color(.16f,.102f,.063f),.30f,.29f)};
                holder=new GameObject(MountName);holder.transform.SetParent(table,false);holder.transform.localPosition=Station;
                holder.AddComponent<MeshFilter>().sharedMesh=m;
                holder.AddComponent<MeshRenderer>().sharedMaterials=mats;
                return true;
            }
            catch(Exception e)
            {
                if(holder)UnityEngine.Object.DestroyImmediate(holder);
                foreach(var path in saved)AssetDatabase.DeleteAsset(path);
                Debug.LogWarning("Federfuchs: Armillarsphäre nicht montiert: "+e.Message);return false;
            }
            Material Mat(string name,Color color,float metal,float smooth)
            {
                var m=new Material(palette.shader){name=name,color=color};
                m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",smooth);
                Save(m,name+".mat");return m;
            }
            void Save(UnityEngine.Object asset,string label)
            {
                var path=folder+"/"+label;
                if(AssetDatabase.LoadMainAssetAtPath(path))
                {UnityEngine.Object.DestroyImmediate(asset);throw new InvalidOperationException("Armillary asset already exists.");}
                AssetDatabase.CreateAsset(asset,path);saved.Add(path);
            }
        }

        static Mesh MeshForInstrument()
        {
            var v=new List<Vector3>();var indices=new[]{new List<int>(),new List<int>()};
            void Tube(float radius,float wire,Vector3 center,Quaternion rotation,int material)
            {
                const int major=32,minor=6;
                int start=v.Count;
                for(int i=0;i<major;i++)
                {
                    float t=i*2*Mathf.PI/major;
                    var r=new Vector3(Mathf.Cos(t),0,Mathf.Sin(t));
                    for(int j=0;j<minor;j++)
                    {
                        float u=j*2*Mathf.PI/minor;
                        v.Add(center+rotation*(r*(radius+wire*Mathf.Cos(u))+Vector3.up*(wire*Mathf.Sin(u))));
                        int a=start+i*minor+j,b=start+((i+1)%major)*minor+j;
                        int c=start+((i+1)%major)*minor+(j+1)%minor,d=start+i*minor+(j+1)%minor;
                        indices[material].AddRange(new[]{a,d,c,a,c,b});
                    }
                }
            }
            void Lathe(float[] radii,float[] heights,int mat)
            {
                const int n=24;
                int start=v.Count;
                for(int r=0;r<radii.Length;r++)for(int j=0;j<n;j++)
                {
                    float t=j*2*Mathf.PI/n;
                    v.Add(new Vector3(radii[r]*Mathf.Cos(t),heights[r],radii[r]*Mathf.Sin(t)));
                    if(r==radii.Length-1)continue;
                    int a=start+r*n+j,b=start+r*n+(j+1)%n,c=b+n,d=a+n;
                    if(radii[r+1]>0f)indices[mat].AddRange(new[]{a,d,c});
                    if(radii[r]>0f)indices[mat].AddRange(new[]{a,c,b});
                }
            }
            Lathe(new[]{0f,.056f,.062f,.059f,.041f,.037f,0f},new[]{0f,0f,.006f,.013f,.018f,.023f,.023f},1);
            Lathe(new[]{0f,.024f,.025f,.012f,.011f,.023f,0f},new[]{.02f,.02f,.034f,.046f,.059f,.070f,.071f},0);
            Tube(.051f,.0025f,new Vector3(0,.014f,0),Quaternion.identity,0);
            var centre=new Vector3(0,.147f,0);
            Tube(.074f,.0027f,centre,Quaternion.Euler(90,0,0),0);
            Tube(.067f,.0021f,centre,Quaternion.Euler(28,0,17),0);
            Tube(.061f,.0018f,centre,Quaternion.Euler(55,74,-12),0);
            Tube(.056f,.0015f,centre,Quaternion.Euler(90,85,0),0);
            Lathe(new[]{0f,.009f,.013f,.009f,0f},new[]{.134f,.138f,.147f,.157f,.160f},0);
            var mesh=new Mesh{name="Armillarsphäre aus patiniertem Messing",subMeshCount=2};
            mesh.SetVertices(v);for(int i=0;i<indices.Length;i++)mesh.SetTriangles(indices[i],i);
            mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
    }
}
