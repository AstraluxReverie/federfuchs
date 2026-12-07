using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Federfuchs.Native.VeroQualia;

namespace Federfuchs.Native.Editor
{
    // Private shop-side visual finish; the hinged leaf and stage curtain are independent.
    internal static class CanonicalShopSalonRecovery
    {
        const string Group="Salon · Bogen und gebundene Vorhänge";
        const float WallX=6.29325035f, Z=2.61629509f, Side=.66f, Sill=2.35f;
        const float FaceX=WallX-.110f;
        internal static bool TryMount(Transform world,Material palette)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || !world || !palette || !palette.shader ||
               palette.shader.name!="Universal Render Pipeline/Lit" ||
               Vector3.Distance(world.position,Vector3.zero)>.001f||
               Quaternion.Angle(world.rotation,Quaternion.identity)>.01f||Vector3.Distance(world.lossyScale,Vector3.one)>.001f||
               !PrivateVeroQualia.SceneEligible(world.gameObject.scene) || world.Find(Group))return false;
            var floor=world.Find("Erdgeschoss");
            if(!floor)return false;
            Physics.SyncTransforms();
            var boxes=floor.GetComponentsInChildren<BoxCollider>(true);
            var solids=boxes.Where(b=>b.name.StartsWith("partition/1/14/",StringComparison.Ordinal)).ToArray();
            if(solids.Length!=3||solids.Any(b=>!b.enabled||b.isTrigger))return false;
            var lintel=solids.SingleOrDefault(x=>x.name=="partition/1/14/1");
            if(!lintel||Mathf.Abs(lintel.bounds.min.x-FaceX)>.012f||
               Mathf.Abs(lintel.bounds.min.y-Sill)>.012f||Mathf.Abs(lintel.bounds.center.z-Z)>.012f||
               Mathf.Abs(lintel.bounds.size.z-2f*Side)>.015f)return false;
            var doors=floor.GetComponentsInChildren<CanonicalPortal>(true).Where(p=>p.PortalId=="salon").ToArray();
            if(doors.Length!=1||doors[0].Sealed||!doors[0].Leaf||!doors[0].LeafCollider||
               !doors[0].LeafCollider.enabled||doors[0].LeafCollider.isTrigger||
               Mathf.Abs(doors[0].OpenAngleDegrees+90f)>.1f||
               Quaternion.Angle(doors[0].Leaf.localRotation,Quaternion.identity)>.01f)return false;
            Bounds leafSweep=Sweep(doors[0].Leaf,doors[0].LeafCollider,doors[0].OpenAngleDegrees);
            string folder=Path.GetDirectoryName(world.gameObject.scene.path)?.Replace('\\','/');
            if(string.IsNullOrEmpty(folder))return false;
            var created=new List<string>();
            var holder=new GameObject(Group).transform;
            holder.SetParent(world,false);
            try
            {
                var oak=MaterialFor("Shop Salon oak",new Color(.25f,.138f,.075f),.34f,0f);
                var bordeaux=MaterialFor("Shop Salon Bordeaux",new Color(.255f,.047f,.066f),.22f,0f);
                var tie=MaterialFor("Shop Salon brass",new Color(.48f,.29f,.11f),.39f,.68f);
                // Inner edge stays above the existing square lintel; no arched cut in the building.
                var arch=BuildArch();
                var archPath=folder+"/Shop Salon circular top.asset";
                if(AssetDatabase.LoadMainAssetAtPath(archPath))throw new InvalidOperationException("Salon roof trim exists.");
                AssetDatabase.CreateAsset(arch,archPath);created.Add(archPath);
                var crown=new GameObject("Gewölbter Holzkranz").transform;crown.SetParent(holder,false);
                crown.gameObject.AddComponent<MeshFilter>().sharedMesh=arch;
                crown.gameObject.AddComponent<MeshRenderer>().sharedMaterial=oak;
                foreach(float side in new[]{-1f,1f})
                {
                    Box("Holzlaibung",FaceX-.029f,1.30f,Z+side*.748f,.057f,2.25f,.100f,oak);
                    for(int i=0;i<5;i++)
                    {
                        float dz=.815f+i*.022f;
                        Box("Gebundene Samtfalte",FaceX-.054f-i%2*.008f,1.25f,Z+side*dz,
                            .053f+(i%2)*.012f,2.087f,.025f,bordeaux);
                    }
                    Box("Seitliches Raffband",FaceX-.087f,1.18f,Z+side*.852f,.018f,.035f,.142f,tie);
                }
                foreach(var r in holder.GetComponentsInChildren<Renderer>(true))
                {
                    var b=r.bounds;
                    // Need geometric clearance both when closed and through full movement.
                    bool clearOpening=b.min.y>=Sill+.019f||b.max.z<=Z-Side-.012f||b.min.z>=Z+Side+.012f;
                    if(!clearOpening||b.Intersects(leafSweep)||b.min.y<.175f-.001f||b.max.x>FaceX+.002f)
                        throw new InvalidOperationException("Shop-side trim enters a live opening or door sweep.");
                }
                return true;
            }
            catch(Exception e)
            {
                UnityEngine.Object.DestroyImmediate(holder.gameObject);
                foreach(var path in created)AssetDatabase.DeleteAsset(path);
                Debug.LogWarning("Der Salonrahmen blieb unverändert: "+e.Message);
                return false;
            }

