using UnityEngine;
using UnityEngine.Rendering;

namespace Federfuchs.Native
{
    /// <summary>
    /// Local lights and a visual hearth for the imported GLB. No networking,
    /// simulation authority, storage, permissions, microphone or audio.
    /// </summary>
    public sealed class RoomLighting : MonoBehaviour
    {
        public enum HearthMode { Cold, Flame, Ember }

        // Measurements from original exported GLB node translations (metres).
        // glTFast conversion mirrors GLB Z into the imported Unity scene; Y=0
        // is the finished floor. Parent this and the model to the same origin.
        public static readonly Vector3 CeilingBulb = new(14.55f, 3.442f, -4.90f);
        public static readonly Vector3 SofaBulb = new(13.933f, 1.251f, -1.090f);
        public static readonly Vector3 WindowBulb = new(16.2067f, .827f, -1.4722f);
        public static readonly Vector3 FireGlass = new(15.72847f, .924f, -7.54847f);
        public static readonly Vector3 FireBack = new(16.25597f, .903f, -8.07597f);

        private const int TexWidth = 40, TexHeight = 48;
        private const float PaintInterval = .08333f;
        private readonly Light[] reading = new Light[3];
        private readonly bool[] lampOn = { true, true, true };
        private readonly float[] lampAmount = { 1, 1, 1 };
        private readonly float[] maximum = { 2.85f, 1.28f, 1.12f };
        private Light glow;
        private MeshRenderer flamePlane;
        private Mesh flameMesh;
        private Material flameMaterial;
        private Texture2D flameTexture;
        private Color32[] pixels;
        private bool built;
        private float time, sincePaint;
        private float fuel = 1.18f, flame = .53f, ember = .35f;
        private HearthMode mode = HearthMode.Flame;

        public HearthMode Mode => mode;
        public float Fuel => fuel;
        public float Flame => flame;
        public float Ember => ember;
        public bool CeilingOn => lampOn[0];
        public bool SofaOn => lampOn[1];
        public bool WindowOn => lampOn[2];

        public static RoomLighting Attach(GameObject parent)
        {
            if (parent == null) throw new System.ArgumentNullException(nameof(parent));
            var slot = parent.transform.Find("Lesehöhle · lokales Licht");
            if (slot != null && slot.TryGetComponent<RoomLighting>(out var existing)) return existing;
            var local = new GameObject("Lesehöhle · lokales Licht");
            local.transform.SetParent(parent.transform, false);
            var controller = local.AddComponent<RoomLighting>();
            if (Application.isPlaying) controller.Build();
            return controller;
        }

        public void ToggleCeiling() => lampOn[0] = !lampOn[0];
        public void ToggleSofa() => lampOn[1] = !lampOn[1];
        public void ToggleWindow() => lampOn[2] = !lampOn[2];

        public void AddWood() => TryAddWood();
        public bool TryAddWood()
        {
            if (fuel >= 2.8f) return false;
            fuel = Mathf.Min(3, fuel + .95f);
            return true;
        }

        public void Ignite()
        {
            if (mode == HearthMode.Flame) return;
            fuel = Mathf.Max(fuel, 1);
            ember = Mathf.Max(ember, .16f);
            mode = HearthMode.Flame;
        }

        public void Extinguish()
        {
            if (mode != HearthMode.Flame) return;
            mode = HearthMode.Ember;
            ember = Mathf.Max(ember, .47f);
        }

        private void Awake() => Build();

        private Vector3 Port(Vector3 legacy) => RoomCollision.ToRoomLocal(transform.parent.gameObject, new Vector3(legacy.x, legacy.y, -legacy.z));

        private void Build()
        {
            if (built) return;
            built = true;
            reading[0] = AddPoint("Deckenlampe", Port(CeilingBulb) + Vector3.down * .18f,
                new Color(1f, .78f, .54f), maximum[0], 5.2f);
            reading[1] = AddPoint("Leselampe am Sofa", Port(SofaBulb) + Vector3.down * .04f,
                new Color(1f, .75f, .48f), maximum[1], 1.85f);
            reading[2] = AddPoint("Leselampe am Fenster", Port(WindowBulb) + Vector3.down * .04f,
                new Color(1f, .81f, .56f), maximum[2], 1.75f);

            var glass=Port(FireGlass);
            var back=Port(FireBack);
            var outward = glass - back;
            outward.y = 0;
            outward.Normalize();
            // The light sits near the glass, within its measured aperture,
            // while the transparent plane lies closer to the dark back wall.
            glow = AddPoint("Ofen · echtes Glutlicht",
                Vector3.Lerp(back, glass, .74f) + new Vector3(0, -.26f, 0),
                new Color(1f, .45f, .15f), 1.45f, 3.65f);
            BuildFlamePlane(Vector3.Lerp(back, glass, .33f) + Vector3.down * .045f, outward);
            UpdateGlow();
        }

        private Light AddPoint(string id, Vector3 position, Color color, float intensity, float range)
        {
            var node = new GameObject(id);
            node.transform.SetParent(transform, false);
            node.transform.localPosition = position;
            var light = node.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
            light.renderMode = LightRenderMode.Auto;
            return light;
        }

        private void BuildFlamePlane(Vector3 position, Vector3 outward)
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Transparent");
            // If shaders are stripped in a player build, retain the physical
            // PointLight and controls without introducing a broken pink quad.
            if (shader == null) return;

            var node = new GameObject("Ofen · lokale Flammenfläche");
            node.transform.SetParent(transform, false);
            node.transform.localPosition = position;
            node.transform.localRotation = Quaternion.LookRotation(outward);

