using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace Federfuchs.Native.Editor
{
    internal static class CaptureReferenceBuild
    {
        private const string PipelineDir = "Assets/Federfuchs/GeneratedURP";
        internal static void ConfigureURP()
        {
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset) return;
            Directory.CreateDirectory(PipelineDir);
            AssetDatabase.Refresh();
            var urpPath = PipelineDir + "/Pipeline.asset";
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(urpPath);
            if (!urp)
            {
                const string rendererPath = "Assets/UniversalRenderer.asset";
                if (AssetDatabase.LoadMainAssetAtPath(rendererPath))
                    throw new InvalidOperationException("Refusing to overwrite an existing renderer asset.");
                urp = UniversalRenderPipelineAsset.Create();
                if (!urp.LoadBuiltinRendererData(RendererType.UniversalRenderer))
                    throw new InvalidOperationException("Unity did not create its initialized universal renderer.");
                AssetDatabase.CreateAsset(urp, urpPath);
            }
            GraphicsSettings.defaultRenderPipeline = urp;
            QualitySettings.renderPipeline = urp;
            AssetDatabase.SaveAssets();
            if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset))
                throw new InvalidOperationException("URP initialization did not take effect.");
        }

        public static void BuildAndCapture()
        {
            var outDir = Environment.GetEnvironmentVariable("FEDERFUCHS_UNITY_PROOF");
            if (string.IsNullOrWhiteSpace(outDir) || !Path.IsPathRooted(outDir))
                throw new InvalidOperationException("Set an absolute FEDERFUCHS_UNITY_PROOF path.");
            ConfigureURP();
            MakeReferenceRoom.Build();
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.isLoaded || !scene.path.EndsWith("/ReferenceFirst.unity", StringComparison.Ordinal))
                throw new InvalidOperationException("The generated reference scene did not become active.");
            if (!Camera.main || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                throw new InvalidOperationException("Unity built the scene but has no graphics device for a real capture.");
            var cam = Camera.main;
            var at = cam.transform.position;
            var facing = cam.transform.rotation;
            try
            {
                Directory.CreateDirectory(outDir);
                Capture(cam, 1440, 900, Path.Combine(outDir, "Federfuchs-Unity-URP.png"));
                Capture(cam, 900, 1440, Path.Combine(outDir, "Federfuchs-Unity-Hochformat.png"));

                var origin = GameObject.Find("FF_SPACE_ORIGIN").transform.position;
                var forward = (GameObject.Find("FF_SPACE_DEPTH").transform.position - origin).normalized;
                var right = (GameObject.Find("FF_SPACE_RIGHT").transform.position - origin).normalized;
                cam.transform.SetPositionAndRotation(origin + forward * 5.2f - right * .3f + Vector3.up * 1.55f,
                    Quaternion.LookRotation(-forward, Vector3.up));
                Capture(cam, 1440, 900, Path.Combine(outDir, "Federfuchs-Unity-Rueckblick.png"));
                File.WriteAllLines(Path.Combine(outDir, "Unity-render.txt"), new[]{
                    "editor=" + Application.unityVersion,
                    "pipeline=" + GraphicsSettings.currentRenderPipeline.GetType().FullName,
                    "graphics=" + SystemInfo.graphicsDeviceType,
                    "scene=" + scene.path,
                    "view=actual Unity Editor camera (not iPhone, not Play Mode)",
                    "captures=forward-landscape,forward-portrait,reverse-landscape"
                });
                Debug.Log("FEDERFUCHS_UNITY_CAPTURE_OK");
            }
            finally
            {
                cam.transform.SetPositionAndRotation(at, facing);
            }
        }

        private static void Capture(Camera cam, int width, int height, string dest)
        {
            var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            var prior = RenderTexture.active;
            var priorAspect = cam.aspect;
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                cam.aspect = (float)width / height;
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                if (!RenderPipeline.SupportsRenderRequest(cam, request))
                    throw new InvalidOperationException("Active Unity pipeline rejected the single-camera request.");
                RenderPipeline.SubmitRenderRequest(cam, request);
                RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                texture.Apply();
                var pixels = texture.GetPixels32();
                int lo = 765, hi = 0, visible = 0, magenta = 0;
                foreach (var px in pixels)
                {
                    int level = px.r + px.g + px.b;
                    if (level < lo) lo = level;
                    if (level > hi) hi = level;
                    if (level > 100) visible++;
                    if (px.r > 210 && px.b > 210 && px.g < 25) magenta++;
                }
                if (hi - lo < 90 || visible * 20 < pixels.Length || magenta * 100 > pixels.Length)
                    throw new InvalidOperationException("Flat, nearly black or missing-shader frame: " + Path.GetFileName(dest));
                File.WriteAllBytes(dest, texture.EncodeToPNG());
            }
            finally
            {
                cam.aspect = priorAspect;
                RenderTexture.active = prior;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }
    }
}
