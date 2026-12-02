using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.VFX;

/// <summary>
/// 使用独立预览场景拍摄 Prefab，并负责所有临时渲染资源的生命周期
/// </summary>
public class PrefabPhotoRenderer : IDisposable
{
    #region 字段与属性

    /// <summary>预览实例所在层</summary>
    private const int PreviewLayer = 30;
    /// <summary>以 30 Hz 取样至 1.5 秒，给连续发射的粒子留出生成时间</summary>
    private const uint VisualEffectSampleSteps = 45;
    /// <summary>Unity 6 编辑器后台可能只派发编辑器回调，此入口可执行已排队的场景更新</summary>
    private static readonly Action UpdateSceneIfNeeded = (Action)Delegate.CreateDelegate(
        typeof(Action), typeof(EditorApplication), "UpdateSceneIfNeeded", false, false);
    /// <summary>异步取样结束后通知窗口重绘</summary>
    public event Action VisualEffectSampleCompleted;
    /// <summary>提交粒子模拟时的引擎帧号</summary>
    private int visualEffectRequestFrame = -1;
    /// <summary>是否只有特效参与取景，需要在模拟后取得其实际边界</summary>
    private bool useVisualEffectBounds;
    /// <summary>预览工具</summary>
    private PreviewRenderUtility previewUtility;
    /// <summary>当前 Prefab 临时实例</summary>
    private GameObject previewContainer;
    /// <summary>全部有效 Renderer 的合并边界</summary>
    private Bounds rendererBounds;
    /// <summary>是否已取得有效渲染边界</summary>
    private bool hasRendererBounds;
    /// <summary>PRU 背景样式</summary>
    private GUIStyle previewBackgroundStyle;

    /// <summary>当前实例是否可以拍摄</summary>
    public bool IsReady => previewUtility != null && previewContainer != null && hasRendererBounds && !IsSamplingVisualEffects;

    /// <summary>临时副本是否正在等待 Unity 处理特效模拟</summary>
    public bool IsSamplingVisualEffects => visualEffectRequestFrame >= 0;

    /// <summary>最近一次加载或拍摄错误</summary>
    public string LastError { get; private set; } = string.Empty;

    #endregion

    #region 实例生命周期

    /// <summary>
    /// 加载新的 Prefab 临时副本，静态模型立即就绪，含 VFX 的副本先准备拍摄帧
    /// </summary>
    /// <param name="prefab">待拍摄 Prefab</param>
    /// <returns>是否加载成功</returns>
    public bool LoadPrefab(GameObject prefab)
    {
        ClearInstance();
        LastError = string.Empty;
        if (prefab == null) return false;
        try
        {
            previewUtility = new PreviewRenderUtility(true);
            Camera previewCamera = previewUtility.camera;
            previewCamera.enabled = false;
            previewCamera.orthographic = false;
            previewCamera.cullingMask = 1 << PreviewLayer;
            previewCamera.clearFlags = CameraClearFlags.SolidColor;
            previewCamera.backgroundColor = Color.clear;
            previewCamera.allowHDR = false;
            previewCamera.allowMSAA = false;
            previewCamera.useOcclusionCulling = false;
            UniversalAdditionalCameraData cameraData = previewCamera.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = false;
            cameraData.requiresDepthOption = CameraOverrideOption.Off;
            cameraData.requiresColorOption = CameraOverrideOption.Off;

            previewContainer = new GameObject("PrefabPhoto_Container");
            previewContainer.hideFlags = HideFlags.HideAndDontSave;
            previewContainer.layer = PreviewLayer;
            previewContainer.SetActive(false);
            previewUtility.AddSingleGO(previewContainer);
            GameObject model = UnityEngine.Object.Instantiate(prefab, previewContainer.transform, false);
            model.name = prefab.name + "_PhotoPreview";
            foreach (Transform child in model.GetComponentsInChildren<Transform>(true)) child.gameObject.hideFlags = HideFlags.HideAndDontSave;
            model.SetLayerAllChild(PreviewLayer);
            DisableInstanceBehaviours(model);
            previewContainer.SetActive(true);
            if (!model.activeSelf) model.SetActive(true);
            hasRendererBounds = TryCalculateRendererBounds(previewContainer, out rendererBounds, out useVisualEffectBounds);
            if (!hasRendererBounds) throw new InvalidOperationException("Prefab 中没有启用且可见的 Renderer");
            QueueVisualEffectSample(model);
            return true;
        }
        catch (Exception ex)
        {
            ClearInstance();
            LastError = $"加载 Prefab 预览失败：{ex.Message}";
            return false;
        }
    }

