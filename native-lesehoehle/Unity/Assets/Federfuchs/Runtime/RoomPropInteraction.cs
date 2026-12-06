using UnityEngine;

namespace Federfuchs.Native
{
    // Local room state only. The setup step binds actual imported props/groups.
    public sealed class RoomPropInteraction : MonoBehaviour
    {
        public Transform[] Targets = new Transform[3];
        public Camera View;
        public float Reach = 1.65f;
        public string Status { get; private set; } = "";
        const string SavePrefix = "Federfuchs.ReferenceRoom.Props.v1.";
        readonly bool[] changed = new bool[3];
        readonly Vector3[] homePos = new Vector3[3], homeScale = new Vector3[3];
        readonly Quaternion[] homeRot = new Quaternion[3];
        readonly Transform[] homeParent = new Transform[3];
        readonly Bounds[] homeBounds = new Bounds[3];
        readonly bool[] bound = new bool[3];
        bool initialized;
        Vector3 heldLocalCenter;
        float heldRadius;
        readonly RaycastHit[] heldHits = new RaycastHit[24];
        readonly Collider[] heldOverlaps = new Collider[24];
        Transform Item(int index) => Targets != null && index < Targets.Length ? Targets[index] : null;
        static Bounds WorldBounds(Transform item)
        {
            var result = new Bounds(item.position, Vector3.zero);
            bool first = true;
            foreach (var renderer in item.GetComponentsInChildren<Renderer>(true))
            {
                if (first) { result = renderer.bounds; first = false; }
                else result.Encapsulate(renderer.bounds);
            }
            return result;
        }
        void Start() => Init();
        void Init()
        {
            if (initialized) return;
            initialized = true;
            for (int i = 0; i < 3; i++)
            {
                Transform item = Item(i);
                if (!item) continue;
                bound[i] = true;
                homeParent[i] = item.parent;
                homePos[i] = item.localPosition;
                homeRot[i] = item.localRotation;
                homeScale[i] = item.localScale;
                homeBounds[i] = WorldBounds(item);
                changed[i] = PlayerPrefs.GetInt(SavePrefix + i, 0) == 1;
                // The default prefab visibility remains authoritative unless changed.
                if (changed[i] && !Apply(i)) changed[i] = false;
            }
        }
        public bool ToggleWithResult(int index)
        {
            Init();
            if(index<0 || index>=changed.Length) return false;
            bool before=changed[index]; Toggle(index);
            return changed[index]!=before;
        }
        public void Toggle(int index)
        {
            Init();
            if (index < 0 || index >= 3 || !bound[index] || !Item(index))
            { Status = "Gegenstand ist in dieser Szene nicht eingebunden."; return; }
            if (!View) { Status = "Raumkamera nicht verfügbar."; return; }
            // Even while carrying a mug, require proximity to its own safe
            // placement surface before putting it back. No arbitrary drop/clip.
            Bounds bounds = index == 1 ? WorldBounds(Item(index)) : homeBounds[index];
            var p = View.transform.position;
            if ((bounds.ClosestPoint(p) - p).sqrMagnitude > Reach * Reach)
            {
                Status = index == 0 && changed[index] ? "Geh zum Tisch, um die Tasse abzustellen."
                    : "Geh ein Stück näher.";
                return;
            }
            changed[index] = !changed[index];
            if (!Apply(index)) { changed[index] = !changed[index]; return; }
            PlayerPrefs.SetInt(SavePrefix + index, changed[index] ? 1 : 0);
            PlayerPrefs.Save();
            switch (index)
            {
                case 0: Status = changed[index] ? "Fuchstasse aufgenommen." : "Fuchstasse abgestellt."; break;
                case 1: Status = changed[index] ? "Wolldecke gerafft." : "Wolldecke wieder ausgebreitet."; break;
                case 2: Status = changed[index] ? "Kerzen gelöscht." : "Kerzen angezündet."; break;
            }
        }
        void LateUpdate()
        {
            if (initialized && changed[0] && View && Item(0)) PlaceHeldMug(Item(0));
        }

        bool Obstacles(Collider c) => c && c.transform != transform && !c.transform.IsChildOf(transform);

        void PlaceHeldMug(Transform item)
        {
            Transform eye = View.transform;
            Vector3 offset = eye.TransformVector(new Vector3(.29f, -.25f, .53f));
            Vector3 dir = offset.normalized;
            float distance = offset.magnitude;
            int n = Physics.SphereCastNonAlloc(eye.position, heldRadius, dir, heldHits, distance, ~0,
                QueryTriggerInteraction.Ignore);
            if (n == heldHits.Length) { item.gameObject.SetActive(false); return; }
            for (int i = 0; i < n; i++)
                if (Obstacles(heldHits[i].collider)) distance = Mathf.Min(distance, heldHits[i].distance - .015f);
            var proposed = eye.position + dir * Mathf.Max(0, distance);
            int hitCount = Physics.OverlapSphereNonAlloc(proposed, heldRadius, heldOverlaps, ~0,
                QueryTriggerInteraction.Ignore);
            bool safe = distance >= Mathf.Max(.22f, heldRadius + View.nearClipPlane + .035f) && hitCount < heldOverlaps.Length;
            for (int i = 0; i < hitCount && safe; i++) safe = !Obstacles(heldOverlaps[i]);
            if (item.gameObject.activeSelf != safe) item.gameObject.SetActive(safe);
            if (!safe) return;
            item.rotation = Quaternion.AngleAxis(eye.eulerAngles.y, Vector3.up)
                * (homeParent[0] ? homeParent[0].rotation * homeRot[0] : homeRot[0]);
            item.position += proposed - item.TransformPoint(heldLocalCenter);
        }

        bool Apply(int index)
        {
            Transform item = Item(index);
            if (index == 2) { item.gameObject.SetActive(!changed[index]); return true; }
            if (index == 0 && changed[index])
            {
                if (!View) return false;
                var bounds = WorldBounds(item);
                heldLocalCenter = item.InverseTransformPoint(bounds.center);
                heldRadius = Mathf.Max(.025f, bounds.extents.magnitude + .005f);
                item.SetParent(View.transform, true);
                PlaceHeldMug(item);
                return true;
            }
            item.SetParent(homeParent[index], false);
            if (index == 0) item.gameObject.SetActive(true);
            item.localPosition = homePos[index];
            item.localRotation = homeRot[index];
            item.localScale = homeScale[index];
            if (index == 1 && changed[index])
            {
                // Shorten the actual draped textile and its seam group upward
                // from the original support crest. No sofa or anchors move.
                item.localScale = Vector3.Scale(homeScale[index], new Vector3(1f, .72f, 1f));
                item.position += Vector3.up * (homeBounds[index].max.y - WorldBounds(item).max.y);
            }
            return true;
        }
    }
}
