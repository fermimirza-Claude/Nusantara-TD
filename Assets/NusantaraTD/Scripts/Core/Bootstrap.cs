using UnityEngine;

namespace NusantaraTD
{
    /// <summary>
    /// Membuat game secara otomatis ketika scene apa pun dijalankan (Play).
    /// Tidak perlu menaruh apa pun di scene. Untuk mematikan auto-boot di scene tertentu,
    /// buat GameObject kosong bernama "NoNusantaraTD" di scene tersebut.
    /// </summary>
    public static class Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (GameObject.Find("NoNusantaraTD") != null) return;
            if (Game.I != null) return;
            var go = new GameObject("NusantaraTD");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<Game>();
        }
    }
}
