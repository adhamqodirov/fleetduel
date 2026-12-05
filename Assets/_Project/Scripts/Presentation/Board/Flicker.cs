using UnityEngine;
using UnityEngine.UI;

namespace FleetDuel.Presentation.Board
{
    /// <summary>Cheap animated flame on burning cells: wobbles scale and alpha.</summary>
    public sealed class Flicker : MonoBehaviour
    {
        private Graphic _graphic;
        private float _seed;
        private float _baseAlpha;

        private void Awake()
        {
            _graphic = GetComponent<Graphic>();
            _seed = Random.value * 10f;
            _baseAlpha = _graphic != null ? _graphic.color.a : 1f;
        }

        private void Update()
        {
            float t = Time.time * 7f + _seed;
            float wobble = Mathf.PerlinNoise(t, _seed);
            transform.localScale = Vector3.one * (0.85f + wobble * 0.35f);
            if (_graphic != null)
            {
                Color c = _graphic.color;
                c.a = _baseAlpha * (0.6f + wobble * 0.4f);
                _graphic.color = c;
            }
        }
    }
}
