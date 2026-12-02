using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 预制照片生成编辑器窗口
/// </summary>
public class PrefabPhotoEditorWindow : EditorWindow
{
    #region 窗口状态

    /// <summary>当前共享配置</summary>
    private PrefabPhotoSettings settings;
    /// <summary>独立拍摄器</summary>
    private PrefabPhotoRenderer photoRenderer;
    /// <summary>当前选择的 Prefab</summary>
    private GameObject selectedPrefab;
    /// <summary>拍摄器已加载的 Prefab</summary>
    private GameObject loadedPrefab;
    /// <summary>缓存的低分辨率预览纹理</summary>
    private Texture2D previewTexture;
    /// <summary>左侧设置滚动位置</summary>
    private Vector2 settingsScrollPosition;
    /// <summary>是否需要重新生成预览</summary>
    private bool previewDirty = true;
    /// <summary>是否正在生成预览</summary>
    private bool isRenderingPreview;
    /// <summary>当前状态文本</summary>
    private string statusMessage = string.Empty;
    /// <summary>当前状态级别</summary>
    private MessageType statusMessageType = MessageType.Info;

    /// <summary>预览纹理最大单边像素</summary>
    private const int PreviewMaxSize = 512;

    #endregion

    #region 生命周期

    /// <summary>
    /// 打开预制照片生成窗口
    /// </summary>
    [MenuItem("框架/工具弹窗/预制照片生成")]
    public static void ShowWindow()
    {
        PrefabPhotoEditorWindow window = GetWindow<PrefabPhotoEditorWindow>("预制照片生成");
        window.minSize = new Vector2(900f, 600f);
        window.Show();
    }

