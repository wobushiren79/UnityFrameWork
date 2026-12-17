using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

/// <summary>粒子预览专用场景。只在临时副本上模拟，按固定帧推进和回看。</summary>
internal sealed class ParticlePreviewStage : IDisposable
{
    #region 预览状态
    public const int FrameRate = 60;
    private const float Step = 1f / FrameRate;
    private readonly PreviewRenderUtility preview = new PreviewRenderUtility(true);
    private GameObject container;
    private ParticleSystem root;
    private ParticleSystem[] systems;
    private ParticleSystemRenderer[] renderers;
    private TrailRenderer[] trails;
    private ParticlePreviewVfx vfx;
    private readonly ParticleSystem.Particle[] sample = new ParticleSystem.Particle[1];
    private readonly Dictionary<Material, Material> previewMaterials = new Dictionary<Material, Material>();
    private RenderObjectsPass forwardPass;
    private bool nativeLoop;
    private bool pixelFx;
    private int emissionFrames;

    /// <summary>预览相机取景依据，播放时保持稳定。</summary>
    public Bounds Bounds { get; private set; }
    /// <summary>初始俯仰和水平角，兼顾单面粒子片的朝向。</summary>
    public Vector2 DefaultAngles { get; private set; } = new Vector2(18f, -22f);
    /// <summary>当前播放帧。</summary>
    public int Frame { get; private set; }
    /// <summary>时间轴长度，单次效果包含尾部尚未消失的粒子。</summary>
    public int TotalFrames { get; private set; }
    /// <summary>是否移动发射器以展示拖尾或按距离发射的效果。</summary>
    public bool Moving { get; private set; }
    /// <summary>说明循环方式或图形预览所用的示例输入。</summary>
    public string Mode => vfx != null ? (vfx.Hint.Length == 0 ? "VFX Graph" : vfx.Hint) : nativeLoop ? "原生循环" : "单次播放";
    /// <summary>当前所有活动发射器的存活粒子数。</summary>
    public int ParticleCount
    {
        get
        {
            if (vfx != null) return vfx.ParticleCount;
            int count = 0;
            foreach (var system in systems) count += system.particleCount;
            return count;
        }
    }
    #endregion

    #region 加载与清理
    /// <summary>在独立场景创建临时实例，激活之前关闭脚本及其它会干扰预览的组件。</summary>
    public void Load(ParticlePreviewCatalog.Entry entry)
    {
        container = EditorUtility.CreateGameObjectWithHideFlags("Particle Preview", HideFlags.HideAndDontSave);
        container.SetActive(false);
        preview.AddSingleGO(container);
        Camera camera = preview.camera;
        camera.enabled = false;
        camera.cullingMask = ~0;
        camera.allowMSAA = false;
        camera.useOcclusionCulling = false;
        camera.clearFlags = CameraClearFlags.SolidColor;
        preview.lights[0].intensity = 1.2f;
        preview.lights[0].transform.rotation = Quaternion.Euler(45f, -35f, 0f);
        preview.ambientColor = Color.gray;
        if (UniversalRenderPipeline.asset != null && UniversalRenderPipeline.asset.scriptableRenderer.GetType().Name == "Renderer2D")
        {
            // URP 2D 的默认绘制列表不包含受光粒子和部分 Shader Graph 的前向通道。
            forwardPass = new RenderObjectsPass("Particle Preview", RenderPassEvent.AfterRenderingTransparents,
                new[] { "UniversalForward", "UniversalForwardOnly" }, RenderQueueType.Transparent, ~0,
                new RenderObjects.CustomCameraSettings());
        }

        if (entry.Kind == "VFX")
        {
            vfx = new ParticlePreviewVfx();
            vfx.Load(container, entry.Path);
            TotalFrames = Mathf.CeilToInt(vfx.Duration * FrameRate);
            Bounds = vfx.Bounds;
            Restart();
            return;
        }

        pixelFx = entry.Kind == "PixelFX";
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(entry.Path);
        if (prefab == null) throw new InvalidOperationException("预制体已移动或丢失，请刷新列表。");
        GameObject instance = Object.Instantiate(prefab, container.transform, false);
        instance.transform.localPosition = Vector3.zero;
        foreach (var behaviour in instance.GetComponentsInChildren<Behaviour>(true))
            if (behaviour != null) behaviour.enabled = false;
        instance.SetActive(true);
        container.SetActive(true);
        foreach (var renderer in instance.GetComponentsInChildren<Renderer>()) PrepareMaterials(renderer);
        root = instance.GetComponent<ParticleSystem>();
        if (root == null) throw new InvalidOperationException("预制体根节点缺少 ParticleSystem。");
        root.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        systems = instance.GetComponentsInChildren<ParticleSystem>();
        renderers = new ParticleSystemRenderer[systems.Length];
        trails = instance.GetComponentsInChildren<TrailRenderer>();
        Moving = trails.Length > 0;
        nativeLoop = root.main.loop;
        float duration = 0f;
        for (int i = 0; i < systems.Length; i++)
        {
            var system = systems[i];
            var main = system.main;
            main.stopAction = ParticleSystemStopAction.None;
            if (system.useAutoRandomSeed) system.randomSeed = (uint)(i + 1);
            renderers[i] = system.GetComponent<ParticleSystemRenderer>();
            var emission = system.emission;
            if (emission.enabled && emission.rateOverDistance.constantMax > 0f) Moving = true;
            duration = Mathf.Max(duration, (main.duration + main.startDelay.constantMax) / Mathf.Max(0.01f, main.simulationSpeed));
        }
        if (pixelFx) DefaultAngles = Vector2.zero;
        else if (systems.Length == 1 && renderers[0] && renderers[0].alignment == ParticleSystemRenderSpace.Local
                 && root.transform.forward.y > 0.9f)
            DefaultAngles = new Vector2(-35f, -22f);
        emissionFrames = Mathf.CeilToInt(Mathf.Clamp(duration, 0.1f, 30f) * FrameRate);
        Measure();
    }