            Material MaterialFor(string label,Color color,float smooth,float metallic)
            {
                string path=folder+"/"+label+".mat";
                if(AssetDatabase.LoadMainAssetAtPath(path))throw new InvalidOperationException("Salon material exists.");
                var mat=new Material(palette.shader){name=label,color=color};
                mat.SetFloat("_Smoothness",smooth);mat.SetFloat("_Metallic",metallic);
                AssetDatabase.CreateAsset(mat,path);created.Add(path);
                return mat;
            }
            void Box(string label,float x,float y,float z,float w,float h,float d,Material mat)
            {
                var node=GameObject.CreatePrimitive(PrimitiveType.Cube);
                node.name=label;node.transform.SetParent(holder,false);
                node.transform.position=new Vector3(x,y,z);node.transform.localScale=new Vector3(w,h,d);
                UnityEngine.Object.DestroyImmediate(node.GetComponent<Collider>());
                node.GetComponent<MeshRenderer>().sharedMaterial=mat;
            }
        }

        static Mesh BuildArch()
        {
            var v=new List<Vector3>();var indices=new List<int>();var uv=new List<Vector2>();
            void Quad(int a,int b,int c,int d){indices.AddRange(new[]{a,b,c,a,c,d});}
            const int steps=32;
            for(int i=0;i<=steps;i++)
            {
                float t=i/(float)steps;float y=Mathf.Sin(t*Mathf.PI),z=Mathf.Cos(t*Mathf.PI);
                v.Add(new Vector3(FaceX-.066f,Sill+.024f+.245f*y,Z+.703f*z));
                v.Add(new Vector3(FaceX-.066f,Sill+.024f+.335f*y,Z+.803f*z));
                v.Add(new Vector3(FaceX,Sill+.024f+.245f*y,Z+.703f*z));
                v.Add(new Vector3(FaceX,Sill+.024f+.335f*y,Z+.803f*z));
                uv.AddRange(new[]{new Vector2(t,0),new Vector2(t,1),new Vector2(t,0),new Vector2(t,1)});
                if(i==steps)continue;
                int a=4*i;
                Quad(a,a+1,a+5,a+4); Quad(a+2,a+6,a+7,a+3);
                Quad(a,a+2,a+6,a+4); Quad(a+1,a+5,a+7,a+3);
            }
            Quad(0,1,3,2);Quad(128,130,131,129);
            var m=new Mesh{name="Shop Salon gewölbtes Holzprofil"};
            m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(indices,0);m.RecalculateNormals();m.RecalculateBounds();
            return m;
        }

        static Bounds Sweep(Transform hinge,BoxCollider leaf,float degrees)
        {
            var result=new Bounds(hinge.position,Vector3.zero);float radius=0f;
            foreach(float x in new[]{-.5f,.5f})foreach(float y in new[]{-.5f,.5f})foreach(float z in new[]{-.5f,.5f})
            {
                var p=leaf.transform.TransformPoint(leaf.center+Vector3.Scale(leaf.size,new Vector3(x,y,z)))-hinge.position;
                radius=Mathf.Max(radius,new Vector2(p.x,p.z).magnitude);
                for(int i=0;i<=180;i++)result.Encapsulate(hinge.position+Quaternion.AngleAxis(degrees*i/180f,Vector3.up)*p);
            }
            // Half a sampling step bounded by arc length, plus 12 mm build/physics reserve.
            result.Expand(2*(.012f+radius*Mathf.Deg2Rad*Mathf.Abs(degrees)/360f));
            return result;
        }
    }
}
