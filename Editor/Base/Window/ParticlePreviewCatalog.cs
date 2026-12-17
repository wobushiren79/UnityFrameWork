using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;

/// <summary>框架粒子资源目录。只索引路径和名称，选中后再由预览窗口加载资源。</summary>
internal sealed class ParticlePreviewCatalog
{
    #region 资源条目
    /// <summary>用于列表显示、筛选和定位的粒子信息。</summary>
    public sealed class Entry
    {
        public readonly string Path;
        public readonly string Name;
        public readonly string DisplayName;
        public readonly string Category;
        public readonly string Kind;
        private readonly string searchText;

        /// <summary>以资源目录确定分类，额外保留索引中的中文分类用于搜索。</summary>
        internal Entry(string path, string category, string label, string indexCategory)
        {
            Path = path;
            Name = System.IO.Path.GetFileNameWithoutExtension(path);
            Category = category;
            Kind = path.EndsWith(".vfx", StringComparison.OrdinalIgnoreCase) ? "VFX"
                : Name.EndsWith("_PixelFX", StringComparison.OrdinalIgnoreCase) ? "PixelFX" : "常规";
            string prefix = Kind == "VFX" ? "VFX_" : "Effect_";
            DisplayName = !string.IsNullOrWhiteSpace(label) ? label
                : Name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? Name.Substring(prefix.Length) : Name;
            searchText = $"{DisplayName} {Category} {indexCategory} {Kind} {path.Substring(EffectRoot.Length)}";
        }

        /// <summary>忽略大小写，名称、目录和分类合起来需包含所有以空白分隔的关键词。</summary>
        public bool Matches(string query)
        {
            if (string.IsNullOrWhiteSpace(query))
                return true;

            foreach (string word in query.Replace('\\', '/').Split((char[])null, StringSplitOptions.RemoveEmptyEntries))
            {
                if (searchText.IndexOf(word, StringComparison.OrdinalIgnoreCase) < 0)
                    return false;
            }
            return true;
        }
    }
    #endregion

    #region 目录与分类
    private const string EffectRoot = "Assets/FrameWork/Prefabs/Effect/";
    private static readonly string ParticleRoot = $"{EffectRoot}ParticleSystem";
    private static readonly string VfxRoot = $"{EffectRoot}VFX";
    private const string AllCategories = "全部分类";

    private static readonly Dictionary<string, string> CategoryNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["Arcane"] = "奥术", ["Blood"] = "血液", ["Bubbles"] = "气泡", ["Buff"] = "增益",
        ["Burst"] = "爆炸", ["Critters"] = "小生物", ["Dust"] = "尘土", ["Fire"] = "火焰",
        ["Firework"] = "烟花", ["Fog"] = "雾气", ["Holy"] = "神圣", ["Ice"] = "冰霜",
        ["Lightning"] = "雷电", ["Money"] = "金钱", ["Moves"] = "招式", ["Nature"] = "自然",
        ["Pickup"] = "拾取", ["Portal"] = "传送门", ["SciFi"] = "科幻", ["Shadow"] = "暗影",
        ["Shield"] = "护盾", ["Show"] = "展示", ["Smoke"] = "烟雾", ["Sparkle"] = "闪光",
        ["Spawn"] = "出生与死亡", ["Status"] = "状态", ["Trail"] = "拖尾", ["Transitions"] = "转场",
        ["UI"] = "界面", ["Water"] = "水流", ["Weather"] = "天气",
        ["Combat/Bullet"] = "战斗 · 弹道", ["Combat/BulletDecal"] = "战斗 · 弹痕",
        ["Combat/Dead"] = "战斗 · 死亡", ["Combat/Fall"] = "战斗 · 落击",
        ["Combat/Hit"] = "战斗 · 命中", ["Combat/Slash"] = "战斗 · 近战"
    };

    /// <summary>按目录和文件名自然排序的资源列表。</summary>
    public List<Entry> Entries { get; } = new List<Entry>();

    /// <summary>只列出实际存在的分类，首项始终用于取消分类筛选。</summary>
    public string[] Categories { get; private set; } = new[] { AllCategories };
    #endregion

    #region 资源扫描
    /// <summary>递归扫描框架粒子预制体和 VFX Graph，按实际资源重建分类选项。</summary>
    public void Refresh()
    {
        Entries.Clear();
        var index = ReadIndex();
        foreach (string path in FindPaths(ParticleRoot, "t:Prefab", ".prefab"))
        {
            string folder = Path.GetDirectoryName(path).Replace('\\', '/').Substring(ParticleRoot.Length).TrimStart('/');
            if (!CategoryNames.TryGetValue(folder, out string category))
                category = folder.Length == 0 ? "未分类" : folder.Replace("/", " · ");
            index.TryGetValue(path, out var info);
            Entries.Add(new Entry(path, category, info.label, info.category));
        }
        foreach (string path in FindPaths(VfxRoot, string.Empty, ".vfx"))
            Entries.Add(new Entry(path, "VFX", null, null));

        Entries.Sort((a, b) =>
        {
            int result = EditorUtility.NaturalCompare(a.Path, b.Path);
            return result != 0 ? result : string.CompareOrdinal(a.Path, b.Path);
        });
        Categories = Entries.Select(entry => entry.Category).Distinct().Prepend(AllCategories).ToArray();
    }

    /// <summary>按导入后的路径和扩展名选取资源，允许共享框架缺少某个目录。</summary>
    private static IEnumerable<string> FindPaths(string root, string filter, string extension)
    {
        if (!AssetDatabase.IsValidFolder(root))
            yield break;

        foreach (string guid in AssetDatabase.FindAssets(filter, new[] { root }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
                yield return path;
        }
    }

    /// <summary>从可选的 PixelFX 索引表提取中文名和三级标题。无法读取时仍按文件名浏览。</summary>
    private static Dictionary<string, (string label, string category)> ReadIndex()
    {
        var index = new Dictionary<string, (string, string)>(StringComparer.OrdinalIgnoreCase);
        string file = $"{ParticleRoot}/README.md";
        if (!File.Exists(file))
            return index;

        try
        {
            string category = string.Empty;
            foreach (string line in File.ReadLines(file))
            {
                if (line.StartsWith("### ", StringComparison.Ordinal))
                    category = line.Substring(4).Trim();

                Match row = Regex.Match(line, @"^\|\s*([^|]+?)\s*\|.*\]\(\./([^)]+\.prefab)\)");
                if (row.Success)
                    index[$"{ParticleRoot}/{row.Groups[2].Value}"] = (row.Groups[1].Value, category);
            }
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            UnityEngine.Debug.LogWarning($"粒子预览无法读取中文索引，将使用文件名。{error.Message}");
        }
        return index;
    }
    #endregion
}