    /// <summary>空场景没有可供软粒子淡出的地表深度，仅在临时材质上关闭深度淡出。</summary>
    private void PrepareMaterials(Renderer renderer)
    {
        var materials = renderer.sharedMaterials;
        bool changed = false;
        for (int i = 0; i < materials.Length; i++)
        {
            Material source = materials[i];
            if (!source || !source.IsKeywordEnabled("_SOFTPARTICLES_ON")) continue;
            if (!previewMaterials.TryGetValue(source, out Material copy))
            {
                copy = new Material(source) { hideFlags = HideFlags.HideAndDontSave };
                copy.DisableKeyword("_SOFTPARTICLES_ON");
                previewMaterials.Add(source, copy);
            }
            materials[i] = copy;
            changed = true;
        }
        if (changed) renderer.sharedMaterials = materials;
    }

    /// <summary>销毁临时实例，释放图形缓冲区、相机、渲染纹理和预览场景。</summary>
    public void Dispose()
    {
        if (container != null) Object.DestroyImmediate(container);
        foreach (Material material in previewMaterials.Values) Object.DestroyImmediate(material);
        previewMaterials.Clear();
        vfx?.Dispose();
        preview.Cleanup();
    }
    #endregion

    #region 时间轴
    /// <summary>清空已有粒子和轨迹，显式触发包括手动播放在内的所有子系统。</summary>
    public void Restart()
    {
        Frame = 0;
        if (vfx != null)
        {
            vfx.Restart();
            return;
        }
        root.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        container.transform.position = Vector3.zero;
        foreach (var trail in trails) trail.Clear();
        root.Play(true);
        root.Simulate(0f, true, true, false);
    }

    /// <summary>定位到指定帧，倒退时从零帧以同一种子重算。</summary>
    public void Seek(int frame)
    {
        frame = Mathf.Clamp(frame, 0, TotalFrames);
        if (frame < Frame) Restart();
        Simulate(frame - Frame);
    }

    /// <summary>推进指定帧数。原生循环跨周期保留存活粒子，其余效果从头重播。</summary>
    public void Advance(int frames, bool repeat)
    {
        while (frames > 0)
        {
            if (Frame >= TotalFrames)
            {
                if (!repeat) return;
                if (nativeLoop) Frame = 0;
                else Restart();
            }
            int count = Mathf.Min(frames, TotalFrames - Frame);
            Simulate(count);
            frames -= count;
        }
    }

    /// <summary>切换发射器移动演示，并按新的运动范围重新取景。</summary>
    public void SetMoving(bool moving)
    {
        if (vfx != null) return;
        Moving = moving;
        Measure();
    }