    /// <summary>
    /// 禁用副本内会干扰独立拍摄或执行运行逻辑的组件
    /// </summary>
    /// <param name="instance">Prefab 临时副本</param>
    private static void DisableInstanceBehaviours(GameObject instance)
    {
        foreach (Camera childCamera in instance.GetComponentsInChildren<Camera>(true)) childCamera.enabled = false;
        foreach (Light childLight in instance.GetComponentsInChildren<Light>(true)) childLight.enabled = false;
        foreach (Animator animator in instance.GetComponentsInChildren<Animator>(true)) animator.enabled = false;
        foreach (Animation animation in instance.GetComponentsInChildren<Animation>(true)) animation.enabled = false;
        foreach (MonoBehaviour behaviour in instance.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (behaviour != null) behaviour.enabled = false;
        }
    }

    /// <summary>
    /// 合并临时副本中有效 Renderer 的世界边界，并识别仅靠粒子边界取景的预制
    /// </summary>
    /// <param name="instance">Prefab 临时副本</param>
    /// <param name="bounds">合并后的边界</param>
    /// <param name="onlyVisualEffects">所有有效 Renderer 是否均为 VFX</param>
    /// <returns>是否存在有效 Renderer</returns>
    private static bool TryCalculateRendererBounds(GameObject instance, out Bounds bounds, out bool onlyVisualEffects)
    {
        bounds = new Bounds();
        bool initialized = false;
        onlyVisualEffects = true;
        foreach (Renderer childRenderer in instance.GetComponentsInChildren<Renderer>(false))
        {
            if (!childRenderer.enabled || !childRenderer.gameObject.activeInHierarchy) continue;
            if (!(childRenderer is VFXRenderer)) onlyVisualEffects = false;
            if (!initialized)
            {
                bounds = childRenderer.bounds;
                initialized = true;
            }
            else bounds.Encapsulate(childRenderer.bounds);
        }
        return initialized;
    }

    /// <summary>
    /// 释放当前 Prefab 实例与 PRU
    /// </summary>
    private void ClearInstance()
    {
        EditorApplication.update -= CompleteVisualEffectSample;
        visualEffectRequestFrame = -1;
        if (previewContainer != null)
        {
            UnityEngine.Object.DestroyImmediate(previewContainer);
            previewContainer = null;
        }
        if (previewUtility != null)
        {
            previewUtility.Cleanup();
            previewUtility = null;
        }
        hasRendererBounds = false;
    }

    /// <summary>
    /// 释放拍摄器持有的全部 Unity 资源
    /// </summary>
    public void Dispose()
    {
        ClearInstance();
        GC.SuppressFinalize(this);
    }

    #endregion

    #region 特效取样

    /// <summary>暂停副本上的活动特效并提交固定步长模拟，让预览与导出拍摄同一份粒子状态</summary>
    private void QueueVisualEffectSample(GameObject model)
    {
        foreach (VisualEffect effect in model.GetComponentsInChildren<VisualEffect>())
        {
            if (!effect.isActiveAndEnabled || effect.visualEffectAsset == null) continue;
            effect.pause = true;
            effect.Simulate(1f / 30f, VisualEffectSampleSteps);
            visualEffectRequestFrame = Time.frameCount;
        }
        if (!IsSamplingVisualEffects) return;
        EditorApplication.QueuePlayerLoopUpdate();
        EditorApplication.update += CompleteVisualEffectSample;
    }

