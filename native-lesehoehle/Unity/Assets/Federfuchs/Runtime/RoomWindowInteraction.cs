using UnityEngine;

namespace Federfuchs.Native
{
    /// <summary>Toggles the view through the fixed round window, never its frame or glass.</summary>
    public sealed class RoomWindowInteraction : MonoBehaviour
    {
        public Transform ViewBackdrop;
        public Light WindowLight;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly Color TwilightTint = new(.54f, .68f, .98f, 1f);
        private static readonly Color TwilightLight = new(.48f, .66f, 1f, 1f);
        private Renderer backdropRenderer;
        private Transform boundBackdrop;
        private Light boundLight;
        private MaterialPropertyBlock baselineBlock, workingBlock;
        private Color backdropColor, initialLightColor;
        private float initialIntensity;
        private int colorProperty = -1;
        private bool twilight;

        public bool IsBound { get { if(boundBackdrop!=ViewBackdrop||boundLight!=WindowLight)Rebind();return backdropRenderer||boundLight; } }

        public string Status
        {
            get
            {
                if (isActiveAndEnabled && (boundBackdrop != ViewBackdrop || boundLight != WindowLight))
                    Rebind();
                return !backdropRenderer && !boundLight ? "Fensteraussicht nicht verbunden"
                    : twilight ? "Fensteraussicht: Blaue Stunde" : "Fensteraussicht: Original";
            }
        }

        public void Toggle()
        {
            if (!isActiveAndEnabled) return;
            if (boundBackdrop != ViewBackdrop || boundLight != WindowLight)
                Rebind();
            if (!backdropRenderer && !boundLight) return;
            twilight = !twilight;
            Apply();
        }

        private void OnEnable() => Rebind();
        private void OnDisable()
        {
            Restore();
            boundBackdrop = null;
            twilight = false;
        }

        private void Rebind()
        {
            Restore();
            boundBackdrop = ViewBackdrop;
            // Bind the backdrop plane explicitly, never a parent containing frame, glass or foliage.
            backdropRenderer = boundBackdrop ? boundBackdrop.GetComponent<Renderer>() : null;
            boundLight = WindowLight;
            colorProperty = -1;
            if (backdropRenderer && backdropRenderer.sharedMaterial)
            {
                var material = backdropRenderer.sharedMaterial;
                colorProperty = material.HasProperty(BaseColor) ? BaseColor
                              : material.HasProperty(ColorId) ? ColorId : -1;
                if (colorProperty >= 0)
                {
                    baselineBlock ??= new MaterialPropertyBlock();
                    workingBlock ??= new MaterialPropertyBlock();
                    backdropRenderer.GetPropertyBlock(baselineBlock, 0);
                    backdropColor = baselineBlock.HasColor(colorProperty)
                        ? baselineBlock.GetColor(colorProperty) : material.GetColor(colorProperty);
                }
            }
            if (colorProperty < 0) backdropRenderer = null;
            if (boundLight)
            {
                initialLightColor = boundLight.color;
                initialIntensity = boundLight.intensity;
            }
            twilight = false;
        }

        private void Apply()
        {
            if (!twilight)
            {
                ResetAppearance();
                return;
            }
            if (backdropRenderer)
            {
                backdropRenderer.GetPropertyBlock(workingBlock, 0);
                workingBlock.SetColor(colorProperty, backdropColor * TwilightTint);
                backdropRenderer.SetPropertyBlock(workingBlock, 0);
            }
            if (boundLight)
            {
                boundLight.color = TwilightLight;
                boundLight.intensity = initialIntensity * .58f;
            }
        }

        private void ResetAppearance()
        {
            if (backdropRenderer)
                backdropRenderer.SetPropertyBlock(baselineBlock.isEmpty ? null : baselineBlock, 0);
            if (boundLight)
            {
                boundLight.color = initialLightColor;
                boundLight.intensity = initialIntensity;
            }
        }

        private void Restore()
        {
            if (twilight) ResetAppearance();
            backdropRenderer = null;
            boundLight = null;
        }
    }
}
