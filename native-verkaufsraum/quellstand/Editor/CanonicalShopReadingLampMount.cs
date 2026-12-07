using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Federfuchs.Native.VeroQualia;

namespace Federfuchs.Native.Editor
{
    // One small shaded task light on the existing oval, not a new walkable object.
    internal static class CanonicalShopReadingLampMount
    {
        internal const string Name="eg-shop-reading-lamp";
        const string Table="rough-shop-display/Provisorisch · Büchertisch";
        static readonly Vector3 Station=new(-.590f,.800f,.160f);
        static readonly Vector2 Half=new(.066f,.064f);
        const float Height=.369f;
        const int Segments=24;

        internal static bool TryMount(Transform furnishings,Material palette)
        {
            if(!furnishings||!palette||!palette.shader||palette.shader.name!="Universal Render Pipeline/Lit"||
                EditorApplication.isPlayingOrWillChangePlaymode||
                !PrivateVeroQualia.SceneEligible(furnishings.gameObject.scene))return false;
            var table=furnishings.Find(Table);
            var top=table?table.Find("Tischplatte"):null;
            var chair=furnishings.Find(CanonicalShopReadingSeatMount.Chair);
            if(!table||table.Find(Name)||!top||!chair||!chair.TryGetComponent<CanonicalSalonSeat>(out var seat)||
                Vector3.Distance(table.position,new Vector3(-7.50f,.175f,4.55f))>.005f||
                Quaternion.Angle(table.rotation,Quaternion.identity)>.01f||Vector3.Distance(table.lossyScale,Vector3.one)>.002f||
                !table.TryGetComponent<BoxCollider>(out var hull)||!hull.enabled||hull.isTrigger||
                !top.TryGetComponent<MeshFilter>(out var filter)||!filter.sharedMesh||!filter.sharedMesh.isReadable||
                filter.sharedMesh.name!="Büchertisch · weiches Oval")return false;
            Physics.SyncTransforms();
            var scene=table.gameObject.scene.GetPhysicsScene();
            if(!scene.IsValid())return false;
            var center=table.TransformPoint(Station);
            const float reserve=.004f;
            foreach(float x in new[]{-1f,0f,1f})foreach(float z in new[]{-1f,0f,1f})
            {
                var probe=Station+new Vector3(x*(Half.x+reserve),0,z*(Half.y+reserve));
                if(!SupportedByMesh(filter,table,probe)||
                    !hull.Raycast(new Ray(table.TransformPoint(probe)+Vector3.up*.015f,Vector3.down),out var hit,.031f)||
                    Mathf.Abs(hit.point.y-center.y)>.006f||Vector3.Dot(hit.normal,Vector3.up)<.99f)return false;
            }
            // Ignore the tabletop and near edge below the contact plane, not the books,
            // moving visitor or neighbouring furniture above it.
            var bounds=new Bounds(center+Vector3.up*(Height*.5f+.002f),
                new Vector3((Half.x+reserve)*2f,Height-.004f,(Half.y+reserve)*2f));
            var hits=new Collider[20];
            int count=scene.OverlapBox(bounds.center,bounds.extents,hits,Quaternion.identity,~0,QueryTriggerInteraction.Ignore);
            if(count>=hits.Length||hits.Take(count).Any(c=>c&&c!=hull))return false;
            foreach(var r in table.GetComponentsInChildren<MeshRenderer>())
            {
                if(r.transform==top||!r.enabled||r.forceRenderingOff||!r.bounds.Intersects(bounds))continue;
                if(!r.TryGetComponent<MeshFilter>(out var other)||!other.sharedMesh||!other.sharedMesh.isReadable||
                    TouchesTriangleBounds(other,bounds))return false;
            }
            var folder=Path.GetDirectoryName(table.gameObject.scene.path)?.Replace('\\','/');
            if(string.IsNullOrEmpty(folder))return false;
            var paths=new List<string>();
            var owned=new List<UnityEngine.Object>();
            GameObject holder=null;
            try
            {
                var metal=MakeMaterial("Leseinsel · patiniertes Messing",new Color(.44f,.272f,.105f),.68f,.27f);
                var green=MakeMaterial("Leseinsel · grüner Lampenschirm",new Color(.074f,.165f,.103f),.08f,.30f);
                var glass=MakeMaterial("Leseinsel · warmer Opalkern",new Color(.68f,.525f,.326f),0f,.26f);
                glass.SetColor("_EmissionColor",new Color(.21f,.115f,.045f,1f));
                glass.EnableKeyword("_EMISSION");glass.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;
                EditorUtility.SetDirty(glass);
                holder=new GameObject(Name);holder.transform.SetParent(table,false);holder.transform.localPosition=Station;
                var brass=Lathe("Gedrehter Messingfuß und Schaft",Vector3.zero,
                    new[]{
                        new Vector2(0,0),new Vector2(.051f,0),new Vector2(.056f,.004f),new Vector2(.056f,.012f),
                        new Vector2(.045f,.021f),new Vector2(.027f,.027f),new Vector2(.014f,.037f),
                        new Vector2(.011f,.055f),new Vector2(.008f,.270f),new Vector2(.013f,.283f),
                        new Vector2(.013f,.325f),new Vector2(0,.325f)});
                var shade=Lathe("Geschwungene Emailleschale",new Vector3(0,0,-.004f),
                    new[]{new Vector2(.045f,.287f),new Vector2(.052f,.287f),new Vector2(.051f,.295f),
                        new Vector2(.041f,.315f),new Vector2(.024f,.336f),new Vector2(.010f,.347f),
                        new Vector2(0,.347f)});
                var opal=Lathe("Opaldiffusor",new Vector3(0,0,-.004f),
                    new[]{new Vector2(0,.282f),new Vector2(.021f,.282f),new Vector2(.040f,.284f),
                        new Vector2(.045f,.287f),new Vector2(.042f,.291f),new Vector2(0,.292f)});
                Part(brass,metal);Part(shade,green);var diffuser=Part(opal,glass);
                var tap=holder.AddComponent<BoxCollider>();tap.center=new Vector3(0,.195f,0);
                tap.size=new Vector3(.126f,.310f,.126f);tap.isTrigger=true;
                var lightNode=new GameObject("Warmer Lichtkegel der Leseinsel");
                lightNode.transform.SetParent(holder.transform,false);
                lightNode.transform.localPosition=new Vector3(0,.275f,-.004f);
                // Aim over the nearby edge toward the chair and text, not the entrance.
                lightNode.transform.localRotation=Quaternion.LookRotation(new Vector3(.25f,-.92f,-.29f),Vector3.forward);
                var light=lightNode.AddComponent<Light>();light.type=LightType.Spot;
                light.intensity=.29f;light.range=1.38f;light.spotAngle=59f;light.innerSpotAngle=32f;
                light.shadows=LightShadows.None;light.useColorTemperature=true;light.colorTemperature=2480f;
                var binding=holder.AddComponent<CanonicalShopLampRecoveryUse>();
                binding.TapTarget=tap;binding.Light=light;binding.Shade=diffuser;
                return true;
            }
            catch(Exception e)
            {
                if(holder)UnityEngine.Object.DestroyImmediate(holder);
                foreach(var path in paths)AssetDatabase.DeleteAsset(path);
                foreach(var a in owned)if(a&&!AssetDatabase.Contains(a))UnityEngine.Object.DestroyImmediate(a);
                Debug.LogWarning("Leseinsel-Leuchte blieb unmontiert: "+e.Message);
                return false;
            }

            MeshRenderer Part(Mesh mesh,Material mat)
            {
                var b=mesh.bounds;
                if(Mathf.Max(Mathf.Abs(b.min.x),Mathf.Abs(b.max.x))>Half.x||
                    Mathf.Max(Mathf.Abs(b.min.z),Mathf.Abs(b.max.z))>Half.y||b.min.y<-.001f||b.max.y>Height)
                    throw new InvalidOperationException("Leuchtenprofil außerhalb der Tischreserve.");
                Store(mesh,".asset");
                var node=new GameObject(mesh.name);node.transform.SetParent(holder.transform,false);
                node.AddComponent<MeshFilter>().sharedMesh=mesh;
                var r=node.AddComponent<MeshRenderer>();r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.Off;
                return r;
            }
            Material MakeMaterial(string label,Color c,float metal,float smooth)
            {
                var m=new Material(palette.shader){name=label,color=c};
                m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",smooth);
                Store(m,".mat");return m;
            }
            void Store(UnityEngine.Object a,string suffix)
            {
                owned.Add(a);
                string p=folder+"/Shop fitted lamp "+a.name+suffix;
                if(AssetDatabase.LoadMainAssetAtPath(p))throw new InvalidOperationException(a.name);
                AssetDatabase.CreateAsset(a,p);
                if(!AssetDatabase.Contains(a))throw new InvalidOperationException(a.name);
                paths.Add(p);
            }
        }

