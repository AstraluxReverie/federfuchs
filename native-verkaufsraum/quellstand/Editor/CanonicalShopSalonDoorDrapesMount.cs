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
    internal static class CanonicalShopSalonDoorDrapesMount
    {
        internal const string Name="Salon · Samtvorhang am Durchgang";
        const string Trim="Salon · Bogen und gebundene Vorhänge";
        const float BackFace=6.40325035f, TrackX=6.452f, Z=2.61629509f, Edge=.649f, FoldWidth=.644f;
        const float ClothBottom=.199f, ClothTop=2.308f, TrackY=2.331f;

        internal static bool TryMount(Transform world)
        {
            if(!world||EditorApplication.isPlayingOrWillChangePlaymode||
                !PrivateVeroQualia.SceneEligible(world.gameObject.scene)||world.Find(Name)||
                world.position.sqrMagnitude>.000001f||Quaternion.Angle(world.rotation,Quaternion.identity)>.01f||
                Vector3.Distance(world.lossyScale,Vector3.one)>.001f)
                return false;

            var floor=world.Find("Erdgeschoss");
            var trim=world.Find(Trim);
            var cloth=trim?trim.Find("Gebundene Samtfalte"):null;
            var metal=trim?trim.Find("Seitliches Raffband"):null;
            if(!floor||!cloth||!metal||!cloth.TryGetComponent<MeshRenderer>(out var textile)||
                !metal.TryGetComponent<MeshRenderer>(out var tie)||!Valid(textile.sharedMaterial)||!Valid(tie.sharedMaterial))
                return false;

            Physics.SyncTransforms();
            var portals=floor.GetComponentsInChildren<CanonicalPortal>(false).Where(p=>p.PortalId=="salon").ToArray();
            if(portals.Length!=1)return false;
            var portal=portals[0];
            if(portal.Sealed||!portal.Leaf||!portal.LeafCollider||!portal.LeafCollider.enabled||portal.LeafCollider.isTrigger||
                Mathf.Abs(portal.OpenAngleDegrees+90f)>.1f||
                Quaternion.Angle(portal.Leaf.localRotation,Quaternion.identity)>.01f)
                return false;

            // Both rail ends must be physically backed by the existing jamb, not a decorative arch.
            var bounds=floor.GetComponentsInChildren<BoxCollider>(false);
            foreach(float side in new[]{-1f,1f})
            {
                var id=side<0?"partition/1/14/0":"partition/1/14/2";
                var o=bounds.Where(c=>c.name==id&&c.enabled&&!c.isTrigger).ToArray();
                var test=new Ray(new Vector3(TrackX+.045f,TrackY,Z+side*.704f),Vector3.left);
                if(o.Length!=1||Mathf.Abs(o[0].bounds.max.x-BackFace)>.006f||
                    !o[0].Raycast(test,out var hit,.112f)||Vector3.Dot(hit.normal,Vector3.right)<.99f)
                    return false;
            }
            if(!SweepOutside(portal))return false;
            string folder=Path.GetDirectoryName(world.gameObject.scene.path)?.Replace('\\','/');
            if(string.IsNullOrEmpty(folder))return false;
            string save=folder+"/Shop salon private door curtain.asset";
            if(AssetDatabase.LoadMainAssetAtPath(save))return false;

            GameObject holder=null;
            Mesh mesh=null;
            try
            {
                mesh=BuildCloth();
                if(Mathf.Abs(mesh.bounds.max.z-FoldWidth)>.001f||mesh.bounds.min.x<-.026f||
                    mesh.bounds.max.x>.026f||mesh.bounds.min.y<ClothBottom-.001f||
                    mesh.bounds.max.y>ClothTop+.001f)
                    throw new InvalidOperationException("Cloth extends outside the independently checked passage envelope.");
                AssetDatabase.CreateAsset(mesh,save);
                if(!AssetDatabase.Contains(mesh))throw new InvalidOperationException("Cloth asset was not saved.");
                holder=new GameObject(Name);
                holder.transform.SetParent(world,false);
                var south=Panel("Südlicher Samtflügel",new Vector3(TrackX,0,Z-Edge),Quaternion.identity);
                var north=Panel("Nördlicher Samtflügel",new Vector3(TrackX,0,Z+Edge),Quaternion.Euler(0,180f,0));
                Bar("Messingstange",new Vector3(TrackX,TrackY,Z),new Vector3(.026f,.024f,1.42f));
                foreach(float side in new[]{-1f,1f})
                    Bar("Getragene Befestigung",new Vector3((TrackX+BackFace)*.5f,TrackY,Z+side*.704f),
                        new Vector3(TrackX-BackFace+.014f,.034f,.038f));

                var use=holder.AddComponent<CanonicalShopSalonDoorDrapes>();
                if(!use.Bind(portal,south,north))
                    throw new InvalidOperationException("Existing live leaf did not qualify.");
                return true;

                Transform Panel(string label,Vector3 position,Quaternion orientation)
                {
                    var g=new GameObject(label);g.transform.SetParent(holder.transform,false);
                    g.transform.SetPositionAndRotation(position,orientation);
                    g.AddComponent<MeshFilter>().sharedMesh=mesh;
                    g.AddComponent<MeshRenderer>().sharedMaterial=textile.sharedMaterial;
                    return g.transform;
                }

                void Bar(string label,Vector3 at,Vector3 size)
                {
                    var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
                    g.name=label;g.transform.SetParent(holder.transform,false);
                    g.transform.position=at;g.transform.localScale=size;
                    Object.DestroyImmediate(g.GetComponent<Collider>());
                    g.GetComponent<MeshRenderer>().sharedMaterial=tie.sharedMaterial;
                }
            }
            catch(Exception e)
            {
                if(holder)Object.DestroyImmediate(holder);
                if(mesh)
                {
                    if(AssetDatabase.Contains(mesh))AssetDatabase.DeleteAsset(save);
                    else Object.DestroyImmediate(mesh);
                }
                Debug.LogWarning("Salonvorhang blieb unmontiert: "+e.Message);
                return false;
            }
        }

        static bool Valid(Material m)=>m&&m.shader&&m.shader.name=="Universal Render Pipeline/Lit";

        static bool SweepOutside(CanonicalPortal portal)
        {
            float max=float.NegativeInfinity,radius=0f;
            var leaf=portal.LeafCollider;
            foreach(float x in new[]{-.5f,.5f})foreach(float y in new[]{-.5f,.5f})foreach(float z in new[]{-.5f,.5f})
            {
                var p=leaf.transform.TransformPoint(leaf.center+Vector3.Scale(leaf.size,new Vector3(x,y,z)))-portal.Leaf.position;
                radius=Mathf.Max(radius,new Vector2(p.x,p.z).magnitude);
                for(int i=0;i<=90;i++)
                {
                    var at=portal.Leaf.position+Quaternion.AngleAxis(-i,Vector3.up)*p;
                    max=Mathf.Max(max,at.x);
                }
            }
            float padding=.015f+radius*Mathf.Deg2Rad*.5f;
            return float.IsFinite(max)&&max+padding<BackFace-.01f;
        }

        static Mesh BuildCloth()
        {
            const int strips=24,rows=8,side=(strips+1)*(rows+1);
            var vertices=new List<Vector3>(side*2);
            var uv=new List<Vector2>(side*2);
            var indices=new List<int>(strips*rows*12);
            for(int f=0;f<2;f++)
            for(int v=0;v<=rows;v++)
            for(int z=0;z<=strips;z++)
            {
                float u=z/(float)strips, h=v/(float)rows;
                float fold=.018f*Mathf.Sin(2f*Mathf.PI*6f*u)+.003f*Mathf.Sin(2f*Mathf.PI*(3f*u+h));
                float hem=(1f-h)*.012f*(.5f+.5f*Mathf.Cos(2f*Mathf.PI*6f*u));
                vertices.Add(new Vector3(fold,Mathf.Lerp(ClothBottom,ClothTop,h)+hem,FoldWidth*u));
                uv.Add(new Vector2(u,h));
                if(v==rows||z==strips)continue;
                int a=f*side+v*(strips+1)+z,b=a+1,c=a+strips+1,d=c+1;
                if(f==0)indices.AddRange(new[]{a,b,c,b,d,c});
                else indices.AddRange(new[]{a,c,b,b,c,d});
            }
            var m=new Mesh{name="Zweiseitiger Samtvorhang in gefalteten Bahnen"};
            m.SetVertices(vertices);m.SetUVs(0,uv);m.SetTriangles(indices,0);m.RecalculateNormals();
            m.RecalculateTangents();m.RecalculateBounds();
            return m;
        }
    }
}
