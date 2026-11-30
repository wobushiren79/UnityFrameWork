using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 预制照片的背景类型
/// </summary>
public enum PrefabPhotoBackgroundMode
{
    /// <summary>透明背景</summary>
    Transparent = 0,
    /// <summary>纯色背景</summary>
    SolidColor = 1,
    /// <summary>线性渐变背景</summary>
    LinearGradient = 2
}

/// <summary>
/// 预制照片的相机偏移方式
/// </summary>
public enum PrefabPhotoCameraOffsetMode
{
    /// <summary>相机原地看向偏移后的观察目标</summary>
    LookAtTarget = 0,
    /// <summary>相机与观察目标一起平移</summary>
    TranslateCamera = 1
}

/// <summary>
/// 预制照片工具的项目共享配置
/// </summary>
[Serializable]
public class PrefabPhotoSettings
{
    #region 配置字段

    /// <summary>配置版本</summary>
    public int version = 1;
    /// <summary>Prefab 资源 GUID</summary>
    public string prefabGuid = string.Empty;
    /// <summary>Prefab 资源路径，用于 GUID 失效时回退</summary>
    public string prefabAssetPath = string.Empty;
    /// <summary>导出目录，项目内路径保持相对项目根目录</summary>
    public string exportDirectory = "Assets/Out/PrefabPhotos";
    /// <summary>导出 PNG 文件名</summary>
    public string exportFileName = "PrefabPhoto.png";
    /// <summary>输出宽度</summary>
    public int outputWidth = 1024;
    /// <summary>输出高度</summary>
    public int outputHeight = 1024;
    /// <summary>相机俯仰、偏航和滚转角</summary>
    public Vector3 cameraAngles = new Vector3(20f, 30f, 0f);
    /// <summary>透视相机垂直 FOV</summary>
    public float fieldOfView = 30f;
    /// <summary>自动取景缩放倍率，越小越靠近</summary>
    public float frameMargin = 1.2f;
    /// <summary>观察目标偏移时相机采用的行为</summary>
    public PrefabPhotoCameraOffsetMode cameraOffsetMode = PrefabPhotoCameraOffsetMode.LookAtTarget;
    /// <summary>相对包围盒中心的观察目标偏移</summary>
    public Vector3 targetOffset = Vector3.zero;
    /// <summary>方向光颜色</summary>
    public Color lightColor = Color.white;
    /// <summary>方向光强度</summary>
    public float lightIntensity = 1f;
    /// <summary>方向光旋转</summary>
    public Vector3 lightAngles = new Vector3(50f, -30f, 0f);
    /// <summary>是否投射阴影</summary>
    public bool shadowsEnabled = true;
    /// <summary>阴影强度</summary>
    public float shadowStrength = 0.5f;
    /// <summary>环境光颜色</summary>
    public Color ambientColor = new Color(0.45f, 0.45f, 0.45f, 1f);
    /// <summary>环境光强度</summary>
    public float ambientIntensity = 1f;
    /// <summary>背景类型</summary>
    public PrefabPhotoBackgroundMode backgroundMode = PrefabPhotoBackgroundMode.Transparent;
    /// <summary>纯色背景颜色</summary>
    public Color solidBackgroundColor = new Color(0.12f, 0.12f, 0.12f, 1f);
    /// <summary>渐变起点颜色</summary>
    public Color gradientColorA = new Color(0.1f, 0.12f, 0.18f, 1f);
    /// <summary>渐变终点颜色</summary>
    public Color gradientColorB = new Color(0.55f, 0.6f, 0.7f, 1f);
    /// <summary>渐变方向角度</summary>
    public float gradientAngle;

    #endregion

    #region 路径属性

    /// <summary>配置文件相对项目根目录的路径</summary>
    public const string ConfigRelativePath = "ProjectSettings/PrefabPhotoSettings.json";
    /// <summary>允许的最大单边输出像素</summary>
    public const int MaxOutputSize = 8192;

    /// <summary>动态取得当前项目根目录</summary>
    public static string ProjectRoot => Path.GetFullPath(Path.GetDirectoryName(Application.dataPath) ?? string.Empty);

    /// <summary>动态取得配置文件完整路径</summary>
    public static string ConfigFilePath => Path.Combine(ProjectRoot, ConfigRelativePath);

    #endregion

    #region 配置读写

    /// <summary>
    /// 从项目内 JSON 加载配置，文件缺失时创建默认配置
    /// </summary>
    /// <param name="error">读取或创建失败原因</param>
    /// <returns>完成数值校正的配置</returns>
    public static PrefabPhotoSettings Load(out string error)
    {
        PrefabPhotoSettings settings = new PrefabPhotoSettings();
        error = string.Empty;
        try
        {
            if (File.Exists(ConfigFilePath))
            {
                JsonUtility.FromJsonOverwrite(File.ReadAllText(ConfigFilePath, Encoding.UTF8), settings);
            }
            else if (!settings.TrySave(out error))
            {
                return settings;
            }
            settings.Normalize();
        }
        catch (Exception ex)
        {
            error = $"读取拍摄配置失败，将使用默认值：{ex.Message}";
        }
        return settings;
    }