        static bool SupportedByMesh(MeshFilter filter,Transform table,Vector3 p)
        {
            var mesh=filter.sharedMesh;
            var matrix=table.worldToLocalMatrix*filter.transform.localToWorldMatrix;
            var v=mesh.vertices.Select(matrix.MultiplyPoint3x4).ToArray();
            var t=mesh.triangles;
            for(int i=0;i<t.Length;i+=3)
            {
                var a=v[t[i]];var b=v[t[i+1]];var c=v[t[i+2]];
                if(Mathf.Abs(a.y-p.y)>.001f||Mathf.Abs(b.y-p.y)>.001f||Mathf.Abs(c.y-p.y)>.001f)continue;
                if(Vector3.Cross(b-a,c-a).y<.000001f)continue;
                if(Side(a,b,p)<=.000001f&&Side(b,c,p)<=.000001f&&Side(c,a,p)<=.000001f)return true;
            }
            return false;
        }

        static float Side(Vector3 a,Vector3 b,Vector3 p)=>(b.x-a.x)*(p.z-a.z)-(b.z-a.z)*(p.x-a.x);
        static bool TouchesTriangleBounds(MeshFilter filter,Bounds box)
        {
            var m=filter.sharedMesh;
            var v=m.vertices.Select(filter.transform.TransformPoint).ToArray();
            var t=m.triangles;
            for(int i=0;i<t.Length;i+=3)
            {
                var bounds=new Bounds(v[t[i]],Vector3.zero);
                bounds.Encapsulate(v[t[i+1]]);bounds.Encapsulate(v[t[i+2]]);
                if(bounds.Intersects(box))return true;
            }
            return false;
        }
        static Mesh Lathe(string label,Vector3 offset,Vector2[] profile)
        {
            var v=new List<Vector3>();var uv=new List<Vector2>();var ix=new List<int>();
            for(int j=0;j<profile.Length;j++)
            for(int i=0;i<=Segments;i++)
            {
                float t=2f*Mathf.PI*i/Segments;
                v.Add(offset+new Vector3(profile[j].x*Mathf.Cos(t),profile[j].y,profile[j].x*Mathf.Sin(t)));
                uv.Add(new Vector2(i/(float)Segments,j/(float)(profile.Length-1)));
                if(i==0||j==0)continue;
                int a=j*(Segments+1)+i,b=a-1,c=a-(Segments+1),d=c-1;
                if(profile[j-1].x>0f)ix.AddRange(new[]{d,b,c});
                if(profile[j].x>0f)ix.AddRange(new[]{c,b,a});
            }
            var mesh=new Mesh{name=label};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(ix,0);
            mesh.RecalculateNormals();mesh.RecalculateBounds();
            return mesh;
        }
    }
}