    /// <summary>在 GUI 绘制之外等待 VFX 完成更新，再开放拍摄并刷新纯特效预制的边界</summary>
    private void CompleteVisualEffectSample()
    {
        EditorApplication.update -= CompleteVisualEffectSample;
        if (!IsSamplingVisualEffects || EditorApplication.isPlayingOrWillChangePlaymode) return;
        GameObject sampledContainer = previewContainer;
        try
        {
            if (Time.frameCount == visualEffectRequestFrame) UpdateSceneIfNeeded?.Invoke();
            if (sampledContainer != previewContainer || !IsSamplingVisualEffects) return;
            if (Time.frameCount == visualEffectRequestFrame)
            {
                EditorApplication.QueuePlayerLoopUpdate();
                EditorApplication.update += CompleteVisualEffectSample;
                return;
            }
            if (useVisualEffectBounds)
                hasRendererBounds = TryCalculateRendererBounds(previewContainer, out rendererBounds, out _);
        }
        catch (Exception ex)
        {
            hasRendererBounds = false;
            LastError = $"特效采样失败：{ex.Message}";
        }
        visualEffectRequestFrame = -1;
        VisualEffectSampleCompleted?.Invoke();
    }

    #endregion

    #region 拍摄

    /// <summary>
    /// 按指定像素尺寸拍摄当前 Prefab，调用方负责销毁返回纹理
    /// </summary>
    /// <param name="settings">完整拍摄参数</param>
    /// <param name="width">输出宽度</param>
    /// <param name="height">输出高度</param>
    /// <returns>带 Alpha 的拍摄结果，失败返回 null</returns>
    public Texture2D Capture(PrefabPhotoSettings settings, int width, int height)
    {
        LastError = string.Empty;
        if (!IsReady)
        {
            LastError = "请先选择包含有效 Renderer 的 Prefab";
            return null;
        }
        Texture2D result = null;
        RenderTexture renderTexture = null;
        RenderTexture previousActive = RenderTexture.active;
        bool previewBegan = false;
        Camera previewCamera = previewUtility.camera;
        try
        {
            renderTexture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
            {
                name = "PrefabPhoto_RenderTexture",
                antiAliasing = 1,
                useMipMap = false,
                autoGenerateMips = false
            };
            renderTexture.Create();
            if (previewBackgroundStyle == null) previewBackgroundStyle = new GUIStyle("PreBackground");
            previewUtility.BeginPreview(new Rect(0f, 0f, width, height), previewBackgroundStyle);
            previewBegan = true;
            ConfigureCamera(settings, width, height);
            ConfigureLighting(settings);
            previewCamera.targetTexture = renderTexture;
            // PRU 会按窗口区域缩小相机视口，绑定自有 RT 后必须恢复完整输出范围
            previewCamera.rect = new Rect(0f, 0f, 1f, 1f);
            previewCamera.pixelRect = new Rect(0f, 0f, width, height);
            previewCamera.aspect = (float)width / Mathf.Max(1, height);
            previewCamera.Render();
            previewCamera.targetTexture = null;
            previewUtility.EndPreview();
            previewBegan = false;

            RenderTexture.active = renderTexture;
            result = new Texture2D(width, height, TextureFormat.RGBA32, false, false)
            {
                name = "PrefabPhoto_Result"
            };
            result.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
            result.Apply();
            CompositeBackground(result, settings);
            return result;
        }
        catch (Exception ex)
        {
            if (result != null) UnityEngine.Object.DestroyImmediate(result);
            LastError = $"拍摄失败：{ex.Message}";
            return null;
        }
        finally
        {
            previewCamera.targetTexture = null;
            if (previewBegan) previewUtility.EndPreview();
            RenderTexture.active = previousActive;
            if (renderTexture != null)
            {
                renderTexture.Release();
                UnityEngine.Object.DestroyImmediate(renderTexture);
            }
        }
    }

