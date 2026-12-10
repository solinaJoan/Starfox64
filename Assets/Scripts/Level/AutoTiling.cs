using UnityEngine;

namespace RailShooter.Level
{
    /// <summary>
    /// Fa que la textura d'un cub escalat es repeteixi segons la seva mida en lloc d'estirar-se.
    /// Pensat per als obstacles i les parets, que es creen escalant cubs (les peces de Gate canvien
    /// de mida a cada partida). Es calcula a Start, quan LevelDirector ja n'ha fixat la mida.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public class AutoTiling : MonoBehaviour
    {
        public enum Mode
        {
            [Tooltip("Una repetició cada 'tileSize' unitats del món")]
            WorldUnits,
            [Tooltip("La textura ocupa el costat curt i es repeteix al llarg del costat llarg (franges de perill)")]
            ShortSide,
        }

        [SerializeField] private Mode mode = Mode.WorldUnits;
        [SerializeField] private float tileSize = 4f;

        private static readonly int BaseMapST = Shader.PropertyToID("_BaseMap_ST");

        private void Start()
        {
            // La cara gran dels cubs (la que veu el jugador) és la XY
            Vector3 s = transform.lossyScale;
            float u = Mathf.Abs(s.x), v = Mathf.Abs(s.y);
            float tile = mode == Mode.ShortSide ? Mathf.Min(u, v) : tileSize;
            if (tile < 0.001f)
                return;

            var r = GetComponent<Renderer>();
            var block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            block.SetVector(BaseMapST, new Vector4(u / tile, v / tile, 0f, 0f));
            r.SetPropertyBlock(block);
        }
    }
}
