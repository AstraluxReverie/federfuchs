using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Federfuchs.Native.VeroQualia;

namespace Federfuchs.Native.Editor
{
    internal static class CanonicalShopDisplayDecorMount
    {
        const string Name="Büchertisch · Einbände und Fundstücke";
        const string Anchor="rough-shop-display";
        static readonly Vector3 TablePosition=new(-7.50f,.175f,4.55f);
        static readonly Vector3 TableTopScale=new(1.4504f,.08f,.799f);
        // Keep all decoration well behind the physically established tabletop edges.
        const float HalfX=.61f, HalfZ=.29f, DecorHeight=.28f;
        static readonly Color[] Tints={new(.19f,.095f,.075f),new(.095f,.17f,.22f),
            new(.30f,.11f,.13f),new(.76f,.64f,.43f),new(.46f,.30f,.12f)};

        internal static bool TryMount(Transform furnishings,Material palette)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || !furnishings || !palette || !palette.shader ||
               palette.shader.name!="Universal Render Pipeline/Lit" ||
               !PrivateVeroQualia.SceneEligible(furnishings.gameObject.scene))return false;
            var anchor=furnishings.Find(Anchor);
            if(!anchor||Vector3.Distance(anchor.position,TablePosition)>.005f||
               Vector3.Distance(anchor.lossyScale,Vector3.one)>.001f||
               Quaternion.Angle(anchor.rotation,Quaternion.identity)>.01f)return false;
            var tabletop=anchor.Find("Provisorisch · Büchertisch/Tischplatte");
            var table=tabletop?tabletop.parent:null;
            if(!table||table.Find(Name)||!table.TryGetComponent<BoxCollider>(out var solid)||!solid.enabled||solid.isTrigger||
               !tabletop.TryGetComponent<MeshFilter>(out var topFilter)||!topFilter.sharedMesh||
               !tabletop.TryGetComponent<MeshRenderer>(out var topRenderer)||!topRenderer.enabled||topRenderer.forceRenderingOff||
               Vector3.Distance(tabletop.localScale,TableTopScale)>.004f||
               Vector3.Distance(tabletop.localPosition,new Vector3(0,.76f,0))>.005f)return false;
            string folder=Path.GetDirectoryName(table.gameObject.scene.path)?.Replace('\\','/');
            if(string.IsNullOrEmpty(folder))return false;

