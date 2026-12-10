using UnityEngine;

namespace RailShooter.Combat
{
    /// <summary>Qualsevol cosa que pot rebre mal d'un projectil o d'una explosió.</summary>
    public interface IDamageable
    {
        Team Team { get; }
        bool IsAlive { get; }
        void TakeDamage(int amount, Vector3 hitPoint);
    }
}
