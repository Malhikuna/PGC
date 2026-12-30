using UnityEngine;

namespace SpaceDorr.Combat
{
    /// <summary>
    /// Kontrak generik untuk entitas yang dapat menerima damage tembakan FPS maupun proyektil.
    /// </summary>
    public interface IDamageable
    {
        /// <summary>True selama entitas masih hidup dan dapat menerima damage.</summary>
        bool IsAlive { get; }

        /// <summary>Menerapkan damage pada titik tumbukan tertentu.</summary>
        void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitNormal, Transform attacker = null);
    }
}
