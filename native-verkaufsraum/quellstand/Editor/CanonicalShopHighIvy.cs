using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Federfuchs.Native.VeroQualia;

namespace Federfuchs.Native.Editor
{
    // Private authoring accent; decorative only. Anchors are measured existing opaque trim.
    internal static class CanonicalShopHighIvy
    {
        internal const string MountName="Verkaufsraum · Efeu an Regal und Salon";
        internal static bool TryMount(Transform world,Material palette)
        {
            if(!world||!palette||!palette.shader||palette.shader.name!="Universal Render Pipeline/Lit"||
                EditorApplication.isPlayingOrWillChangePlaymode||
                !PrivateVeroQualia.SceneEligible(world.gameObject.scene)||world.Find(MountName))return false;
            var pier=world.Find("Erdgeschoss/"+CanonicalShopPierRecovery.Name);
            var arch=world.Find("Salon · Bogen und gebundene Vorhänge/Gewölbter Holzkranz");
            var fascia=pier?pier.GetComponentsInChildren<MeshRenderer>().SingleOrDefault(r=>r.name=="Darstellung · 1"):null;
            var crown=arch?arch.GetComponent<MeshRenderer>():null;
            if(!fascia||!fascia.enabled||!crown||!crown.enabled)return false;
            if(!Within(fascia.bounds,new Vector3(-7.90f,3.535f,7.23062f),.03f)||
               !Within(crown.bounds,new Vector3(6.13f,2.52f,3.29f),.08f))return false;
            var folder=Path.GetDirectoryName(world.gameObject.scene.path)?.Replace('\\','/');
            if(string.IsNullOrEmpty(folder))return false;

            var saved=new List<string>();
            GameObject root=null;
            try
            {
                var v=new List<Vector3>();var triangles=new[]{new List<int>(),new List<int>(),new List<int>(),new List<int>()};
                void Panel(Vector3 a,Vector3 b,Vector3 c,int material)
                {
                    int i=v.Count;v.Add(a);v.Add(b);v.Add(c);
                    triangles[material].AddRange(new[]{i,i+1,i+2});
                }
                void Strand(Vector3 top,Vector3 axis,Vector3 face,float length,int seeds)
                {
                    Vector3 P(float t)=>top+Vector3.down*(length*t)+axis*(.025f*Mathf.Sin(10*t+seeds))
                        +face*(.017f*Mathf.Sin(t*Mathf.PI));
                    for(int i=1;i<=9;i++)
                    {
                        var a=P((i-1)/9f);var b=P(i/9f);var half=axis*.0016f;
                        Panel(a-half,b-half,b+half,0);Panel(a-half,b+half,a+half,0);
                        int side=((seeds+i)%2==0?1:-1);
                        var origin=P((i-.27f)/9f);
                        var direction=(axis*side+Vector3.down*.68f+face*((i%3)*.10f)).normalized;
                        var cross=Vector3.Cross(face,direction).normalized;
                        float size=.045f+.008f*((seeds+i*3)%4);
                        var centre=origin+direction*(size*.40f)+face*.005f;
                        var tip=origin+direction*size;
                        var left=origin+direction*(size*.33f)+cross*(size*.38f);
                        var right=origin+direction*(size*.37f)-cross*(size*.33f);
                        var lobe1=origin+direction*(size*.55f)+cross*(size*.25f);
                        var lobe2=origin+direction*(size*.60f)-cross*(size*.24f);
                        int shade=1+(i+seeds)%3;
                        var outline=new[]{origin,left,lobe1,tip,lobe2,right};
                        for(int j=0;j<outline.Length;j++)Panel(outline[j],outline[(j+1)%outline.Length],centre,shade);
                    }
                }
                float faceZ=fascia.bounds.min.z;
                for(int i=0;i<4;i++)Strand(new Vector3(-8.57f+.119f*i,3.552f,faceZ-.011f),Vector3.right,Vector3.back,.34f+.07f*i,2+i);
                float faceX=crown.bounds.min.x;
                for(int i=0;i<3;i++)Strand(new Vector3(faceX-.013f,2.465f-.027f*i,3.39f+.008f*i),Vector3.forward,Vector3.left,.19f+.055f*i,9+i);
                // Keep all foliage above head height (pier), or outside the portal jamb (salon).
                if(v.Count>1600||v.Any(p=>p.x<0?(p.y<2.88f||p.x< -8.67f||p.x> -8.10f||p.z<faceZ-.051f):
                    (p.z<3.285f||p.z>3.53f||p.x<faceX-.06f||p.y<2.06f)))
                    throw new InvalidOperationException("Leaves depart the protected decoration envelope.");
                var colors=new[]{new Color(.14f,.104f,.048f),new Color(.11f,.175f,.071f),
                    new Color(.164f,.243f,.091f),new Color(.232f,.276f,.105f)};
                var materials=new Material[colors.Length];
                for(int i=0;i<colors.Length;i++)
                {
                    var mat=new Material(palette.shader){name="Shop ivy "+i,color=colors[i]};
                    mat.SetFloat("_Cull",0f);mat.SetFloat("_Smoothness",.27f);
                    Save(mat,"Shop ivy "+i+".mat");materials[i]=mat;
                }
                var mesh=new Mesh{name="Hängender Efeu · 7 individuelle Triebe",subMeshCount=triangles.Length};
                mesh.SetVertices(v);
                for(int i=0;i<triangles.Length;i++)mesh.SetTriangles(triangles[i],i);
                mesh.RecalculateNormals();mesh.RecalculateBounds();
                Save(mesh,"Shop high ivy.asset");
                root=new GameObject(MountName);
                root.transform.SetParent(world,false);
                root.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
                root.AddComponent<MeshFilter>().sharedMesh=mesh;
                root.AddComponent<MeshRenderer>().sharedMaterials=materials;
                return true;
            }
            catch(Exception e)
            {
                if(root)UnityEngine.Object.DestroyImmediate(root);
                foreach(var path in saved)AssetDatabase.DeleteAsset(path);
                Debug.LogWarning("Federfuchs: Efeu nicht montiert: "+e.Message);
                return false;
            }
            void Save(UnityEngine.Object asset,string name)
            {
                var path=folder+"/"+name;
                if(AssetDatabase.LoadMainAssetAtPath(path))
                {UnityEngine.Object.DestroyImmediate(asset);throw new InvalidOperationException("Ivy asset already exists.");}
                AssetDatabase.CreateAsset(asset,path);saved.Add(path);
            }
        }

        static bool Within(Bounds b,Vector3 p,float eps)
        {
            b.Expand(2f*eps);
            return b.Contains(p);
        }
    }
}
