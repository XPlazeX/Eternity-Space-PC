using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Supplies rect dimensions in Canvas pixels to UI/WaveComposite and draws the
/// entire rect regardless of the Image's sprite, fill mode or preserve aspect.
/// Shared materials remain untouched; callers can explicitly create an owned
/// material when an individual image needs animated wave properties.
/// </summary>
[ExecuteAlways]
[DisallowMultipleComponent]
[RequireComponent(typeof(Image))]
[AddComponentMenu("UI/Effects/UI Wave Composite Image")]
public sealed class UIWaveCompositeImage : BaseMeshEffect
{
    private static readonly int WaveColorProperty = Shader.PropertyToID("_WaveColor");
    private static readonly int TimeScaleProperty = Shader.PropertyToID("_TimeScale");
    private static readonly int TimeOffsetProperty = Shader.PropertyToID("_TimeOffset");

    private Material ownedMaterial;
    private Material previousMaterial;

    public Color WaveColor => RequireOwnedMaterial().GetColor(WaveColorProperty);
    public float TimeScale => RequireOwnedMaterial().GetFloat(TimeScaleProperty);

    public static void ValidateMaterialOrThrow(Material material, string context)
    {
        if (material == null)
            throw new InvalidOperationException(context + ": a wave material is required.");
        if (material.shader == null || material.shader.name != "UI/WaveComposite")
            throw new InvalidOperationException(context + ": the avatar material must use UI/WaveComposite.");
        if (!material.HasProperty(WaveColorProperty) || !material.HasProperty(TimeScaleProperty)
            || !material.HasProperty(TimeOffsetProperty))
            throw new InvalidOperationException(context + ": the wave material needs _WaveColor, _TimeScale and _TimeOffset.");

        ValidateColor(material.GetColor(WaveColorProperty), context + " wave color");
        ValidateFinite(material.GetFloat(TimeScaleProperty), context + " time scale");
        ValidateFinite(material.GetFloat(TimeOffsetProperty), context + " time offset");
    }

    public void InitializeMaterial(Material sourceMaterial)
    {
        ValidateMaterialOrThrow(sourceMaterial, name);
        if (graphic == null)
            throw new InvalidOperationException(name + ": UIWaveCompositeImage requires an Image.");
        if (sourceMaterial == ownedMaterial)
            throw new InvalidOperationException(name + ": initialize from a source material, not this image's owned clone.");

        ReleaseOwnedMaterial();
        previousMaterial = graphic.material;
        ownedMaterial = new Material(sourceMaterial)
        {
            name = sourceMaterial.name + " (" + name + ")",
            hideFlags = HideFlags.HideAndDontSave
        };
        graphic.material = ownedMaterial;
        // StencilMaterial caches a copy of the base material. Keep that private
        // copy current even after masks or Canvas hierarchy change.
        Canvas.willRenderCanvases += SynchronizeRenderingMaterial;
        graphic.SetMaterialDirty();
    }

    public void SetWaveState(Color color, float timeScale)
    {
        ValidateColor(color, name + " wave color");
        ValidateFinite(timeScale, name + " time scale");
        Material material = RequireOwnedMaterial();
        float oldScale = material.GetFloat(TimeScaleProperty);
        float offset = material.GetFloat(TimeOffsetProperty);
        // The shader evaluates _Time.y * _TimeScale + _TimeOffset. Compensate
        // every speed change so fading to zero freezes the current pattern.
        offset += Time.time * (oldScale - timeScale);
        ValidateFinite(offset, name + " calculated wave time offset");
        material.SetColor(WaveColorProperty, color);
        material.SetFloat(TimeOffsetProperty, offset);
        material.SetFloat(TimeScaleProperty, timeScale);
        SynchronizeRenderingMaterial();
        graphic.SetMaterialDirty();
    }

    public void ReleaseOwnedMaterial()
    {
        Canvas.willRenderCanvases -= SynchronizeRenderingMaterial;
        if (ownedMaterial == null)
            return;

        Material material = ownedMaterial;
        ownedMaterial = null;
        if (graphic != null && graphic.material == material)
        {
            graphic.material = previousMaterial;
            if (graphic is MaskableGraphic maskableGraphic)
                maskableGraphic.RecalculateMasking();
            graphic.SetMaterialDirty();
        }
        previousMaterial = null;

        if (Application.isPlaying)
            Destroy(material);
        else
            DestroyImmediate(material);
    }