    /// <summary>每次只推进根粒子及其子级一次，避免对子发射器重复模拟。</summary>
    private void Simulate(int steps)
    {
        if (steps <= 0) return;
        if (vfx != null)
        {
            vfx.Simulate(steps);
            Frame += steps;
            return;
        }
        for (int i = 0; i < steps; i++)
        {
            Frame++;
            if (Moving)
            {
                float angle = 2f * Mathf.PI * Frame / TotalFrames;
                container.transform.position = new Vector3(2f * Mathf.Sin(angle), 0.5f * Mathf.Sin(2f * angle), 0f);
                foreach (var trail in trails) trail.AddPosition(trail.transform.position);
            }
            root.Simulate(Step, true, false, false);
        }
    }
    #endregion

    #region 取景与绘制
    /// <summary>在不同时刻合并活跃发射器的边界，兼顾短爆发、延迟发射和转场的偏移锚点。</summary>
    private void Measure()
    {
        TotalFrames = emissionFrames;
        Restart();
        Bounds bounds = default;
        int interval = Mathf.Max(1, TotalFrames / 16);
        for (int frame = 1; frame <= TotalFrames; frame += interval)
        {
            Seek(frame);
            IncludeVisibleParticles(ref bounds);
        }
        Seek(TotalFrames);
        // 暂停状态下 IsAlive 可能一直为真，单次特效通过存活数量判断尾帧。
        if (!nativeLoop)
        {
            for (int i = 0; i < 50 && ParticleCount > 0; i++)
            {
                Simulate(6);
                IncludeVisibleParticles(ref bounds);
            }
            TotalFrames = Frame;
        }
        // 独立场景没有地面，细长水滴会无限制地下落。初始镜头优先展示发射端附近。
        if (root.collision.enabled && bounds.size.y > Mathf.Max(10f, Mathf.Max(bounds.size.x, bounds.size.z) * 12f))
        {
            float height = Mathf.Max(5f, Mathf.Max(bounds.size.x, bounds.size.z) * 6f);
            bounds.min = new Vector3(bounds.min.x, bounds.max.y - height, bounds.min.z);
        }
        Bounds = bounds.size.sqrMagnitude > 0f ? bounds : new Bounds(Vector3.zero, Vector3.one * 3f);
        Restart();
    }

    /// <summary>跳过不绘制的空根节点，像素序列片按实际宽高计算，避免球形包围盒挤小画面。</summary>
    private void IncludeVisibleParticles(ref Bounds bounds)
    {
        for (int i = 0; i < systems.Length; i++)
        {
            var renderer = renderers[i];
            var system = systems[i];
            if (!renderer || !renderer.enabled || renderer.renderMode == ParticleSystemRenderMode.None || system.particleCount == 0)
                continue;
            Bounds current = renderer.bounds;
            if (pixelFx && system.particleCount == 1 && system.GetParticles(sample) == 1)
            {
                Vector3 size = sample[0].GetCurrentSize3D(system);
                current.size = new Vector3(size.x, size.y, 0.01f);
            }
            if (bounds.size.sqrMagnitude == 0f) bounds = current;
            else bounds.Encapsulate(current);
        }
    }

    /// <summary>按视口比例计算适配画面的半高，用于缩放和平移。</summary>
    public float HalfHeight(float aspect)
    {
        Vector3 extent = Bounds.extents;
        return Mathf.Max(0.05f, Mathf.Max(extent.y, extent.x / aspect)) * 1.18f;
    }

    /// <summary>通过项目渲染管线绘制独立场景，保持预览纹理和 IMGUI 状态成对恢复。</summary>
    public Texture Render(Rect rect, Quaternion rotation, Vector3 pan, float zoom, bool orthographic, Color background)
    {
        preview.BeginPreview(rect, GUIStyle.none);
        Texture texture;
        try
        {
            Camera camera = preview.camera;
            camera.aspect = rect.width / rect.height;
            float height = HalfHeight(camera.aspect) * zoom;
            float radius = Bounds.extents.magnitude;
            float distance = orthographic ? radius + 5f : height / Mathf.Tan(16f * Mathf.Deg2Rad);
            camera.orthographic = orthographic;
            camera.orthographicSize = height;
            camera.fieldOfView = 32f;
            camera.nearClipPlane = 0.001f;
            camera.farClipPlane = distance + radius * 3f + 100f;
            camera.transform.SetPositionAndRotation(Bounds.center + pan - rotation * Vector3.forward * distance, rotation);
            camera.backgroundColor = background;
            if (forwardPass != null) UniversalRenderPipeline.asset.scriptableRenderer.EnqueuePass(forwardPass);
            preview.Render(true, false);
        }
        finally
        {
            texture = preview.EndPreview();
        }
        return texture;
    }
    #endregion
}
