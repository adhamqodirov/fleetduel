using System;
using System.Collections.Generic;
using FleetDuel.Presentation.UI;
using UnityEngine;
using UnityEngine.UI;

namespace FleetDuel.Presentation.Board
{
    /// <summary>
    /// Pooled UI particles: projectile, splash, explosion, and screen shake. All positions are world-space so
    /// effects can travel between boards.
    /// </summary>
    public sealed class Effects : MonoBehaviour
    {
        private readonly Stack<Image> _pool = new Stack<Image>();
        private RectTransform _layer;
        private RectTransform _shakeTarget;
        private Vector2 _shakeOrigin;
        private Tween _shake;

        public static Effects Create(RectTransform layer, RectTransform shakeTarget)
        {
            var effects = layer.gameObject.AddComponent<Effects>();
            effects._layer = layer;
            effects._shakeTarget = shakeTarget;
            effects._shakeOrigin = shakeTarget.anchoredPosition;
            for (int i = 0; i < 48; i++)
            {
                effects.Release(effects.NewParticle());
            }

            return effects;
        }

        private Image NewParticle()
        {
            Image image = Ui.Image("Particle", _layer, Sprites.SoftCircle, Color.white);
            image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            return image;
        }

        private Image Get(Sprite sprite, Color color, Vector3 world, float size)
        {
            Image image = _pool.Count > 0 ? _pool.Pop() : NewParticle();
            image.sprite = sprite;
            image.type = Image.Type.Simple;
            image.color = color;
            RectTransform r = image.rectTransform;
            r.localScale = Vector3.one;
            r.localRotation = Quaternion.identity;
            r.sizeDelta = new Vector2(size, size);
            r.position = world;
            image.gameObject.SetActive(true);
            image.transform.SetAsLastSibling();
            return image;
        }

        private void Release(Image image)
        {
            if (image == null)
            {
                return;
            }

            image.gameObject.SetActive(false);
            _pool.Push(image);
        }

        /// <summary>Shell flying from <paramref name="from"/> to <paramref name="to"/> along an arc.</summary>
        public void Projectile(Vector3 from, Vector3 to, float size, float duration, Action arrived)
        {
            Image shell = Get(Sprites.Circle, Palette.Sand, from, size);
            Image glow = Get(Sprites.SoftCircle, Palette.Gold.WithAlpha(0.7f), from, size * 2.6f);
            float arc = Vector3.Distance(from, to) * 0.22f;
            float trailTimer = 0f;
            TweenRunner.Run(duration, t =>
            {
                Vector3 position = Vector3.Lerp(from, to, t) + Vector3.right * Mathf.Sin(t * Mathf.PI) * arc * 0.25f;
                float scale = 1f + Mathf.Sin(t * Mathf.PI) * 0.7f;
                shell.rectTransform.position = position;
                shell.rectTransform.localScale = Vector3.one * scale;
                glow.rectTransform.position = position;
                glow.rectTransform.localScale = Vector3.one * scale;

                trailTimer += Time.unscaledDeltaTime;
                if (trailTimer > 0.025f)
                {
                    trailTimer = 0f;
                    Image puff = Get(Sprites.SoftCircle, Palette.White.WithAlpha(0.35f), position, size * 1.3f * scale);
                    TweenRunner.Run(0.3f, p =>
                    {
                        puff.rectTransform.localScale = Vector3.one * (1f - p * 0.7f);
                        puff.color = Palette.White.WithAlpha(0.35f * (1f - p));
                    }, Ease.OutQuad, () => Release(puff), this);
                }
            }, Ease.InOutSine, () =>
            {
                Release(shell);
                Release(glow);
                arrived?.Invoke();
            }, this);
        }

        public void Splash(Vector3 world, float cell)
        {
            for (int ring = 0; ring < 2; ring++)
            {
                Image image = Get(Sprites.Ring, Palette.Miss, world, cell * 0.4f);
                float delay = ring * 0.1f;
                image.color = Palette.Miss.WithAlpha(0f);
                TweenRunner.Run(0.5f, t =>
                {
                    image.rectTransform.localScale = Vector3.one * (1f + t * 2.2f);
                    image.color = Palette.Miss.WithAlpha(0.9f * (1f - t));
                }, Ease.OutCubic, () => Release(image), this, delay);
            }

            Burst(world, cell, 8, Palette.Miss, cell * 0.16f, cell * 0.9f, 0.45f, gravity: true);
        }

