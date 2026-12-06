using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Federfuchs.Native.Editor
{
    internal static class PlaceApprovedVero
    {
        const string Path = "Assets/Federfuchs/Art/Veronimus-Standing.glb";

        internal static GameObject Place(Scene scene, Vector3 origin, Vector3 right, Vector3 depth)
        {
            if (!scene.IsValid() || !scene.isLoaded || Mathf.Abs(right.magnitude-1f)>.02f ||
                Mathf.Abs(depth.magnitude-1f)>.02f || Mathf.Abs(Vector3.Dot(right,depth))>.02f ||
                Mathf.Abs(right.y)>.02f || Mathf.Abs(depth.y)>.02f)
                throw new InvalidOperationException("Invalid Vero room anchors.");
            AssetDatabase.ImportAsset(Path, ImportAssetOptions.ForceSynchronousImport);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Path);
            if (!prefab) throw new InvalidOperationException("Approved standing Vero GLB could not be imported.");
            var instance = PrefabUtility.InstantiatePrefab(prefab,scene) as GameObject;
            if (!instance) throw new InvalidOperationException("Could not instantiate approved standing Vero.");
            try
            {
                var t = instance.GetComponentsInChildren<Transform>(true);
                Transform Mark(string n) => t.SingleOrDefault(a=>a.name==n) ?? throw new InvalidOperationException("Missing Vero anchor "+n);
                var mark=Mark("FF_VERO_STANDING_ORIGIN");
                Vector3 front=Mark("FF_VERO_STANDING_FORWARD").position-mark.position;
                Vector3 up=Mark("FF_VERO_STANDING_UP").position-mark.position;
                if (Mathf.Abs(front.magnitude-1f)>.02f || Mathf.Abs(up.magnitude-1f)>.02f || Mathf.Abs(Vector3.Dot(front,up))>.02f)
                    throw new InvalidOperationException("Vero scale or handedness markers disagree.");
                Vector3 station=origin-.95f*right+4.35f*depth;
                Vector3 facing=Vector3.ProjectOnPlane(.59f*right-3.97f*depth,Vector3.up).normalized;
                var correction=Quaternion.LookRotation(facing,Vector3.up)*Quaternion.Inverse(Quaternion.LookRotation(front,up));
                instance.transform.rotation=correction*instance.transform.rotation;
                instance.transform.position+=station-mark.position;
                instance.name="Veronimus · stehendes Originalmodell";
                var rr=instance.GetComponentsInChildren<MeshRenderer>(true);
                if (rr.Length!=2) throw new InvalidOperationException("Expected exactly the original head and body renderers.");
                var world=rr[0].bounds;
                world.Encapsulate(rr[1].bounds);
                if (Mathf.Abs(world.min.y-station.y)>.025f || Mathf.Abs(world.max.y-station.y-1.82f)>.045f)
                    throw new InvalidOperationException("Vero's feet or approved 1.82m scale disagree.");
                return instance;
            }
            catch { UnityEngine.Object.DestroyImmediate(instance); throw; }
        }
    }
}