            var worldSupport=table.TransformPoint(new Vector3(0,.80f,0));
            Physics.SyncTransforms();
            var scene=table.gameObject.scene.GetPhysicsScene();
            if(!scene.IsValid()||!scene.Raycast(worldSupport+Vector3.up*.015f,Vector3.down,out var hit,.031f,~0,QueryTriggerInteraction.Ignore)||
               hit.collider!=solid||Mathf.Abs(hit.point.y-worldSupport.y)>.006f)return false;
            var overlaps=new Collider[16];
            var count=scene.OverlapBox(worldSupport+Vector3.up*((DecorHeight+.014f)/2),
                new Vector3(HalfX,(DecorHeight-.014f)/2,HalfZ),overlaps,table.rotation,~0,QueryTriggerInteraction.Ignore);
            if(count>=overlaps.Length||overlaps.Take(count).Any(c=>c&&c!=solid))return false;
            var holder=new GameObject(Name).transform;
            holder.SetParent(table,false);holder.localPosition=Vector3.up*.80f;
            var newPaths=new List<string>();
            try
            {
                var parts=new List<Part>();
                // Two hand-bound volumes with separate pages, boards, spines and raised bands.
                Volume(-.35f,.004f,.055f,.26f,.18f,.056f,1,-9);
                Volume(-.355f,.060f,.04f,.225f,.156f,.047f,2,7);
                Volume(.20f,.002f,.105f,.26f,.17f,.044f,0,8);
                // Open quarto: paired page blocks, linen board, gutter and restrained ink rules.
                Raw("Leinwand",0,.006f,-.135f,.32f,.012f,.177f,1);
                Raw("Linke Seite",-.076f,.022f,-.138f,.146f,.025f,.163f,3,roll:-5);
                Raw("Rechte Seite",.076f,.022f,-.138f,.146f,.025f,.163f,3,roll:5);
                Raw("Buchfalz",0,.014f,-.134f,.008f,.009f,.159f,0);
                for(int line=0;line<5;line++)
                {
                    float z=-.186f+line*.022f;
                    Raw("Druckzeile links",-.067f,.034f,z,.084f-line*.009f,.0025f,.003f,0,roll:-5);
                    Raw("Druckzeile rechts",.071f,.034f,z,.080f-line*.006f,.0025f,.003f,0,roll:5);
                }
                // Kraft-paper folio and blank ruled inset, no faux readable wording.
                Raw("Packpapier",.424f,.004f,-.128f,.230f,.008f,.184f,3,yaw:-12);
                Raw("Schräger Einband",.442f,.010f,-.126f,.173f,.017f,.125f,2,yaw:-12);
                Raw("Angebotskarte",-.478f,.053f,-.182f,.102f,.078f,.008f,3,roll:0,lean:12);
                Raw("Kartenfuß",-.478f,.008f,-.182f,.113f,.016f,.060f,0);
                if(parts.Count<24||parts.Count>50||parts.Any(p=>!Inside(p.Matrix)))throw new InvalidOperationException("Ungültige Requisitenhülle.");

                var probe=GameObject.CreatePrimitive(PrimitiveType.Cube);
                Mesh cube;
                try { cube=probe.GetComponent<MeshFilter>().sharedMesh; }
                finally { UnityEngine.Object.DestroyImmediate(probe); }
                int batches=0;
                foreach(var set in parts.GroupBy(p=>p.Material).OrderBy(g=>g.Key))
                {
                    var path=folder+"/Shop display detail "+set.Key;
                    if(AssetDatabase.LoadMainAssetAtPath(path+".mat")||AssetDatabase.LoadMainAssetAtPath(path+".asset"))
                        throw new InvalidOperationException("Requisitenasset existiert bereits.");
                    var mat=new Material(palette.shader){name="Büchertisch • Material "+set.Key,color=Tints[set.Key]};
                    mat.SetFloat("_Smoothness",set.Key==4?.37f:.22f);mat.SetFloat("_Metallic",set.Key==4?.75f:0f);
                    AssetDatabase.CreateAsset(mat,path+".mat");newPaths.Add(path+".mat");
                    var mesh=new Mesh{name="Büchertisch • zusammengefasste Details"};
                    mesh.CombineMeshes(set.Select(p=>new CombineInstance{mesh=cube,transform=p.Matrix}).ToArray(),true,true);
                    mesh.RecalculateBounds();
                    if(mesh.vertexCount==0||mesh.vertexCount>1200)throw new InvalidOperationException("Requisitenbudget überschritten.");
                    AssetDatabase.CreateAsset(mesh,path+".asset");newPaths.Add(path+".asset");
                    var node=new GameObject("Materialgruppe "+set.Key).transform;node.SetParent(holder,false);
                    node.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                    node.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;
                    batches++;
                }
                if(batches!=5)throw new InvalidOperationException("Requisiten unvollständig.");
                return true;

                void Raw(string label,float x,float y,float z,float w,float h,float d,int mat,float yaw=0,float roll=0,float lean=0) =>
                    parts.Add(new Part(Matrix4x4.TRS(new Vector3(x,y,z),Quaternion.Euler(lean,yaw,roll),new Vector3(w,h,d)),mat));
                void Volume(float x,float y,float z,float w,float d,float h,int material,float yaw)
                {
                    // Local stack layers and raised spine bands, rotated together around the book centre.
                    var rot=Quaternion.Euler(0,yaw,0);
                    Component(Vector3.zero,new Vector3(w,.008f,d));
                    Component(Vector3.up*(h-.008f),new Vector3(w,.008f,d));
                    Component(new Vector3(.003f,h*.49f,.002f),new Vector3(w*.94f,h-.012f,d*.89f),3);
                    Component(new Vector3(0,h*.48f,-d*.48f),new Vector3(w,h*.95f,.010f));
                    foreach(float band in new[]{-.28f,.22f})
                        Component(new Vector3(w*band,h*.50f,-d*.51f),new Vector3(.009f,h*.86f,.005f),4);
                    void Component(Vector3 local,Vector3 size,int chosen=-1)
                    {
                        var center=new Vector3(x,y+.004f,z)+rot*local;
                        parts.Add(new Part(Matrix4x4.TRS(center,rot,size),chosen<0?material:chosen));
                    }
                }
            }
            catch(Exception e)
            {
                UnityEngine.Object.DestroyImmediate(holder.gameObject);
                foreach(var path in newPaths)AssetDatabase.DeleteAsset(path);
                Debug.LogWarning("Büchertisch-Requisiten nicht montiert: "+e.Message);
                return false;
            }
        }

        static bool Inside(Matrix4x4 m)
        {
            foreach(float x in new[]{-.5f,.5f})foreach(float y in new[]{-.5f,.5f})foreach(float z in new[]{-.5f,.5f})
            {
                var p=m.MultiplyPoint3x4(new Vector3(x,y,z));
                if(Mathf.Abs(p.x)>HalfX||Mathf.Abs(p.z)>HalfZ||p.y<-.001f||p.y>DecorHeight)return false;
            }
            return true;
        }

        readonly struct Part
        {
            internal readonly Matrix4x4 Matrix;
            internal readonly int Material;
            internal Part(Matrix4x4 m,int material){Matrix=m;Material=material;}
        }
    }
}
