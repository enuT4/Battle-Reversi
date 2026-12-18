using UnityEngine;
public static class DebugBootstrap
{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        // Resources/DebugBootstrap.prefab 로드
        var prefab = Resources.Load<GameObject>("DebugBootstrap");
        if (prefab == null)
        {
            Debug.LogWarning("[DebugBootstrap] Resources/DebugBootstrap 프리팹이 없습니다.");
            return;
        }

        var instance = Object.Instantiate(prefab);
        instance.name = "[DebugBootstrap]";
        Object.DontDestroyOnLoad(instance);
    }
#endif
}   