    /// <summary>
    /// 根据包围盒八角点、FOV 和输出宽高比设置透视相机
    /// </summary>
    /// <param name="settings">拍摄参数</param>
    /// <param name="width">输出宽度</param>
    /// <param name="height">输出高度</param>
    private void ConfigureCamera(PrefabPhotoSettings settings, int width, int height)
    {
        Camera previewCamera = previewUtility.camera;
        float aspect = (float)width / Mathf.Max(1, height);
        float radius = Mathf.Max(0.001f, rendererBounds.size.magnitude * 0.5f);
        float verticalFov = settings.fieldOfView * Mathf.Deg2Rad;
        float tanVertical = Mathf.Tan(verticalFov * 0.5f);
        float tanHorizontal = tanVertical * aspect;
        Quaternion rotation = Quaternion.Euler(settings.cameraAngles);
        Vector3 right = rotation * Vector3.right;
        Vector3 up = rotation * Vector3.up;
        Vector3 forward = rotation * Vector3.forward;
        Vector3 center = rendererBounds.center;
        Vector3 target = center + settings.targetOffset;
        bool lookAtTarget = settings.cameraOffsetMode == PrefabPhotoCameraOffsetMode.LookAtTarget;
        Vector3 framingCenter = lookAtTarget ? center : target;
        float distance = 0.001f;
        for (int x = 0; x < 2; x++)
        {
            for (int y = 0; y < 2; y++)
            {
                for (int z = 0; z < 2; z++)
                {
                    Vector3 corner = new Vector3(x == 0 ? rendererBounds.min.x : rendererBounds.max.x,
                        y == 0 ? rendererBounds.min.y : rendererBounds.max.y,
                        z == 0 ? rendererBounds.min.z : rendererBounds.max.z);
                    Vector3 offset = corner - framingCenter;
                    float depth = Vector3.Dot(offset, forward);
                    float distanceX = Mathf.Abs(Vector3.Dot(offset, right)) * settings.frameMargin / Mathf.Max(0.0001f, tanHorizontal) - depth;
                    float distanceY = Mathf.Abs(Vector3.Dot(offset, up)) * settings.frameMargin / Mathf.Max(0.0001f, tanVertical) - depth;
                    distance = Mathf.Max(distance, distanceX, distanceY, 0.001f - depth);
                }
            }
        }
        Vector3 cameraPosition = framingCenter - forward * distance;
        Quaternion cameraRotation = rotation;
        if (lookAtTarget && settings.targetOffset.sqrMagnitude > 0.000001f)
        {
            Vector3 lookDirection = target - cameraPosition;
            if (lookDirection.sqrMagnitude > 0.000001f)
            {
                Quaternion unrolledRotation = Quaternion.Euler(settings.cameraAngles.x, settings.cameraAngles.y, 0f);
                Vector3 direction = lookDirection.normalized;
                Vector3 lookUp = unrolledRotation * Vector3.up;
                if (Mathf.Abs(Vector3.Dot(direction, lookUp)) > 0.999f) lookUp = unrolledRotation * Vector3.right;
                Quaternion lookRotation = Quaternion.LookRotation(direction, lookUp);
                cameraRotation = lookRotation * Quaternion.Euler(0f, 0f, settings.cameraAngles.z);
            }
        }
        previewCamera.transform.SetPositionAndRotation(cameraPosition, cameraRotation);
        previewCamera.fieldOfView = settings.fieldOfView;
        previewCamera.aspect = aspect;
        float centerDepth = lookAtTarget ? Vector3.Dot(center - cameraPosition, cameraRotation * Vector3.forward) : distance;
        previewCamera.nearClipPlane = Mathf.Max(0.001f, centerDepth - radius * 1.05f);
        previewCamera.farClipPlane = Mathf.Max(previewCamera.nearClipPlane + 0.01f, centerDepth + radius * 1.05f + 0.01f);
        UniversalAdditionalCameraData cameraData = previewCamera.GetUniversalAdditionalCameraData();
        cameraData.renderShadows = settings.shadowsEnabled;
    }