    protected override void OnDestroy()
    {
        ReleaseOwnedMaterial();
        base.OnDestroy();
    }

    private Material RequireOwnedMaterial()
    {
        if (ownedMaterial == null || graphic == null || graphic.material != ownedMaterial)
            throw new InvalidOperationException(name + ": initialize an owned wave material before changing its state.");
        return ownedMaterial;
    }

    private void SynchronizeRenderingMaterial()
    {
        if (ownedMaterial == null || graphic == null || !graphic.isActiveAndEnabled || graphic.material != ownedMaterial)
            return;

        Material renderingMaterial = graphic.materialForRendering;
        if (renderingMaterial == null || renderingMaterial == ownedMaterial || renderingMaterial == previousMaterial)
            return;

        // uGUI stencil copies use HideAndDontSave and are unique to our owned
        // base. Never write to a supplied shared material returned by another effect.
        if ((renderingMaterial.hideFlags & HideFlags.HideAndDontSave) != HideFlags.HideAndDontSave
            || renderingMaterial.shader != ownedMaterial.shader)
            return;

        renderingMaterial.SetColor(WaveColorProperty, ownedMaterial.GetColor(WaveColorProperty));
        renderingMaterial.SetFloat(TimeScaleProperty, ownedMaterial.GetFloat(TimeScaleProperty));
        renderingMaterial.SetFloat(TimeOffsetProperty, ownedMaterial.GetFloat(TimeOffsetProperty));
    }

    private static void ValidateFinite(float value, string context)
    {
        if (float.IsNaN(value) || float.IsInfinity(value))
            throw new ArgumentOutOfRangeException(context, "The value must be finite.");
    }

    private static void ValidateColor(Color color, string context)
    {
        ValidateFinite(color.r, context);
        ValidateFinite(color.g, context);
        ValidateFinite(color.b, context);
        ValidateFinite(color.a, context);
    }

    protected override void OnEnable()
    {
        EnableRectSizeChannel();
        base.OnEnable();
    }

    protected override void OnCanvasHierarchyChanged()
    {
        base.OnCanvasHierarchyChanged();
        EnableRectSizeChannel();
        if (graphic != null)
            graphic.SetVerticesDirty();
    }

    private void EnableRectSizeChannel()
    {
        // Leave other users' channels enabled. Shared and nested Canvases need
        // this channel too; removing it on disable could break another Image.
        if (graphic == null || graphic.canvas == null)
            return;

        Canvas canvas = graphic.canvas;
        if ((canvas.additionalShaderChannels & AdditionalCanvasShaderChannels.TexCoord1) == 0)
            canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1;
    }

    public override void ModifyMesh(VertexHelper vertices)
    {
        if (!IsActive() || graphic == null)
            return;

        EnableRectSizeChannel();
        Rect rect = graphic.GetPixelAdjustedRect();
        vertices.Clear();
        if (rect.width <= 0f || rect.height <= 0f)
            return;

        Color32 color = graphic.color;
        Vector4 size = new Vector4(rect.width, rect.height, 0f, 0f);
        AddVertex(vertices, new Vector2(rect.xMin, rect.yMin), new Vector2(0f, 0f), size, color);
        AddVertex(vertices, new Vector2(rect.xMin, rect.yMax), new Vector2(0f, 1f), size, color);
        AddVertex(vertices, new Vector2(rect.xMax, rect.yMax), new Vector2(1f, 1f), size, color);
        AddVertex(vertices, new Vector2(rect.xMax, rect.yMin), new Vector2(1f, 0f), size, color);
        vertices.AddTriangle(0, 1, 2);
        vertices.AddTriangle(2, 3, 0);
    }

    private static void AddVertex(VertexHelper vertices, Vector2 position, Vector2 uv,
        Vector4 size, Color32 color)
    {
        UIVertex vertex = UIVertex.simpleVert;
        vertex.position = new Vector3(position.x, position.y, 0f);
        vertex.color = color;
        vertex.uv0 = new Vector4(uv.x, uv.y, 0f, 0f);
        vertex.uv1 = size;
        vertices.AddVert(vertex);
    }
}
