using System.Collections.Generic;
using UnityEngine;

namespace SpaceDorr.Combat
{
    /// <summary>
    /// Container root terpusat untuk semua objek VFX dan proyektil yang di-pool
    /// agar Hierarchy scene tetap bersih dan rapi.
    /// </summary>
    public static class CombatVfxPoolRoot
    {
        private const string k_RootName = "--- VFX_POOL ---";
        private static Transform s_poolRoot;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticRoot()
        {
            s_poolRoot = null;
        }

        /// <summary>
        /// Mengembalikan Transform parent "--- VFX_POOL ---" di scene aktif.
        /// </summary>
        public static Transform GetParent()
        {
            if (s_poolRoot == null)
            {
                GameObject existing = GameObject.Find(k_RootName);
                if (existing != null)
                {
                    s_poolRoot = existing.transform;
                }
                else
                {
                    GameObject rootObj = new GameObject(k_RootName);
                    s_poolRoot = rootObj.transform;
                }
            }

            return s_poolRoot;
        }

        /// <summary>
        /// Mengambil instance yang masih valid dari pool (melewati referensi yang sudah dihancurkan scene).
        /// </summary>
        public static T PopValid<T>(Stack<T> pool) where T : Component
        {
            while (pool.Count > 0)
            {
                T candidate = pool.Pop();
                if (candidate != null)
                {
                    return candidate;
                }
            }

            return null;
        }

        /// <summary>
        /// Mengembalikan instance ke pool, atau menghancurkannya jika kapasitas maksimal terlampaui.
        /// </summary>
        public static void ReturnOrDestroy<T>(Stack<T> pool, T instance, int maxPoolSize) where T : Component
        {
            if (instance == null) return;

            if (pool.Count >= maxPoolSize)
            {
                Object.Destroy(instance.gameObject);
                return;
            }

            instance.gameObject.SetActive(false);
            pool.Push(instance);
        }
    }
}
