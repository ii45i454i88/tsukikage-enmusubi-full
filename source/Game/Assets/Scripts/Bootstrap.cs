using UnityEngine;

namespace Tsukikage
{
    /// <summary>运行时引导：不依赖场景内容，任何场景启动都会创建游戏。</summary>
    public static class Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Init()
        {
            if (Object.FindObjectOfType<GameApp>() != null) return;
            var go = new GameObject("GameApp");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<GameApp>();
        }
    }
}
