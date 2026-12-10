using UnityEngine;

namespace RailShooter.Level
{
    /// <summary>
    /// Mur amb un forat per on cal passar. El forat es configura des del <see cref="LevelDirector"/>.
    /// Les quatre peces (fills) es col·loquen al voltant del forat i cobreixen tota l'àrea de joc.
    /// </summary>
    public class Gate : MonoBehaviour
    {
        [SerializeField] private Transform left, right, top, bottom;
        [SerializeField] private float halfWidth = 14f;
        [SerializeField] private float height = 16f;
        [SerializeField] private float thickness = 1.5f;

        /// <param name="hole">Centre del forat (x, y) en coordenades de món.</param>
        /// <param name="size">Mida del forat.</param>
        public void Configure(Vector2 hole, Vector2 size)
        {
            float l = hole.x - size.x * 0.5f, r = hole.x + size.x * 0.5f;
            float b = hole.y - size.y * 0.5f, t = hole.y + size.y * 0.5f;

            Place(left, -halfWidth, l, 0f, height);
            Place(right, r, halfWidth, 0f, height);
            Place(bottom, l, r, 0f, b);
            Place(top, l, r, t, height);
        }

        private void Place(Transform piece, float x0, float x1, float y0, float y1)
        {
            piece.localPosition = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, 0f);
            piece.localScale = new Vector3(Mathf.Max(0.01f, x1 - x0), Mathf.Max(0.01f, y1 - y0), thickness);
        }
    }
}
