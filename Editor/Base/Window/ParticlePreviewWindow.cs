using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Entry = ParticlePreviewCatalog.Entry;

/// <summary>浏览框架粒子库，在编辑态独立场景中试播和检查特效。</summary>
public sealed class ParticlePreviewWindow : EditorWindow
{
    #region 窗口状态
    private const float RowHeight = 42f;
    private const string SearchControl = "ParticlePreviewSearch";
    private static readonly string[] Kinds = { "全部", "常规", "PixelFX", "VFX" };
    private static readonly string[] Projections = { "透视", "正交" };
    private static readonly string[] SpeedLabels = { "0.25×", "0.5×", "1×", "2×", "4×" };
    private readonly ParticlePreviewCatalog catalog = new ParticlePreviewCatalog();
    private readonly List<Entry> results = new List<Entry>();
    [SerializeField] private string selectedPath;
    [SerializeField] private string query = string.Empty;
    [SerializeField] private int kind;
    [SerializeField] private int category;
    [SerializeField] private int speed = 2;
    [SerializeField] private bool repeat = true;
    [SerializeField] private Color background = new Color(0.09f, 0.105f, 0.14f);
    private bool refreshPending;
    private Vector2 scroll;
    private int selected = -1;
    private bool reveal;
    private ParticlePreviewStage stage;
    private Texture vfxImage;
    private Rect vfxRect;
    private int vfxRepaints;
    private int lastVfxFrame = -1;
    private string error;
    private bool playing;
    private bool visible;
    private double lastUpdate;
    private double pendingFrames;
    private Vector2 angles;
    private Vector3 pan;
    private float zoom = 1f;
    private bool orthographic;
    private GUIStyle titleStyle;
    private GUIStyle kindStyle;

    /// <summary>当前过滤列表中的资源。</summary>
    private Entry Current => selected >= 0 && selected < results.Count ? results[selected] : null;
    /// <summary>围绕粒子中心旋转的相机朝向。</summary>
    private Quaternion Rotation => Quaternion.Euler(angles.x, angles.y, 0f);
    #endregion

    #region 生命周期
    /// <summary>从框架菜单打开粒子库。</summary>
    [MenuItem("框架/工具弹窗/粒子预览")]
    public static void ShowWindow()
    {
        GetWindow<ParticlePreviewWindow>("粒子预览").Show();
    }