    /// <summary>
    /// 加载项目配置并恢复上次拍摄对象
    /// </summary>
    private void OnEnable()
    {
        string loadError;
        settings = PrefabPhotoSettings.Load(out loadError);
        selectedPrefab = settings.ResolvePrefab();
        loadedPrefab = selectedPrefab;
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            photoRenderer = CreatePhotoRenderer();
            if (selectedPrefab != null) photoRenderer.LoadPrefab(selectedPrefab);
        }
        previewDirty = true;
        if (!string.IsNullOrEmpty(loadError)) SetStatus(loadError, MessageType.Warning);
        else if (photoRenderer != null && !string.IsNullOrEmpty(photoRenderer.LastError)) SetStatus(photoRenderer.LastError, MessageType.Error);
        EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;
    }

    /// <summary>
    /// 保存配置并释放全部临时预览资源
    /// </summary>
    private void OnDisable()
    {
        EditorApplication.playModeStateChanged -= HandlePlayModeStateChanged;
        SaveSettingsOnClose();
        DestroyPreviewTexture();
        if (photoRenderer != null)
        {
            photoRenderer.Dispose();
            photoRenderer = null;
        }
    }

    /// <summary>
    /// Play 模式切换时清理并在返回编辑模式后重建预览
    /// </summary>
    /// <param name="state">Play 模式状态</param>
    private void HandlePlayModeStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingEditMode)
        {
            SaveSettingsOnClose();
            DestroyPreviewTexture();
            if (photoRenderer != null)
            {
                photoRenderer.Dispose();
                photoRenderer = null;
            }
            loadedPrefab = null;
        }
        else if (state == PlayModeStateChange.EnteredEditMode)
        {
            previewDirty = true;
            Repaint();
        }
    }

    #endregion

    #region 窗口绘制

    /// <summary>
    /// 绘制设置、实时预览和导出操作
    /// </summary>
    private void OnGUI()
    {
        if (settings == null) settings = PrefabPhotoSettings.Load(out _);
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorGUILayout.HelpBox("预制照片生成仅在编辑模式下可用，返回编辑模式后会自动恢复预览。", MessageType.Info);
            return;
        }
        EnsurePreviewRenderer();
        EditorGUILayout.BeginHorizontal();
        DrawSettingsPanel();
        DrawPreviewPanel();
        EditorGUILayout.EndHorizontal();
    }

    /// <summary>
    /// 绘制左侧拍摄参数与导出区域
    /// </summary>
    private void DrawSettingsPanel()
    {
        EditorGUILayout.BeginVertical(GUILayout.Width(400f));
        settingsScrollPosition = EditorGUILayout.BeginScrollView(settingsScrollPosition);
        EditorGUI.BeginChangeCheck();
        DrawPrefabSection();
        EditorGUILayout.Space(8f);
        DrawOutputSection();
        EditorGUILayout.Space(8f);
        DrawCameraSection();
        EditorGUILayout.Space(8f);
        DrawLightingSection();
        EditorGUILayout.Space(8f);
        DrawBackgroundSection();
        if (EditorGUI.EndChangeCheck()) HandleSettingsChanged();
        EditorGUILayout.Space(12f);
        DrawExportSection();
        EditorGUILayout.EndScrollView();
        EditorGUILayout.EndVertical();
    }

    /// <summary>
    /// 绘制 Prefab 选择区
    /// </summary>
    private void DrawPrefabSection()
    {
        EditorGUILayout.LabelField("拍摄对象", EditorStyles.boldLabel);
        selectedPrefab = (GameObject)EditorGUILayout.ObjectField("Prefab", selectedPrefab, typeof(GameObject), false);
        if (selectedPrefab == null) EditorGUILayout.HelpBox("从 Project 窗口拖入一个 Prefab。", MessageType.Info);
    }

    /// <summary>
    /// 绘制输出尺寸与导出路径区
    /// </summary>
    private void DrawOutputSection()
    {
        EditorGUILayout.LabelField("输出设置", EditorStyles.boldLabel);
        settings.outputWidth = EditorGUILayout.DelayedIntField("宽度（像素）", settings.outputWidth);
        settings.outputHeight = EditorGUILayout.DelayedIntField("高度（像素）", settings.outputHeight);
        EditorGUILayout.LabelField("导出目录（可拖入文件夹或 PNG）");
        EditorGUILayout.BeginHorizontal();
        settings.exportDirectory = EditorGUILayout.DelayedTextField(settings.exportDirectory);
        if (GUILayout.Button("浏览", GUILayout.Width(52f))) BrowseForExportDirectory();
        if (GUILayout.Button("打开", GUILayout.Width(52f))) OpenExportDirectory();
        EditorGUILayout.EndHorizontal();
        Rect directoryRow = GUILayoutUtility.GetLastRect();
        HandleExportPathDrag(directoryRow);
        settings.exportFileName = EditorGUILayout.DelayedTextField("PNG 文件名", settings.exportFileName);
    }

    /// <summary>
    /// 绘制相机参数区
    /// </summary>
    private void DrawCameraSection()
    {
        EditorGUILayout.LabelField("相机", EditorStyles.boldLabel);
        settings.cameraAngles.x = EditorGUILayout.Slider("俯仰角", settings.cameraAngles.x, -90f, 90f);
        settings.cameraAngles.y = EditorGUILayout.Slider("偏航角", settings.cameraAngles.y, 0f, 360f);
        settings.cameraAngles.z = EditorGUILayout.Slider("滚转角", settings.cameraAngles.z, -180f, 180f);
        settings.fieldOfView = EditorGUILayout.Slider("FOV", settings.fieldOfView, 1f, 120f);
        settings.frameMargin = EditorGUILayout.Slider("取景缩放（小=近）", settings.frameMargin, 0.05f, 3f);
        string[] offsetOptions = { "局部观察点（相机原地转向）", "整体平移（旧方式）" };
        settings.cameraOffsetMode = (PrefabPhotoCameraOffsetMode)EditorGUILayout.Popup("偏移方式", (int)settings.cameraOffsetMode, offsetOptions);
        settings.targetOffset = EditorGUILayout.Vector3Field("观察目标偏移", settings.targetOffset);
        if (settings.cameraOffsetMode == PrefabPhotoCameraOffsetMode.LookAtTarget)
            EditorGUILayout.HelpBox("偏移只改变观察目标，相机位置不动；降低取景缩放可拉近局部。", MessageType.None);
    }

    /// <summary>
    /// 绘制方向光、环境光和阴影参数区
    /// </summary>
    private void DrawLightingSection()
    {
        EditorGUILayout.LabelField("光照", EditorStyles.boldLabel);
        settings.lightColor = EditorGUILayout.ColorField("方向光颜色", settings.lightColor);
        settings.lightIntensity = EditorGUILayout.Slider("方向光强度", settings.lightIntensity, 0f, 8f);
        settings.lightAngles = EditorGUILayout.Vector3Field("方向光角度", settings.lightAngles);
        settings.shadowsEnabled = EditorGUILayout.Toggle("启用阴影", settings.shadowsEnabled);
        using (new EditorGUI.DisabledScope(!settings.shadowsEnabled))
        {
            settings.shadowStrength = EditorGUILayout.Slider("阴影强度", settings.shadowStrength, 0f, 1f);
        }
        settings.ambientColor = EditorGUILayout.ColorField("环境光颜色", settings.ambientColor);
        settings.ambientIntensity = EditorGUILayout.Slider("环境光强度", settings.ambientIntensity, 0f, 8f);
    }

    /// <summary>
    /// 绘制透明、纯色和渐变背景参数区
    /// </summary>
    private void DrawBackgroundSection()
    {
        EditorGUILayout.LabelField("背景", EditorStyles.boldLabel);
        string[] backgroundOptions = { "透明", "纯色", "线性渐变" };
        settings.backgroundMode = (PrefabPhotoBackgroundMode)EditorGUILayout.Popup("背景类型", (int)settings.backgroundMode, backgroundOptions);
        if (settings.backgroundMode == PrefabPhotoBackgroundMode.SolidColor)
        {
            settings.solidBackgroundColor = EditorGUILayout.ColorField("背景颜色", settings.solidBackgroundColor);
        }
        else if (settings.backgroundMode == PrefabPhotoBackgroundMode.LinearGradient)
        {
            settings.gradientColorA = EditorGUILayout.ColorField("渐变颜色 A", settings.gradientColorA);
            settings.gradientColorB = EditorGUILayout.ColorField("渐变颜色 B", settings.gradientColorB);
            settings.gradientAngle = EditorGUILayout.Slider("渐变方向", settings.gradientAngle, 0f, 360f);
            EditorGUILayout.LabelField("0° 从上到下，90° 从左到右。", EditorStyles.miniLabel);
        }
        else EditorGUILayout.LabelField("导出的 PNG 将保留透明 Alpha。", EditorStyles.miniLabel);
    }

    /// <summary>
    /// 绘制导出按钮与状态信息
    /// </summary>
    private void DrawExportSection()
    {
        bool canExport = selectedPrefab != null && photoRenderer != null && photoRenderer.IsReady;
        using (new EditorGUI.DisabledScope(!canExport))
        {
            if (GUILayout.Button("导出指定像素照片", GUILayout.Height(36f))) ExportPhoto();
        }
        if (GUILayout.Button("重新生成预览", GUILayout.Height(24f))) RebuildPreviewRenderer();
        if (!string.IsNullOrEmpty(statusMessage)) EditorGUILayout.HelpBox(statusMessage, statusMessageType);
    }

    /// <summary>
    /// 绘制右侧自适应实时预览
    /// </summary>
    private void DrawPreviewPanel()
    {
        EditorGUILayout.BeginVertical();
        EditorGUILayout.LabelField("实时预览", EditorStyles.boldLabel);
        EditorGUILayout.LabelField($"正式导出：{settings.outputWidth} × {settings.outputHeight} px（预览最高 {PreviewMaxSize}px）", EditorStyles.miniLabel);
        Rect previewRect = GUILayoutUtility.GetRect(100f, float.MaxValue, 100f, float.MaxValue, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        if (Event.current.type == EventType.Repaint && previewDirty && photoRenderer != null && photoRenderer.IsReady) RenderPreview();
        if (previewTexture != null) EditorGUI.DrawTextureTransparent(previewRect, previewTexture, ScaleMode.ScaleToFit);
        else if (photoRenderer != null && photoRenderer.IsSamplingVisualEffects)
            EditorGUILayout.HelpBox("正在采样预制中的粒子特效…", MessageType.Info);
        else EditorGUILayout.HelpBox("选择有效 Prefab 后在此显示拍摄效果。", MessageType.None);
        EditorGUILayout.EndVertical();
    }

    #endregion

    #region 设置变更与预览

    /// <summary>创建拍摄器并在异步粒子取样结束后重新绘制窗口</summary>
    private PrefabPhotoRenderer CreatePhotoRenderer()
    {
        var renderer = new PrefabPhotoRenderer();
        renderer.VisualEffectSampleCompleted += HandleVisualEffectSampleCompleted;
        return renderer;
    }

    /// <summary>显示特效取样结果并请求拍摄已准备好的副本</summary>
    private void HandleVisualEffectSampleCompleted()
    {
        if (!string.IsNullOrEmpty(photoRenderer.LastError)) SetStatus(photoRenderer.LastError, MessageType.Error);
        previewDirty = true;
        Repaint();
    }

    /// <summary>
    /// 处理任意参数变更，按需更换 Prefab 并保存项目配置
    /// </summary>
    private void HandleSettingsChanged()
    {
        ValidateSelectedPrefab();
        if (selectedPrefab != loadedPrefab)
        {
            string previousAutoName = loadedPrefab != null ? loadedPrefab.name + ".png" : "PrefabPhoto.png";
            bool useAutoName = string.IsNullOrWhiteSpace(settings.exportFileName) || settings.exportFileName == previousAutoName;
            settings.SetPrefab(selectedPrefab);
            loadedPrefab = selectedPrefab;
            if (selectedPrefab != null && useAutoName) settings.exportFileName = selectedPrefab.name + ".png";
            RebuildPreviewRenderer();
        }
        settings.Normalize();
        previewDirty = true;
        DestroyPreviewTexture();
        SaveSettings();
        Repaint();
    }

    /// <summary>
    /// 限制对象字段只保留 Prefab 资产
    /// </summary>
    private void ValidateSelectedPrefab()
    {
        if (selectedPrefab == null) return;
        string assetPath = AssetDatabase.GetAssetPath(selectedPrefab);
        if (!string.IsNullOrEmpty(assetPath) && assetPath.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)) return;
        selectedPrefab = null;
        SetStatus("所选对象不是 Prefab 资产，请重新选择。", MessageType.Warning);
    }

    /// <summary>
    /// 域重载或 Play 切换后按当前配置恢复拍摄器
    /// </summary>
    private void EnsurePreviewRenderer()
    {
        if (photoRenderer != null || selectedPrefab == null) return;
        photoRenderer = CreatePhotoRenderer();
        loadedPrefab = selectedPrefab;
        photoRenderer.LoadPrefab(selectedPrefab);
        previewDirty = true;
    }

    /// <summary>
    /// 强制重建当前 Prefab 的预览实例
    /// </summary>
    private void RebuildPreviewRenderer()
    {
        if (photoRenderer == null) photoRenderer = CreatePhotoRenderer();
        loadedPrefab = selectedPrefab;
        photoRenderer.LoadPrefab(selectedPrefab);
        DestroyPreviewTexture();
        previewDirty = true;
        if (!string.IsNullOrEmpty(photoRenderer.LastError)) SetStatus(photoRenderer.LastError, MessageType.Error);
        else SetStatus("预览已刷新。", MessageType.Info);
        Repaint();
    }

    /// <summary>
    /// 仅在预览脏时生成限定分辨率的缓存纹理
    /// </summary>
    private void RenderPreview()
    {
        previewDirty = false;
        if (isRenderingPreview || photoRenderer == null || !photoRenderer.IsReady) return;
        isRenderingPreview = true;
        try
        {
            float scale = Mathf.Min(1f, (float)PreviewMaxSize / Mathf.Max(settings.outputWidth, settings.outputHeight));
            int previewWidth = Mathf.Max(1, Mathf.RoundToInt(settings.outputWidth * scale));
            int previewHeight = Mathf.Max(1, Mathf.RoundToInt(settings.outputHeight * scale));
            Texture2D newPreview = photoRenderer.Capture(settings, previewWidth, previewHeight);
            DestroyPreviewTexture();
            if (newPreview != null) previewTexture = newPreview;
            else SetStatus(photoRenderer.LastError, MessageType.Error);
        }
        finally
        {
            isRenderingPreview = false;
        }
    }

    /// <summary>
    /// 销毁当前缓存预览纹理
    /// </summary>
    private void DestroyPreviewTexture()
    {
        if (previewTexture == null) return;
        DestroyImmediate(previewTexture);
        previewTexture = null;
    }

    #endregion

    #region 导出路径交互

    /// <summary>
    /// 弹出系统目录选择框并记录目录
    /// </summary>
    private void BrowseForExportDirectory()
    {
        string currentDirectory;
        try
        {
            currentDirectory = settings.GetExportDirectoryAbsolute();
        }
        catch
        {
            currentDirectory = PrefabPhotoSettings.ProjectRoot;
        }
        if (!Directory.Exists(currentDirectory)) currentDirectory = PrefabPhotoSettings.ProjectRoot;
        string selectedDirectory = EditorUtility.OpenFolderPanel("选择照片导出目录", currentDirectory, string.Empty);
        if (string.IsNullOrEmpty(selectedDirectory)) return;
        settings.SetExportDirectory(selectedDirectory);
        GUI.changed = true;
    }

    /// <summary>
    /// 在系统文件管理器中打开当前导出目录
    /// </summary>
    private void OpenExportDirectory()
    {
        try
        {
            string directory = settings.GetExportDirectoryAbsolute();
            if (!Directory.Exists(directory))
            {
                SetStatus("导出目录尚不存在，导出时会自动创建。", MessageType.Warning);
                return;
            }
            EditorUtility.RevealInFinder(directory);
        }
        catch (Exception ex)
        {
            SetStatus($"无法打开导出目录：{ex.Message}", MessageType.Error);
        }
    }

    /// <summary>
    /// 处理 Project 或系统文件管理器的目录/PNG 拖放
    /// </summary>
    /// <param name="dropArea">接受拖放的区域</param>
    private void HandleExportPathDrag(Rect dropArea)
    {
        Event currentEvent = Event.current;
        if (!dropArea.Contains(currentEvent.mousePosition)) return;
        if (currentEvent.type != EventType.DragUpdated && currentEvent.type != EventType.DragPerform) return;
        if (!TryGetDroppedExportPath(out string directory, out string fileName))
        {
            DragAndDrop.visualMode = DragAndDropVisualMode.Rejected;
            return;
        }
        DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
        if (currentEvent.type == EventType.DragPerform)
        {
            DragAndDrop.AcceptDrag();
            settings.SetExportDirectory(directory);
            if (!string.IsNullOrEmpty(fileName)) settings.exportFileName = fileName;
            GUI.changed = true;
        }
        currentEvent.Use();
    }

    /// <summary>
    /// 从当前拖拽数据解析导出目录和可选 PNG 文件名
    /// </summary>
    /// <param name="directory">解析出的目录</param>
    /// <param name="fileName">PNG 文件名</param>
    /// <returns>是否包含可用路径</returns>
    private static bool TryGetDroppedExportPath(out string directory, out string fileName)
    {
        directory = string.Empty;
        fileName = string.Empty;
        foreach (UnityEngine.Object draggedObject in DragAndDrop.objectReferences)
        {
            string assetPath = AssetDatabase.GetAssetPath(draggedObject);
            if (AssetDatabase.IsValidFolder(assetPath))
            {
                directory = assetPath;
                return true;
            }
            if (!string.IsNullOrEmpty(assetPath))
            {
                directory = Path.GetDirectoryName(assetPath);
                if (assetPath.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) fileName = Path.GetFileName(assetPath);
                return !string.IsNullOrEmpty(directory);
            }
        }
        foreach (string rawPath in DragAndDrop.paths)
        {
            if (string.IsNullOrWhiteSpace(rawPath)) continue;
            string path = PrefabPhotoSettings.GetAbsolutePath(rawPath);
            if (Directory.Exists(path))
            {
                directory = path;
                return true;
            }
            if (File.Exists(path))
            {
                directory = Path.GetDirectoryName(path);
                if (path.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) fileName = Path.GetFileName(path);
                return !string.IsNullOrEmpty(directory);
            }
        }
        return false;
    }

    #endregion

    #region 配置保存

    /// <summary>
    /// 保存当前项目共享配置并在失败时显示状态
    /// </summary>
    private void SaveSettings()
    {
        if (settings == null) return;
        if (!settings.TrySave(out string error)) SetStatus(error, MessageType.Error);
    }

    /// <summary>
    /// 关闭或进入 Play 前保存配置，路径规范化失败时记录错误
    /// </summary>
    private void SaveSettingsOnClose()
    {
        if (settings == null) return;
        try
        {
            settings.SetExportDirectory(settings.exportDirectory);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[预制照片] 规范化导出目录失败：{ex.Message}");
        }
        if (!settings.TrySave(out string error)) Debug.LogError("[预制照片] " + error);
    }

    /// <summary>
    /// 更新窗口状态文本
    /// </summary>
    /// <param name="message">状态内容</param>
    /// <param name="messageType">状态级别</param>
    private void SetStatus(string message, MessageType messageType)
    {
        statusMessage = message;
        statusMessageType = messageType;
    }

    #endregion

    #region PNG 导出

    /// <summary>
    /// 按完整目标尺寸拍摄并写出 PNG
    /// </summary>
    private void ExportPhoto()
    {
        if (photoRenderer == null || !photoRenderer.IsReady)
        {
            SetStatus("没有可导出的有效 Prefab。", MessageType.Error);
            return;
        }
        Texture2D exportTexture = null;
        try
        {
            settings.Normalize();
            settings.SetExportDirectory(settings.exportDirectory);
            string directory = settings.GetExportDirectoryAbsolute();
            string fileName = ValidateAndNormalizeFileName(settings.exportFileName);
            settings.exportFileName = fileName;
            string fullPath = Path.Combine(directory, fileName);
            if (File.Exists(fullPath) && !EditorUtility.DisplayDialog("确认覆盖", $"目标照片已存在：\n{fullPath}\n\n是否覆盖？", "覆盖", "取消")) return;
            Directory.CreateDirectory(directory);
            EditorUtility.DisplayProgressBar("预制照片生成", $"正在拍摄 {settings.outputWidth} × {settings.outputHeight}", 0.35f);
            exportTexture = photoRenderer.Capture(settings, settings.outputWidth, settings.outputHeight);
            if (exportTexture == null) throw new InvalidOperationException(photoRenderer.LastError);
            EditorUtility.DisplayProgressBar("预制照片生成", "正在编码并写入 PNG", 0.75f);
            PixelDa.PixelDaImageUtil.SavePng(exportTexture, fullPath);
            SaveSettings();
            RevealExportedPhoto(fullPath);
            SetStatus($"导出成功：{fullPath}", MessageType.Info);
        }
        catch (Exception ex)
        {
            SetStatus($"导出失败：{ex.Message}", MessageType.Error);
            EditorUtility.DisplayDialog("预制照片导出失败", ex.Message, "确定");
        }
        finally
        {
            if (exportTexture != null) DestroyImmediate(exportTexture);
            EditorUtility.ClearProgressBar();
            Repaint();
        }
    }

    /// <summary>
    /// 校验文件名并补齐 PNG 扩展名
    /// </summary>
    /// <param name="fileName">用户输入文件名</param>
    /// <returns>可安全写入的文件名</returns>
    private static string ValidateAndNormalizeFileName(string fileName)
    {
        string normalized = string.IsNullOrWhiteSpace(fileName) ? "PrefabPhoto.png" : fileName.Trim();
        if (Path.GetFileName(normalized) != normalized || normalized.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            throw new ArgumentException("PNG 文件名包含路径分隔符或无效字符");
        if (!normalized.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) normalized += ".png";
        return normalized;
    }

    /// <summary>
    /// 导入项目内照片或在系统文件管理器中定位外部照片
    /// </summary>
    /// <param name="fullPath">照片完整路径</param>
    private static void RevealExportedPhoto(string fullPath)
    {
        string normalizedPath = PrefabPhotoSettings.GetAbsolutePath(fullPath);
        string relativePath = Path.GetRelativePath(PrefabPhotoSettings.ProjectRoot, normalizedPath).Replace('\\', '/');
        if (relativePath == "Assets" || relativePath.StartsWith("Assets/", StringComparison.Ordinal))
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(relativePath, ImportAssetOptions.ForceUpdate);
            UnityEngine.Object exportedAsset = AssetDatabase.LoadMainAssetAtPath(relativePath);
            Selection.activeObject = exportedAsset;
            if (exportedAsset != null) EditorGUIUtility.PingObject(exportedAsset);
        }
        else EditorUtility.RevealInFinder(normalizedPath);
    }

    #endregion
}
