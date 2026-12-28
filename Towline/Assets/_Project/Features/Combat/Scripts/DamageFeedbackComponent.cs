using System.Collections;
using Towline.Core;
using UnityEngine;

namespace Towline.Combat
{
    /// <summary>White flash, a small squash and a health bar that appears on the first hit.</summary>
    [RequireComponent(typeof(HealthComponent))]
    public sealed class DamageFeedbackComponent : MonoBehaviour
    {
        private const float FlashSeconds = 0.12f;
        private const float SmokingBelow = 0.6f;
        private const float SmokeSeconds = 0.09f;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");

        [SerializeField] private Transform model;
        [SerializeField] private Transform bar;
        [SerializeField] private Transform barFill;

        private HealthService _health;
        private IEffects _effects;
        private Renderer[] _renderers;
        private MaterialPropertyBlock _flash;
        private Transform _camera;
        private Vector3 _modelScale;
        private float _shown = 1f;
        private float _nextSmoke;

        private void Start()
        {
            _health = GetComponent<HealthComponent>().Health;
            _health.Damaged += OnDamaged;
            _effects = ServiceLocator.Get<IEffects>();
            _renderers = model.GetComponentsInChildren<Renderer>();
            _flash = new MaterialPropertyBlock();
            _flash.SetColor(BaseColor, Palette.Paper);
            _flash.SetTexture(BaseMap, Texture2D.whiteTexture);
            _camera = Camera.main.transform;
            _modelScale = model.localScale;
            bar.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_health != null)
            {
                _health.Damaged -= OnDamaged;
            }
        }

        private void LateUpdate()
        {
            if (!bar.gameObject.activeSelf)
            {
                return;
            }

            if (_health.Fraction < SmokingBelow && Time.time >= _nextSmoke)
            {
                _nextSmoke = Time.time + SmokeSeconds;
                _effects.DamageSmoke(model.position + Vector3.up * 0.8f);
            }

            bar.rotation = _camera.rotation;
            _shown = Mathf.MoveTowards(_shown, _health.Fraction, Time.deltaTime * 2.5f);
            barFill.localScale = new Vector3(Mathf.Max(0.001f, _shown), 1f, 1f);
            barFill.localPosition = new Vector3((_shown - 1f) * 0.5f, 0f, -0.01f);
        }

        private void OnDamaged()
        {
            bar.gameObject.SetActive(true);
            StopAllCoroutines();
            StartCoroutine(Flash());
        }

        private IEnumerator Flash()
        {
            SetFlash(true);
            model.localScale = _modelScale * 1.06f;
            yield return new WaitForSeconds(FlashSeconds);
            model.localScale = _modelScale;
            SetFlash(false);
        }

        private void SetFlash(bool on)
        {
            foreach (Renderer item in _renderers)
            {
                item.SetPropertyBlock(on ? _flash : null);
            }
        }
    }
}