    /// <summary>
    /// 设置仅作用于预览场景的方向光和环境光
    /// </summary>
    /// <param name="settings">拍摄参数</param>
    private void ConfigureLighting(PrefabPhotoSettings settings)
    {
        Light[] previewLights = previewUtility.lights;
        if (previewLights != null && previewLights.Length > 0 && previewLights[0] != null)
        {
            Light keyLight = previewLights[0];
            keyLight.enabled = true;
            keyLight.type = LightType.Directional;
            keyLight.color = settings.lightColor;
            keyLight.intensity = settings.lightIntensity;
            keyLight.cullingMask = 1 << PreviewLayer;
            keyLight.transform.rotation = Quaternion.Euler(settings.lightAngles);
            keyLight.shadows = settings.shadowsEnabled ? LightShadows.Soft : LightShadows.None;
            keyLight.shadowStrength = settings.shadowStrength;
            RenderSettings.sun = keyLight;
        }
        if (previewLights != null)
        {
            for (int i = 1; i < previewLights.Length; i++)
            {
                if (previewLights[i] != null) previewLights[i].enabled = false;
            }
        }
        Color ambient = settings.ambientColor * settings.ambientIntensity;
        ambient.a = 1f;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = ambient;
        RenderSettings.ambientIntensity = 1f;
        RenderSettings.fog = false;
        RenderSettings.skybox = null;
    }

    #endregion

    #region 背景合成

    /// <summary>
    /// 将透明拍摄结果与纯色或线性渐变背景合成
    /// </summary>
    /// <param name="texture">待合成纹理</param>
    /// <param name="settings">背景参数</param>
    private static void CompositeBackground(Texture2D texture, PrefabPhotoSettings settings)
    {
        if (settings.backgroundMode == PrefabPhotoBackgroundMode.Transparent) return;
        Color32[] pixels = texture.GetPixels32();
        int width = texture.width;
        int height = texture.height;
        float radians = settings.gradientAngle * Mathf.Deg2Rad;
        Vector2 gradientDirection = new Vector2(Mathf.Sin(radians), -Mathf.Cos(radians));
        float directionScale = Mathf.Max(0.0001f, Mathf.Abs(gradientDirection.x) + Mathf.Abs(gradientDirection.y));
        for (int y = 0; y < height; y++)
        {
            float normalizedY = height <= 1 ? 0f : ((float)y / (height - 1) - 0.5f);
            for (int x = 0; x < width; x++)
            {
                int index = y * width + x;
                Color background = settings.solidBackgroundColor;
                if (settings.backgroundMode == PrefabPhotoBackgroundMode.LinearGradient)
                {
                    float normalizedX = width <= 1 ? 0f : ((float)x / (width - 1) - 0.5f);
                    float projection = normalizedX * gradientDirection.x + normalizedY * gradientDirection.y;
                    float t = Mathf.Clamp01(0.5f + projection / directionScale);
                    background = Color.Lerp(settings.gradientColorA, settings.gradientColorB, t);
                }
                pixels[index] = BlendOverOpaqueBackground(pixels[index], background);
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, false);
    }

    /// <summary>
    /// 将一个带 Alpha 的前景像素混合到不透明背景
    /// </summary>
    /// <param name="foreground">前景像素</param>
    /// <param name="background">不透明背景颜色</param>
    /// <returns>合成后的不透明像素</returns>
    private static Color32 BlendOverOpaqueBackground(Color32 foreground, Color background)
    {
        Color32 background32 = background;
        int foregroundAlpha = foreground.a;
        int inverseAlpha = 255 - foregroundAlpha;
        return new Color32(
            (byte)((foreground.r * foregroundAlpha + background32.r * inverseAlpha + 127) / 255),
            (byte)((foreground.g * foregroundAlpha + background32.g * inverseAlpha + 127) / 255),
            (byte)((foreground.b * foregroundAlpha + background32.b * inverseAlpha + 127) / 255),
            255);
    }

    #endregion
}
