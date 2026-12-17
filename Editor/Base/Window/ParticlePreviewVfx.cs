using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.VFX;

/// <summary>在粒子预览场景中驱动 VFX Graph，示例参数仅写入临时组件。</summary>
internal sealed class ParticlePreviewVfx : IDisposable
{
    #region 预览状态
    private VisualEffect effect;
    private GraphicsBuffer positions;
    private GraphicsBuffer colors;

    /// <summary>由发射范围和运动端点估算的取景区域。</summary>
    public Bounds Bounds { get; private set; }
    /// <summary>按延迟与最长粒子寿命估算的预览时段，单位为秒。</summary>
    public float Duration { get; private set; }
    /// <summary>引擎最近一次更新后的存活粒子数。</summary>
    public int ParticleCount => effect == null ? 0 : Mathf.Max(0, effect.aliveParticleCount);
    /// <summary>提示哪些输入在预览中使用了示例数据。</summary>
    public string Hint { get; private set; } = string.Empty;
    #endregion

    #region 加载与播放
    /// <summary>为未激活的预览容器绑定特效图，补齐运行时输入后激活。</summary>
    public void Load(GameObject root, string path)
    {
        var asset = AssetDatabase.LoadAssetAtPath<VisualEffectAsset>(path);
        if (asset == null) throw new InvalidOperationException("无法加载 VFX Graph，请检查资源和导入状态。");
        effect = root.AddComponent<VisualEffect>();
        effect.visualEffectAsset = asset;
        effect.resetSeedOnPlay = false;
        effect.startSeed = 1;
        ConfigurePreview(asset);
        root.SetActive(true);
        effect.pause = true;
    }

    /// <summary>按固定种子重置到初始事件，保持手动模拟。</summary>
    public void Restart()
    {
        effect.Reinit();
        effect.pause = true;
        EditorApplication.QueuePlayerLoopUpdate();
    }

    /// <summary>按预览时间轴的固定步长推进，并请求编辑器提交 GPU 模拟。</summary>
    public void Simulate(int steps)
    {
        if (steps <= 0) return;
        effect.Simulate(1f / ParticlePreviewStage.FrameRate, (uint)steps);
        EditorApplication.QueuePlayerLoopUpdate();
    }

    /// <summary>预览容器销毁后释放本实例为拖尾创建的 GPU 缓冲区。</summary>
    public void Dispose()
    {
        positions?.Dispose();
        colors?.Dispose();
        positions = null;
        colors = null;
    }
    #endregion

    #region 取景与示例数据
    /// <summary>按图公开的属性推算时长和范围，避免使用为防裁剪而放大的渲染边界。</summary>
    private void ConfigurePreview(VisualEffectAsset asset)
    {
        if (effect.HasGraphicsBuffer("PositionBuffer") && effect.HasGraphicsBuffer("ColorBuffer"))
            ConfigureTrail();
        if (effect.HasInt("NumCount") && effect.GetInt("NumCount") == 0)
        {
            effect.SetInt("NumCount", 3);
            Hint = "示例数字";
        }
        if (effect.HasVector3("MeshSize") && effect.GetVector3("MeshSize") == Vector3.zero)
        {
            effect.SetVector3("MeshSize", Vector3.one);
            if (effect.HasFloat("EffectSize") && effect.GetFloat("EffectSize") == 0f)
                effect.SetFloat("EffectSize", 0.05f);
            Hint = "示例网格参数";
        }

        var properties = new List<VFXExposedProperty>();
        asset.GetExposedProperties(properties);
        float lifetime = 0f;
        float size = 2.4f;
        foreach (var property in properties)
        {
            string name = property.name;
            if (effect.HasFloat(name))
            {
                if (name.IndexOf("Lifetime", StringComparison.OrdinalIgnoreCase) >= 0)
                    lifetime = Mathf.Max(lifetime, effect.GetFloat(name));
                if (name.EndsWith("Size", StringComparison.Ordinal))
                    size = Mathf.Max(size, effect.GetFloat(name));
            }
            if (name.Contains("Color") && effect.HasVector4(name) && effect.GetVector4(name) == Vector4.zero)
            {
                effect.SetVector4(name, new Vector4(0.5f, 0.3f, 1.2f, 1f));
                if (Hint.Length == 0) Hint = "示例配色";
            }
        }
        float delay = effect.HasFloat("StartDelay") ? effect.GetFloat("StartDelay") : 0f;
        Duration = Mathf.Clamp(delay + (lifetime > 0f ? lifetime + 0.25f : 3f), 1f, 8f);
        var bounds = new Bounds(Vector3.zero, Vector3.one * size);
        if (effect.HasVector3("RangeSize")) bounds.Encapsulate(new Bounds(Vector3.zero, effect.GetVector3("RangeSize")));
        if (effect.HasVector3("StartPosition")) bounds.Encapsulate(new Bounds(effect.GetVector3("StartPosition"), Vector3.one));
        if (effect.HasVector3("EndPosition")) bounds.Encapsulate(new Bounds(effect.GetVector3("EndPosition"), Vector3.one));
        Bounds = bounds;
    }

    /// <summary>为依赖外部轨迹的图提供一段弧线，位置和颜色均按图中的 float3 格式上传。</summary>
    private void ConfigureTrail()
    {
        const int count = 96;
        var points = new Vector3[count];
        var tints = new Vector3[count];
        for (int i = 0; i < count; i++)
        {
            float t = i / (count - 1f);
            float angle = t * Mathf.PI * 2f;
            points[i] = new Vector3(t * 2f - 1f, 0.45f * Mathf.Sin(angle), 0.3f * Mathf.Cos(angle));
            tints[i] = Vector3.Lerp(new Vector3(0.1f, 0.8f, 1f), new Vector3(1f, 0.25f, 0.5f), t);
        }
        positions = new GraphicsBuffer(GraphicsBuffer.Target.Structured, count, 3 * sizeof(float));
        colors = new GraphicsBuffer(GraphicsBuffer.Target.Structured, count, 3 * sizeof(float));
        positions.SetData(points);
        colors.SetData(tints);
        effect.SetGraphicsBuffer("PositionBuffer", positions);
        effect.SetGraphicsBuffer("ColorBuffer", colors);
        if (effect.HasInt("PositionCount")) effect.SetInt("PositionCount", count);
        if (effect.HasFloat("SpawnInterval")) effect.SetFloat("SpawnInterval", 0.5f);
        if (effect.HasFloat("Lifetime")) effect.SetFloat("Lifetime", 1f);
        if (effect.HasFloat("ParticleSize")) effect.SetFloat("ParticleSize", 0.06f);
        if (effect.HasFloat("StartAlpha")) effect.SetFloat("StartAlpha", 1f);
        Hint = "示例轨迹与配色";
    }
    #endregion
}
