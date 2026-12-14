using UnityEditor;
using UnityEngine;

public class BaseSingletonMonoBehaviour<T> : BaseMonoBehaviour where T : BaseMonoBehaviour
{
    #region 单例实例
    private static volatile T instance;
    protected static object syncRoot = new Object();

    /// <summary>
    /// 静态构造：为每个闭合泛型注册一次域重载前的编辑态临时实例清理
    /// </summary>
    static BaseSingletonMonoBehaviour()
    {
#if UNITY_EDITOR
        AssemblyReloadEvents.beforeAssemblyReload += CleanupEditorInstance;
#endif
    }

    /// <summary>
    /// 单例实例；找不到时自动创建，Play 下 DontDestroyOnLoad，编辑态下创建的是 HideAndDontSave 临时对象（不显示在 Hierarchy、不随场景保存），避免编辑器读取配置/文本时污染场景
    /// </summary>
    public static T Instance
    {
        get
        {
            if (instance == null)
            {
                lock (syncRoot)
                {
                    if (instance == null)
                    {
                        //T[] instances = FindObjectsOfType<T>();
                        T[] instances = FindObjectsByType<T>(FindObjectsSortMode.None);
                        if (!instances.IsNull())
                        {
                            for (var i = 0; i < instances.Length; i++)
                            {
                                GameObject objItem = instances[i].gameObject;
                                if (i == 0)
                                {
                                    instance = instances[i];
                                    if (Application.isPlaying)
                                        DontDestroyOnLoad(objItem);
                                }
                                else
                                {
                                    Destroy(objItem);
                                }
                            }
                        }
                        else
                        {
                            GameObject objInstance = new GameObject();
                            objInstance.name = typeof(T).Name;
#if UNITY_EDITOR
                            //编辑态仅作数据读取载体：隐藏且不随场景保存，域重载前由 CleanupEditorInstance 清理
                            if (!Application.isPlaying)
                                objInstance.hideFlags = HideFlags.HideAndDontSave;
#endif
                            instance = objInstance.AddComponent<T>();
                            if (Application.isPlaying)
                                DontDestroyOnLoad(objInstance);
                        }
                    }
                }
            }
            return instance;
        }
    }
    #endregion

#if UNITY_EDITOR
    #region 编辑态防污染
    /// <summary>
    /// 域重载前销毁编辑态自动创建的隐藏实例，避免 HideAndDontSave 对象在编辑器会话内累积；Play 中的运行时单例不处理
    /// </summary>
    private static void CleanupEditorInstance()
    {
        if (Application.isPlaying || instance == null)
            return;
        if ((instance.gameObject.hideFlags & HideFlags.HideAndDontSave) == 0)
            return;
        DestroyImmediate(instance.gameObject);
        instance = null;
    }
    #endregion
#endif
}