    /// <summary>
    /// 将配置写入项目内 JSON
    /// </summary>
    /// <param name="error">写入失败原因</param>
    /// <returns>是否写入成功</returns>
    public bool TrySave(out string error)
    {
        error = string.Empty;
        try
        {
            Normalize();
            string directory = Path.GetDirectoryName(ConfigFilePath);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            File.WriteAllText(ConfigFilePath, JsonUtility.ToJson(this, true), new UTF8Encoding(false));
            return true;
        }
        catch (Exception ex)
        {
            error = $"保存拍摄配置失败：{ex.Message}";
            return false;
        }
    }

    /// <summary>
    /// 校正配置数值并保证背景颜色不透明
    /// </summary>
    public void Normalize()
    {
        outputWidth = Mathf.Clamp(outputWidth, 1, MaxOutputSize);
        outputHeight = Mathf.Clamp(outputHeight, 1, MaxOutputSize);
        fieldOfView = Mathf.Clamp(fieldOfView, 1f, 120f);
        frameMargin = Mathf.Clamp(frameMargin, 0.05f, 5f);
        cameraAngles.x = Mathf.Clamp(cameraAngles.x, -90f, 90f);
        cameraAngles.y = Mathf.Repeat(cameraAngles.y, 360f);
        cameraAngles.z = Mathf.Clamp(cameraAngles.z, -180f, 180f);
        lightIntensity = Mathf.Clamp(lightIntensity, 0f, 8f);
        ambientIntensity = Mathf.Clamp(ambientIntensity, 0f, 8f);
        shadowStrength = Mathf.Clamp01(shadowStrength);
        gradientAngle = Mathf.Repeat(gradientAngle, 360f);
        if (!Enum.IsDefined(typeof(PrefabPhotoBackgroundMode), backgroundMode)) backgroundMode = PrefabPhotoBackgroundMode.Transparent;
        if (!Enum.IsDefined(typeof(PrefabPhotoCameraOffsetMode), cameraOffsetMode)) cameraOffsetMode = PrefabPhotoCameraOffsetMode.LookAtTarget;
        lightColor.a = 1f;
        ambientColor.a = 1f;
        solidBackgroundColor.a = 1f;
        gradientColorA.a = 1f;
        gradientColorB.a = 1f;
        if (string.IsNullOrWhiteSpace(exportDirectory)) exportDirectory = "Assets/Out/PrefabPhotos";
        if (string.IsNullOrWhiteSpace(exportFileName)) exportFileName = "PrefabPhoto.png";
    }

    #endregion

    #region Prefab 恢复

    /// <summary>
    /// 记录当前选中的 Prefab 资产
    /// </summary>
    /// <param name="prefab">Prefab 资产或 null</param>
    public void SetPrefab(GameObject prefab)
    {
        prefabGuid = string.Empty;
        prefabAssetPath = string.Empty;
        if (prefab == null) return;
        prefabAssetPath = AssetDatabase.GetAssetPath(prefab);
        prefabGuid = AssetDatabase.AssetPathToGUID(prefabAssetPath);
    }

    /// <summary>
    /// 优先按 GUID、失败时按资源路径恢复 Prefab
    /// </summary>
    /// <returns>恢复成功的 Prefab 或 null</returns>
    public GameObject ResolvePrefab()
    {
        if (!string.IsNullOrEmpty(prefabGuid))
        {
            string pathFromGuid = AssetDatabase.GUIDToAssetPath(prefabGuid);
            GameObject prefab = LoadPrefab(pathFromGuid);
            if (prefab != null)
            {
                prefabAssetPath = pathFromGuid;
                return prefab;
            }
        }
        GameObject fallback = LoadPrefab(prefabAssetPath);
        if (fallback != null) prefabGuid = AssetDatabase.AssetPathToGUID(prefabAssetPath);
        return fallback;
    }

    /// <summary>
    /// 从指定路径加载 Prefab 主资产
    /// </summary>
    /// <param name="path">项目资源路径</param>
    /// <returns>Prefab 或 null</returns>
    private static GameObject LoadPrefab(string path)
    {
        if (string.IsNullOrEmpty(path) || !path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)) return null;
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    #endregion

    #region 导出路径

    /// <summary>
    /// 将用户选择的目录转换为可共享的存储路径
    /// </summary>
    /// <param name="path">相对或绝对目录</param>
    public void SetExportDirectory(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return;
        string absolutePath = GetAbsolutePath(path);
        string relativePath = Path.GetRelativePath(ProjectRoot, absolutePath).Replace('\\', '/');
        bool insideProject = relativePath != ".." && !relativePath.StartsWith("../", StringComparison.Ordinal) && !Path.IsPathRooted(relativePath);
        exportDirectory = insideProject ? relativePath : absolutePath;
    }

    /// <summary>
    /// 取得当前导出目录的绝对路径
    /// </summary>
    /// <returns>规范化绝对目录</returns>
    public string GetExportDirectoryAbsolute()
    {
        return GetAbsolutePath(exportDirectory);
    }

    /// <summary>
    /// 将存储路径解析为绝对路径并统一分隔符
    /// </summary>
    /// <param name="path">相对或绝对路径</param>
    /// <returns>规范化绝对路径</returns>
    public static string GetAbsolutePath(string path)
    {
        string fullPath = Path.IsPathRooted(path) ? Path.GetFullPath(path) : Path.GetFullPath(Path.Combine(ProjectRoot, path));
        return fullPath.Replace('\\', '/');
    }

    #endregion
}