        public void Explosion(Vector3 world, float cell, bool big)
        {
            Image flash = Get(Sprites.SoftCircle, Palette.White, world, cell * (big ? 2.2f : 1.6f));
            TweenRunner.Run(0.3f, t =>
            {
                flash.rectTransform.localScale = Vector3.one * (0.5f + t * 1.2f);
                flash.color = Color.Lerp(Palette.White, Palette.Fire, t).WithAlpha(1f - t);
            }, Ease.OutQuad, () => Release(flash), this);

            Burst(world, cell, big ? 22 : 12, Palette.Fire, cell * 0.28f, cell * (big ? 2.2f : 1.4f), big ? 0.7f : 0.5f, gravity: false);
            Burst(world, cell, big ? 12 : 6, Palette.Hit, cell * 0.22f, cell * (big ? 1.8f : 1.1f), 0.55f, gravity: false);
            Burst(world, cell, big ? 10 : 4, Palette.Gold, cell * 0.14f, cell * 1.6f, 0.4f, gravity: false);
            if (big)
            {
                Burst(world, cell, 10, new Color(0.25f, 0.27f, 0.3f, 0.7f), cell * 0.5f, cell * 1.2f, 1.1f, gravity: false, rise: true);
            }
        }

        /// <summary>Gold sparkles rising across the screen, for the victory screen.</summary>
        public void Confetti(int count)
        {
            Rect area = _layer.rect;
            Color[] colors = { Palette.Gold, Palette.Teal, Palette.Sand, Palette.Hit };
            for (int i = 0; i < count; i++)
            {
                Vector3 start = _layer.TransformPoint(new Vector3(UnityEngine.Random.Range(area.xMin, area.xMax), area.yMin - 40f, 0f));
                Vector3 end = start + _layer.TransformVector(new Vector3(UnityEngine.Random.Range(-160f, 160f), area.height * UnityEngine.Random.Range(0.5f, 1.05f), 0f));
                Color color = colors[i % colors.Length];
                Image piece = Get(Sprites.Rounded, color, start, UnityEngine.Random.Range(16f, 30f));
                piece.type = Image.Type.Simple;
                float spin = UnityEngine.Random.Range(-540f, 540f);
                TweenRunner.Run(UnityEngine.Random.Range(1.6f, 2.6f), t =>
                {
                    piece.rectTransform.position = Vector3.Lerp(start, end, t);
                    piece.rectTransform.localRotation = Quaternion.Euler(0f, 0f, spin * t);
                    piece.color = color.WithAlpha(t < 0.7f ? 1f : (1f - t) / 0.3f);
                }, Ease.OutCubic, () => Release(piece), this, UnityEngine.Random.Range(0f, 0.6f));
            }
        }

        private void Burst(Vector3 world, float cell, int count, Color color, float size, float distance, float duration, bool gravity, bool rise = false)
        {
            Vector3 unit = _layer.TransformVector(Vector3.right).magnitude * Vector3.one;
            for (int i = 0; i < count; i++)
            {
                float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float reach = distance * UnityEngine.Random.Range(0.45f, 1f);
                var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                if (rise)
                {
                    direction = new Vector3(direction.x * 0.5f, Mathf.Abs(direction.y) + 0.6f, 0f);
                }

                float particleSize = size * UnityEngine.Random.Range(0.7f, 1.3f);
                Image particle = Get(Sprites.SoftCircle, color, world, particleSize);
                float scaleFactor = unit.x;
                TweenRunner.Run(duration * UnityEngine.Random.Range(0.8f, 1.2f), t =>
                {
                    Vector3 offset = direction * reach * t;
                    if (gravity)
                    {
                        offset.y -= cell * 1.4f * t * t;
                    }

                    particle.rectTransform.position = world + offset * scaleFactor;
                    particle.rectTransform.localScale = Vector3.one * (rise ? 1f + t : 1f - t * 0.6f);
                    particle.color = color.WithAlpha(color.a * (1f - t));
                }, Ease.OutCubic, () => Release(particle), this);
            }
        }

        public void Shake(float amplitude, float duration)
        {
            if (_shake != null && _shake.IsAlive)
            {
                _shake.Kill();
            }
            else
            {
                _shakeOrigin = _shakeTarget.anchoredPosition;
            }

            Vector2 origin = _shakeOrigin;
            _shake = TweenRunner.Run(duration, t =>
            {
                float strength = amplitude * (1f - t) * (1f - t);
                _shakeTarget.anchoredPosition = origin + new Vector2(
                    (Mathf.PerlinNoise(Time.time * 40f, 0f) - 0.5f) * 2f * strength,
                    (Mathf.PerlinNoise(0f, Time.time * 40f) - 0.5f) * 2f * strength);
            }, Ease.Linear, () => _shakeTarget.anchoredPosition = origin, _shakeTarget);
        }
    }
}
