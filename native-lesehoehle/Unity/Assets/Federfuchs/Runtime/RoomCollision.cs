using System;
using UnityEngine;

namespace Federfuchs.Native
{
    /// <summary>
    /// Broad-phase friendly collision for the actual exported L-shaped room.
    /// All coordinates below are the GLB convention, in metres; the imported
    /// scene's local handedness is resolved once from the measured floor.
    /// No visual meshes, triggers, layers or mobile input are changed.
    /// </summary>
    public static class RoomCollision
    {
        private const string CollisionRootName = "Lesehoehle — collision proxies";
        private const float StepTolerance = .002f;

        public static void Attach(GameObject sceneRoot)
        {
            if (sceneRoot == null)
                throw new ArgumentNullException(nameof(sceneRoot));
            var host = sceneRoot.transform;
            if (host.Find(CollisionRootName) != null)
                return;
            Vector2 signs = FindHandedness(host);
            var container = new GameObject(CollisionRootName);
            container.transform.SetParent(host, false);

            // Recorded directly from POSITION accessor extrema with exported
            // node transforms applied. Both walk surfaces end exactly at y=0.
            Add("Floor · main", 7.0428f, 17.1120f, -.1200f, 0f, -.4243f, 8.9095f);
            Add("Floor · west return", 4.2992f, 7.0428f, -.1200f, 0f, 1.6971f, 8.9095f);
            Add("Ceiling · main", 7.0428f, 17.1120f, 4.4500f, 4.6100f, -.4243f, 8.9095f);
            Add("Ceiling · west return", 4.2992f, 7.0428f, 4.4500f, 4.6100f, 1.6971f, 8.9095f);

            Add("South wall", 4.2992f, 17.1120f, 0f, 4.4500f, 8.7355f, 9.0835f);
            Add("West wall", 4.1792f, 4.4192f, 0f, 4.4500f, 1.6971f, 8.9095f);
            Add("West recess", 4.2992f, 7.0428f, 0f, 4.4500f, 1.5771f, 1.8171f);
            Add("North-west return", 6.9178f, 7.1678f, 0f, 4.4500f, -.4243f, 1.6971f);
            Add("North wall left", 7.0428f, 9.1264f, 0f, 4.4500f, -.5453f, -.3033f);
            Add("North wall right", 10.4464f, 17.1120f, 0f, 4.4500f, -.5453f, -.3033f);
            // The upstream area is not in this native port. The opening is
            // visibly a door; close the whole 1.32m until a real exit exists.
            Add("Closed access · outside scene absent", 9.1264f, 10.4464f, 0f, 4.4500f, -.5453f, -.3033f);
            // Safety barrier coincides with the inside wall/window plane.
            // Collision is continuous even though the view has real glazing.
            Add("East wall and sealed round window", 16.9370f, 17.2870f, 0f, 4.4500f, -.4243f, 8.9095f);

            // Fit only solid furniture, not rug, textiles, shelves' contents
            // or tiny props. Rounded edges use conservative measured boxes.
            Add("Sofa", 10.8625f, 13.5375f, 0f, 1.0801f, .6210f, 1.8087f);
            Add("Coffee table", 11.4644f, 13.2356f, 0f, .5736f, 2.8594f, 3.8406f);
            Add("Pouf", 11.8895f, 12.8105f, 0f, .5660f, 4.6195f, 5.5405f);
            Add("Window bench", 16.1600f, 16.8400f, 0f, .8418f, 1.8990f, 4.5490f);
            Add("Fireplace base", 15.1600f, 16.8950f, 0f, 2.0800f, 6.9850f, 8.7130f);
            Add("Wood basket", 14.3799f, 14.8800f, 0f, .2950f, 7.6015f, 8.0410f);
            Add("Record cabinet", 9.6250f, 11.1750f, 0f, .8200f, 8.0350f, 8.6450f);
            Add("West sideboard", 4.5250f, 5.1750f, 0f, .8240f, 3.4700f, 6.0100f);
            Add("Left bookcase", 7.1550f, 9.1210f, 0f, 3.9820f, -.2820f, .3590f);
            Add("Right bookcase", 10.5100f, 16.9850f, 0f, 3.9820f, -.2820f, .3590f);
            Add("Shelf ladder", 11.1820f, 11.7140f, 0f, 3.0980f, .3400f, .7700f);
            Add("Small reading table", 15.4430f, 15.9970f, 0f, .7700f, 4.6680f, 5.3920f);
            Add("Leather reading chair", 14.1850f, 14.9170f, 0f, 1.0400f, 4.8910f, 5.6110f);
            Add("Sofa end table", 13.6260f, 14.3230f, 0f, .5810f, 1.2650f, 1.7950f);
            Add("Round plant table", 13.6880f, 14.1520f, 0f, .5350f, 2.1480f, 2.6120f);

            void Add(string name, float xmin, float xmax, float ymin, float ymax, float zmin, float zmax)
            {
                var node = new GameObject(name);
                node.transform.SetParent(container.transform, false);
                node.transform.localPosition = new Vector3(
                    signs.x * (xmin + xmax) * .5f, (ymin + ymax) * .5f, signs.y * (zmin + zmax) * .5f);
                var box = node.AddComponent<BoxCollider>();
                box.size = new Vector3(xmax - xmin, ymax - ymin, zmax - zmin);
            }
        }

        /// <summary>Convert an exported framing/spawn anchor into sceneRoot-local space.</summary>
        public static Vector3 ToRoomLocal(GameObject sceneRoot, Vector3 exportedPoint)
        {
            if (sceneRoot == null)
                throw new ArgumentNullException(nameof(sceneRoot));
            Vector2 signs = FindHandedness(sceneRoot.transform);
            return new Vector3(signs.x * exportedPoint.x, exportedPoint.y, signs.y * exportedPoint.z);
        }

        private static Vector2 FindHandedness(Transform root)
        {
            // Modern glTFast mirrors X. Some importers and pre-rotated art
            // roots instead mirror Z. Infer signs from the real floor location,
            // not from an import-library assumption. Renderer.localBounds is
            // measured before the outer scene transform, even if it is rotated.
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var plain = renderer.name.Replace('_', ' ');
                if (!plain.StartsWith("Exakter Holzfu", StringComparison.OrdinalIgnoreCase))
                    continue;
                var center = root.InverseTransformPoint(renderer.transform.TransformPoint(renderer.localBounds.center));
                bool main = Mathf.Abs(Mathf.Abs(center.x) - 12.0774f) < .35f &&
                            Mathf.Abs(Mathf.Abs(center.z) - 4.2426f) < .35f;
                bool west = Mathf.Abs(Mathf.Abs(center.x) - 5.6710f) < .35f &&
                            Mathf.Abs(Mathf.Abs(center.z) - 5.3033f) < .35f;
                if ((main || west) && Mathf.Abs(center.y + .06f) < StepTolerance + .05f)
                    return new Vector2(Mathf.Sign(center.x), Mathf.Sign(center.z));
            }
            // Explicit custom-import convention when no named art has arrived.
            return new Vector2(1f, -1f);
        }
    }
}