    /// <summary>延迟到首次绘制时索引资源，避免在域重载期间加载预制体。</summary>
    private void OnEnable()
    {
        minSize = new Vector2(760f, 430f);
        wantsMouseMove = true;
        visible = true;
        refreshPending = true;
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    /// <summary>切回窗口时恢复时钟驱动。</summary>
    private void OnBecameVisible() => visible = true;

    /// <summary>隐藏页签时挂起模拟，保留当前时间和镜头。</summary>
    private void OnBecameInvisible() => visible = false;

    /// <summary>关闭窗口和脚本重载前释放临时场景。</summary>
    private void OnDisable()
    {
        EditorApplication.update -= Tick;
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        ReleaseStage();
    }

    /// <summary>在切换运行模式之前释放副本，回到编辑态再恢复列表。</summary>
    private void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingEditMode) ReleaseStage();
        if (state == PlayModeStateChange.EnteredEditMode) refreshPending = true;
        Repaint();
    }

    /// <summary>项目资源增删或改名后更新索引。</summary>
    private void OnProjectChange()
    {
        refreshPending = true;
        Repaint();
    }

    /// <summary>释放当前预览，清空播放计时。</summary>
    private void ReleaseStage()
    {
        playing = false;
        vfxImage = null;
        vfxRepaints = 0;
        lastVfxFrame = -1;
        stage?.Dispose();
        stage = null;
    }

    /// <summary>按编辑器时钟推进预览，被其它页签遮挡时不模拟，避免切回时追帧。</summary>
    private void Tick()
    {
        double now = EditorApplication.timeSinceStartup;
        double delta = Math.Min(now - lastUpdate, 0.1);
        lastUpdate = now;
        if (stage == null || !visible || EditorApplication.isCompiling) return;
        if (Current.Kind == "VFX")
        {
            if (vfxRect.width < 1f || (!playing && vfxRepaints <= 0)) return;
            if (lastVfxFrame == Time.frameCount)
            {
                EditorApplication.QueuePlayerLoopUpdate();
                return;
            }
            // 在上次 GPU 模拟完成后取图，再提交下一帧，避免 IMGUI 重绘时拿到空的 VFX 缓冲区。
            lastVfxFrame = Time.frameCount;
            vfxImage = stage.Render(vfxRect, Rotation, pan, zoom, orthographic, background);
            if (vfxRepaints > 0) vfxRepaints--;
            Repaint();
            if (vfxRepaints > 0 || playing) EditorApplication.QueuePlayerLoopUpdate();
        }
        if (!playing) return;
        pendingFrames += delta * ParticlePreviewStage.FrameRate * Math.Pow(2, speed - 2);
        int frames = (int)pendingFrames;
        if (frames <= 0) return;
        pendingFrames -= frames;
        stage.Advance(frames, repeat);
        if (Current.Kind == "VFX") vfxRepaints = 2;
        if (!repeat && stage.Frame == stage.TotalFrames) playing = false;
        Repaint();
    }
    #endregion

    #region 筛选与选择
    /// <summary>重建目录，保留仍然存在的分类和选中资源。</summary>
    private void RefreshCatalog()
    {
        refreshPending = false;
        string previous = category < catalog.Categories.Length ? catalog.Categories[category] : null;
        catalog.Refresh();
        if (previous != null) category = Array.IndexOf(catalog.Categories, previous);
        category = Mathf.Clamp(category, 0, catalog.Categories.Length - 1);
        Filter();
    }

    /// <summary>将来源、目录和关键词取交集。当前项被过滤掉时直接预览第一项。</summary>
    private void Filter()
    {
        results.Clear();
        foreach (var item in catalog.Entries)
        {
            if (kind != 0 && item.Kind != Kinds[kind]) continue;
            if (category != 0 && item.Category != catalog.Categories[category]) continue;
            if (item.Matches(query)) results.Add(item);
        }
        int index = results.FindIndex(item => item.Path == selectedPath);
        scroll = Vector2.zero;
        Select(results.Count == 0 ? -1 : Mathf.Max(0, index));
    }

    /// <summary>仅加载选中资源，异常时保留列表供切换和定位。</summary>
    private void Select(int index)
    {
        selected = index;
        reveal = true;
        if (Current != null && Current.Path == selectedPath && stage != null) return;
        ReleaseStage();
        error = null;
        selectedPath = Current?.Path;
        if (Current == null) return;
        try
        {
            stage = new ParticlePreviewStage();
            stage.Load(Current);
            ResetView();
            SetPlaying(true);
        }
        catch (Exception ex)
        {
            ReleaseStage();
            error = $"无法预览 {Current.Name}。{ex.Message}";
        }
        Repaint();
    }

    /// <summary>清空筛选条件并保留当前选择。</summary>
    private void ClearFilters()
    {
        kind = category = 0;
        query = string.Empty;
        GUI.FocusControl(null);
        Filter();
    }

    /// <summary>排除不存在的组合，例如同时选中 VFX 图和原生粒子的目录。</summary>
    private bool HasCompatibleCategory()
    {
        return category == 0 || kind == 0 || catalog.Entries.Exists(e =>
            e.Kind == Kinds[kind] && e.Category == catalog.Categories[category]);
    }
    #endregion

    #region 资源列表
    /// <summary>左侧浏览粒子，右侧独立查看当前资源。</summary>
    private void OnGUI()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorGUILayout.HelpBox("粒子预览会在返回编辑模式后恢复。", MessageType.Info);
            return;
        }
        if (refreshPending) RefreshCatalog();
        titleStyle ??= new GUIStyle(EditorStyles.boldLabel) { fontSize = 14 };
        kindStyle ??= new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleRight };
        HandleKeys();
        float width = Mathf.Clamp(position.width * 0.31f, 246f, 360f);
        DrawBrowser(width);
        EditorGUI.DrawRect(new Rect(width, 0f, 1f, position.height), new Color(0f, 0f, 0f, 0.32f));
        Rect right = new Rect(width + 1f, 0f, position.width - width - 1f, position.height);
        if (right.width < 2f || right.height < 160f) return;
        GUI.BeginGroup(right);
        DrawPreview(right.width, right.height);
        GUI.EndGroup();
        if (Event.current.type == EventType.MouseMove) Repaint();
    }

    /// <summary>显示检索、分类及来源筛选。切换到不兼容的来源时解除目录限制。</summary>
    private void DrawBrowser(float width)
    {
        GUI.Label(new Rect(10, 7, 78, 22), "粒子库", titleStyle);
        GUI.Label(new Rect(76, 9, width - 144, 18), $"{results.Count} / {catalog.Entries.Count}", EditorStyles.miniLabel);
        if (GUI.Button(new Rect(width - 58, 7, 48, 20), "刷新", EditorStyles.miniButton))
        {
            ReleaseStage();
            RefreshCatalog();
        }
        GUI.SetNextControlName(SearchControl);
        EditorGUI.BeginChangeCheck();
        Rect search = new Rect(10, 36, width - 20, 20);
        query = EditorGUI.TextField(search, query, EditorStyles.toolbarSearchField);
        if (string.IsNullOrEmpty(query) && GUI.GetNameOfFocusedControl() != SearchControl)
            GUI.Label(new Rect(28, 36, width - 40, 18), "搜索名称、分类或路径", EditorStyles.centeredGreyMiniLabel);
        if (query.Length > 0 && GUI.Button(new Rect(width - 30, 36, 18, 18), "×", EditorStyles.miniLabel))
        {
            query = string.Empty;
            GUI.FocusControl(null);
            GUI.changed = true;
        }
        int newKind = GUI.Toolbar(new Rect(10, 63, width - 20, 22), kind, Kinds, EditorStyles.miniButton);
        if (newKind != kind)
        {
            kind = newKind;
            if (!HasCompatibleCategory()) category = 0;
        }
        int newCategory = EditorGUI.Popup(new Rect(10, 93, width - 74, 20), category, catalog.Categories);
        if (category != newCategory)
        {
            category = newCategory;
            if (!HasCompatibleCategory()) kind = 0;
        }
        if (EditorGUI.EndChangeCheck()) Filter();
        if (GUI.Button(new Rect(width - 58, 93, 48, 18), "清空", EditorStyles.miniButton)) ClearFilters();
        DrawList(new Rect(0f, 121f, width, Mathf.Max(1f, position.height - 121f)));
    }

    /// <summary>只绘制可见行，使用方向键切换时将选中项目滚入视野。</summary>
    private void DrawList(Rect rect)
    {
        if (reveal && selected >= 0)
        {
            float top = selected * RowHeight;
            scroll.y = Mathf.Clamp(scroll.y, Mathf.Max(0f, top + RowHeight - rect.height), top);
            reveal = false;
        }
        float width = rect.width - 16f;
        scroll = GUI.BeginScrollView(rect, scroll, new Rect(0f, 0f, width, results.Count * RowHeight));
        int start = Mathf.FloorToInt(scroll.y / RowHeight);
        int end = Mathf.Min(results.Count, Mathf.CeilToInt((scroll.y + rect.height) / RowHeight));
        for (int i = start; i < end; i++)
        {
            Entry item = results[i];
            var row = new Rect(0f, i * RowHeight, width, RowHeight);
            bool hover = row.Contains(Event.current.mousePosition);
            if (i == selected)
            {
                EditorGUI.DrawRect(row, new Color(0.16f, 0.5f, 0.9f, 0.27f));
                EditorGUI.DrawRect(new Rect(0f, row.y, 3f, row.height), new Color(0.22f, 0.62f, 1f));
            }
            else if (hover) EditorGUI.DrawRect(row, new Color(0.5f, 0.5f, 0.5f, 0.17f));
            GUI.Label(new Rect(10f, row.y + 3f, width - 16f, 19f), item.DisplayName, i == selected ? EditorStyles.boldLabel : EditorStyles.label);
            GUI.Label(new Rect(10f, row.y + 21f, width - 84f, 16f), item.Category, EditorStyles.miniLabel);
            GUI.Label(new Rect(width - 74f, row.y + 21f, 66f, 16f), item.Kind, kindStyle);
            if (GUI.Button(row, new GUIContent(string.Empty, item.Path), GUIStyle.none))
            {
                GUI.FocusControl(null);
                if (i == selected && stage != null) Replay();
                else Select(i);
            }
        }
        GUI.EndScrollView();
    }
    #endregion

    #region 预览与播放
    /// <summary>显示资源操作、三维视口、播放时间轴和使用提示。</summary>
    private void DrawPreview(float width, float height)
    {
        if (Current == null)
        {
            string message = catalog.Entries.Count == 0 ? "框架特效目录中没有粒子资源" : "没有匹配的粒子";
            GUI.Label(new Rect(0, height / 2 - 30, width, 22), message, EditorStyles.centeredGreyMiniLabel);
            if (GUI.Button(new Rect(width / 2 - 42, height / 2, 84, 22), "清空筛选")) ClearFilters();
            return;
        }
        bool isVfx = Current.Kind == "VFX";
        GUI.Label(new Rect(10, 5, width - (isVfx ? 228 : 160), 24), new GUIContent(Current.Name, Current.Path), titleStyle);
        if (isVfx && GUI.Button(new Rect(width - 212, 7, 62, 20), "打开图", EditorStyles.miniButton))
            AssetDatabase.OpenAsset(AssetDatabase.LoadMainAssetAtPath(Current.Path));
        if (GUI.Button(new Rect(width - 144, 7, 72, 20), "复制名称", EditorStyles.miniButton))
            EditorGUIUtility.systemCopyBuffer = Current.Name;
        if (GUI.Button(new Rect(width - 66, 7, 56, 20), "定位", EditorStyles.miniButton))
            EditorGUIUtility.PingObject(AssetDatabase.LoadMainAssetAtPath(Current.Path));
        if (stage == null)
        {
            EditorGUI.HelpBox(new Rect(10, 40, width - 20, 58), error, MessageType.Warning);
            return;
        }

        orthographic = GUI.Toolbar(new Rect(10, 36, 100, 20), orthographic ? 1 : 0, Projections, EditorStyles.miniButton) == 1;
        if (GUI.Button(new Rect(120, 36, 44, 20), "正视", EditorStyles.miniButtonLeft)) angles = Vector2.zero;
        if (GUI.Button(new Rect(164, 36, 44, 20), "侧视", EditorStyles.miniButtonMid)) angles = new Vector2(0f, 90f);
        if (GUI.Button(new Rect(208, 36, 44, 20), "俯视", EditorStyles.miniButtonRight)) angles = new Vector2(90f, 0f);
        if (GUI.Button(new Rect(262, 36, 66, 20), "复位  F", EditorStyles.miniButton)) ResetView();
        GUI.Label(new Rect(width - 106, 36, 36, 20), "背景");
        background = EditorGUI.ColorField(new Rect(width - 70, 37, 60, 18), GUIContent.none, background, false, false, false);

        Rect viewport = new Rect(0, 64, width, height - 152);
        HandleCamera(viewport);
        if (Event.current.type == EventType.Repaint)
        {
            if (isVfx)
            {
                Rect rect = new Rect(0f, 0f, viewport.width, viewport.height);
                if (vfxRect != rect) vfxRepaints = 2;
                vfxRect = rect;
                if (vfxImage != null) GUI.DrawTexture(viewport, vfxImage, ScaleMode.StretchToFill, false);
                else EditorGUI.DrawRect(viewport, background);
            }
            else
            {
                Texture image = stage.Render(viewport, Rotation, pan, zoom, orthographic, background);
                GUI.DrawTexture(viewport, image, ScaleMode.StretchToFill, false);
            }
            DrawAxes(viewport);
        }
        DrawPlayback(width, height - 82f);
        if (isVfx && GUI.changed) vfxRepaints = 2;
    }

    /// <summary>时间轴拖动后保持暂停，便于逐帧查看。</summary>
    private void DrawPlayback(float width, float y)
    {
        int frame = Mathf.RoundToInt(GUI.HorizontalSlider(new Rect(12, y + 4, width - 140, 18), stage.Frame, 0f, stage.TotalFrames));
        if (frame != stage.Frame)
        {
            SetPlaying(false);
            stage.Seek(frame);
        }
        const float fps = ParticlePreviewStage.FrameRate;
        GUI.Label(new Rect(width - 122, y, 112, 18), $"{stage.Frame / fps:0.00} / {stage.TotalFrames / fps:0.00} 秒", kindStyle);
        if (GUI.Button(new Rect(10, y + 24, 54, 22), playing ? "暂停" : "播放")) SetPlaying(!playing);
        if (GUI.Button(new Rect(68, y + 24, 48, 22), "重播")) Replay();
        if (GUI.Button(new Rect(120, y + 24, 54, 22), "单帧"))
        {
            SetPlaying(false);
            stage.Advance(1, true);
        }
        speed = EditorGUI.Popup(new Rect(182, y + 26, 60, 20), speed, SpeedLabels);
        repeat = GUI.Toggle(new Rect(252, y + 25, 50, 20), repeat, "循环");
        if (Current.Kind == "VFX")
        {
            GUI.Label(new Rect(308, y + 25, width - 407, 20),
                new GUIContent("图形试播", "使用默认或示例输入。依赖场景数据或特定渲染通道的图可能没有画面，可点击“打开图”检查。"),
                EditorStyles.miniLabel);
        }
        else
        {
            bool moving = GUI.Toggle(new Rect(308, y + 25, 82, 20), stage.Moving, "移动演示");
            if (moving != stage.Moving)
            {
                stage.SetMoving(moving);
                ResetView();
                SetPlaying(true);
            }
        }
        GUI.Label(new Rect(width - 100, y + 25, 90, 20), $"{stage.ParticleCount} 粒子", kindStyle);
        string hint = Current.Kind == "VFX" ? "部分图依赖场景输入或渲染通道，可打开图检查" : "左键旋转 · 右键平移 · 滚轮缩放 · ↑↓ 切换 · 空格播放";
        GUI.Label(new Rect(10, y + 54, width - 20, 19), $"{hint}     {stage.Mode}", EditorStyles.miniLabel);
    }

    /// <summary>开始或暂停播放，清除之前积累的时间。</summary>
    private void SetPlaying(bool value)
    {
        if (value && stage.Frame == stage.TotalFrames) stage.Restart();
        playing = value;
        vfxRepaints = 2;
        pendingFrames = 0;
        lastUpdate = EditorApplication.timeSinceStartup;
    }

    /// <summary>保留视角并从头播放。</summary>
    private void Replay()
    {
        stage.Restart();
        SetPlaying(true);
    }
    #endregion

    #region 视角与快捷键
    /// <summary>显示相机坐标中的三条世界轴，便于观察始终面向相机的粒子。</summary>
    private void DrawAxes(Rect viewport)
    {
        if (viewport.width < 116f || viewport.height < 116f) return;
        var center = new Vector3(viewport.xMax - 43f, viewport.yMin + 43f, 0f);
        Quaternion inverse = Quaternion.Inverse(Rotation);
        DrawAxis(center, inverse * Vector3.right, new Color(1f, 0.38f, 0.34f), "X");
        DrawAxis(center, inverse * Vector3.up, new Color(0.5f, 0.87f, 0.3f), "Y");
        DrawAxis(center, inverse * Vector3.forward, new Color(0.34f, 0.65f, 1f), "Z");
    }

    /// <summary>沿屏幕投影绘制轴线，朝向观察者的轴仅显示端点。</summary>
    private static void DrawAxis(Vector3 center, Vector3 axis, Color color, string label)
    {
        var direction = new Vector3(axis.x, -axis.y, 0f);
        Vector3 end = center + direction * 21f;
        using (new Handles.DrawingScope(color)) Handles.DrawLine(center, end, 2f);
        EditorGUI.DrawRect(new Rect(end.x - 2f, end.y - 2f, 4f, 4f), color);
        if (direction.sqrMagnitude < 0.15f) return;
        Vector3 text = end + direction.normalized * 10f;
        GUI.Label(new Rect(text.x - 7f, text.y - 8f, 16f, 16f), label, EditorStyles.whiteMiniLabel);
    }

    /// <summary>像素粒子正视 XY 平面，其余效果默认使用斜上方透视视角。</summary>
    private void ResetView()
    {
        orthographic = Current.Kind == "PixelFX";
        angles = stage.DefaultAngles;
        zoom = 1f;
        pan = Vector3.zero;
        vfxRepaints = 2;
    }

    /// <summary>在视口捕获拖动，按当前视野将鼠标位移映射到相机平面。</summary>
    private void HandleCamera(Rect rect)
    {
        Event e = Event.current;
        int id = GUIUtility.GetControlID(FocusType.Passive);
        if (e.type == EventType.ScrollWheel && rect.Contains(e.mousePosition))
            zoom = Mathf.Clamp(zoom * Mathf.Exp(e.delta.y * 0.07f), 0.02f, 50f);
        else if (e.type == EventType.MouseDown && rect.Contains(e.mousePosition))
        {
            GUI.FocusControl(null);
            GUIUtility.hotControl = id;
        }
        else if (e.type == EventType.MouseDrag && GUIUtility.hotControl == id)
        {
            if (e.button == 0)
            {
                angles.y += e.delta.x * 0.5f;
                angles.x = Mathf.Clamp(angles.x - e.delta.y * 0.5f, -90f, 90f);
            }
            else
            {
                float scale = 2f * zoom * stage.HalfHeight(rect.width / rect.height) / rect.height;
                pan += Rotation * new Vector3(-e.delta.x, e.delta.y, 0f) * scale;
            }
        }
        else if (e.type == EventType.MouseUp && GUIUtility.hotControl == id) GUIUtility.hotControl = 0;
        else return;
        vfxRepaints = 2;
        e.Use();
        Repaint();
    }

    /// <summary>选中搜索框时仍可上下切换粒子，输入文本时不拦截空格或字母。</summary>
    private void HandleKeys()
    {
        Event e = Event.current;
        if (e.type != EventType.KeyDown || e.alt || e.control || e.command || GUIUtility.hotControl != 0) return;
        if (Current != null && (e.keyCode == KeyCode.UpArrow || e.keyCode == KeyCode.DownArrow))
            Select(Mathf.Clamp(selected + (e.keyCode == KeyCode.UpArrow ? -1 : 1), 0, results.Count - 1));
        else if (EditorGUIUtility.editingTextField || stage == null) return;
        else if (e.keyCode == KeyCode.Space) SetPlaying(!playing);
        else if (e.keyCode == KeyCode.F) ResetView();
        else return;
        e.Use();
        Repaint();
    }
    #endregion
}
