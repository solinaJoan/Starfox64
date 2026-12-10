using UnityEngine;

namespace RailShooter.Level
{
    /// <summary>
    /// Terra "infinit": el pla segueix el raïl i desplaça la textura en sentit contrari,
    /// de manera que sembla quiet. Així el nivell no s'acaba mai, encara que el boss trigui.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public class GroundScroller : MonoBehaviour
    {
        private static readonly int BaseMapSt = Shader.PropertyToID("_BaseMap_ST");

        [Tooltip("Metres de món que ocupa una repetició de la textura")]
        [SerializeField] private float tileSize = 20f;

        private Renderer rend;
        private MaterialPropertyBlock block;
        private Vector2 tiling;

        private void Awake()
        {
            rend = GetComponent<Renderer>();
            block = new MaterialPropertyBlock();
            Vector3 size = rend.bounds.size;
            tiling = new Vector2(size.x / tileSize, size.z / tileSize);
        }

        private void LateUpdate()
        {
            RailController rail = RailController.Instance;
            if (rail == null)
                return;

            Vector3 p = transform.position;
            transform.position = new Vector3(p.x, p.y, rail.Z + 300f);
            // La V del pla de Unity creix cap a -Z, per això el desplaçament és negatiu
            float offset = -transform.position.z / tileSize;
            block.SetVector(BaseMapSt, new Vector4(tiling.x, tiling.y, 0f, offset - Mathf.Floor(offset)));
            rend.SetPropertyBlock(block);
        }
    }
}
