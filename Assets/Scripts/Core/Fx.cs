using UnityEngine;

namespace RailShooter.Core
{
    /// <summary>Instancia efectes visuals (prefabs de partícules que s'autodestrueixen).</summary>
    public static class Fx
    {
        public static void Spawn(GameObject prefab, Vector3 position, float scale = 1f)
        {
            if (prefab == null)
                return;
            GameObject fx = Object.Instantiate(prefab, position, Quaternion.identity);
            if (!Mathf.Approximately(scale, 1f))
                fx.transform.localScale *= scale;
        }
    }
}
