using System.Collections.Generic;
using UnityEngine;

namespace NusantaraTD
{
    /// <summary>Aset runtime unik milik satu level; jangan masukkan material/mesh cache bersama.</summary>
    public sealed class LevelResources : MonoBehaviour
    {
        readonly List<Object> owned = new List<Object>();

        public T Own<T>(T asset) where T : Object
        {
            if (asset != null) owned.Add(asset);
            return asset;
        }

        void OnDestroy()
        {
            foreach (var asset in owned)
                if (asset != null) Destroy(asset);
            owned.Clear();
        }
    }
}