            flameMesh = new Mesh { name = "Ofenfläche · zwei Dreiecke" };
            flameMesh.vertices = new[] {
                new Vector3(-.44f,-.42f,0), new Vector3(.44f,-.42f,0),
                new Vector3(.44f,.42f,0), new Vector3(-.44f,.42f,0)
            };
            flameMesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            flameMesh.triangles = new[] { 0,1,2, 0,2,3 };
            flameMesh.RecalculateBounds();
            node.AddComponent<MeshFilter>().sharedMesh = flameMesh;
            flamePlane = node.AddComponent<MeshRenderer>();
            flamePlane.shadowCastingMode = ShadowCastingMode.Off;
            flamePlane.receiveShadows = false;
            flameTexture = new Texture2D(TexWidth, TexHeight, TextureFormat.RGBA32, false)
            {
                name = "Lokale Ofenflamme 40×48", filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            pixels = new Color32[TexWidth * TexHeight];
            flameMaterial = new Material(shader)
            {
                name = "Lokales Ofenfeuer · transparent", renderQueue = (int)RenderQueue.Transparent
            };
            flameMaterial.SetOverrideTag("RenderType", "Transparent");
            if (flameMaterial.HasProperty("_Surface")) flameMaterial.SetFloat("_Surface", 1f);
            if (flameMaterial.HasProperty("_SrcBlend")) flameMaterial.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            if (flameMaterial.HasProperty("_DstBlend")) flameMaterial.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            if (flameMaterial.HasProperty("_ZWrite")) flameMaterial.SetInt("_ZWrite", 0);
            if (flameMaterial.HasProperty("_Cull")) flameMaterial.SetInt("_Cull", (int)CullMode.Off);
            flameMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            if (flameMaterial.HasProperty("_BaseMap")) flameMaterial.SetTexture("_BaseMap", flameTexture);
            if (flameMaterial.HasProperty("_MainTex")) flameMaterial.SetTexture("_MainTex", flameTexture);
            flamePlane.sharedMaterial = flameMaterial;
            Paint();
        }

        private void Update()
        {
            if (!built) return;
            // Do not simulate away the logs while the app was backgrounded.
            var dt = Mathf.Clamp(Time.unscaledDeltaTime, 0, .1f);
            time += dt;
            for (var i = 0; i < reading.Length; i++)
            {
                var wanted = lampOn[i] ? 1f : 0f;
                lampAmount[i] = Mathf.Lerp(lampAmount[i], wanted, 1 - Mathf.Exp(-11 * dt));
                if (Mathf.Abs(lampAmount[i] - wanted) < .002f) lampAmount[i] = wanted;
                reading[i].intensity = maximum[i] * lampAmount[i];
                reading[i].enabled = lampAmount[i] > 0;
            }
            if (mode == HearthMode.Flame)
            {
                fuel = Mathf.Max(0, fuel - dt * .017f);
                if (fuel == 0) Extinguish();
            }
            var target = mode == HearthMode.Flame ? Mathf.Clamp(fuel * .31f + .21f, .16f, 1) : 0;
            flame = Mathf.Lerp(flame, target, 1 - Mathf.Exp(-dt * (target > flame ? 2.3f : 8)));
            if (mode == HearthMode.Flame)
                ember = Mathf.Lerp(ember, Mathf.Clamp(.24f + fuel * .15f, 0, .72f), 1 - Mathf.Exp(-dt * .7f));
            else
                ember *= Mathf.Exp(-dt * .12f);
            if (mode == HearthMode.Ember && ember < .017f && flame < .009f)
            {
                mode = HearthMode.Cold;
                ember = flame = 0;
            }
            UpdateGlow();
            sincePaint += dt;
            if (flamePlane != null && sincePaint >= PaintInterval)
            {
                sincePaint = 0;
                var visible = mode != HearthMode.Cold;
                flamePlane.enabled = visible;
                if (visible) Paint();
            }
        }

        private void UpdateGlow()
        {
            var warm = flame * (.83f + .055f * Mathf.Sin(time * 9.1f)) + ember * .13f;
            glow.intensity = 2.4f * Mathf.Clamp01(warm);
            glow.enabled = warm > .001f;
        }

        private void Paint()
        {
            for (var y = 0; y < TexHeight; ++y)
            for (var x = 0; x < TexWidth; ++x)
            {
                var u = (x + .5f) / TexWidth;
                var v = (y + .5f) / TexHeight;
                var displacement = .06f * Mathf.Sin(time * 9 + v * 8) * v;
                var tongue = .85f + .13f * Mathf.Sin((u + displacement) * 29 + time * 8 + v * 9);
                var core = Mathf.Clamp01(1 - Mathf.Abs((u - .5f + displacement) / (.47f - .25f * v)));
                var hot = Mathf.Clamp01(core * (tongue - v * .90f) * flame * 2.2f);
                var coals = Mathf.Clamp01(1 - 11 * v) * core * ember *
                            (.56f + .40f * Mathf.Sin(u * 53 + time * 4));
                var alpha = Mathf.Clamp01(hot + coals);
                pixels[y * TexWidth + x] = new Color32(255,
                    (byte)Mathf.Lerp(43, 216, hot), (byte)Mathf.Lerp(6, 124, hot * hot),
                    (byte)(244 * alpha));
            }
            flameTexture.SetPixels32(pixels);
            flameTexture.Apply(false, false);
        }

        private void OnDestroy()
        {
            if (flameMesh != null) Destroy(flameMesh);
            if (flameMaterial != null) Destroy(flameMaterial);
            if (flameTexture != null) Destroy(flameTexture);
        }
    }
}
