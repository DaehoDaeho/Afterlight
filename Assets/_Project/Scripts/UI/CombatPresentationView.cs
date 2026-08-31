using System.Collections;
using Afterlight.Combat;
using Afterlight.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace Afterlight.UI
{
    /// <summary>
    /// 전투 이벤트를 UGUI 피해 숫자, 화면 플래시, 보스 배너와 카메라 충격으로 표현한다.
    /// 피해 숫자는 미리 배치된 슬롯만 순환 사용하여 전투 중 객체를 생성하지 않는다.
    /// </summary>
    public sealed class CombatPresentationView : MonoBehaviour
    {
        [SerializeField] private EnemyPool _enemyPool;
        [SerializeField] private PlayerActor _player;
        [SerializeField] private RunEncounterDirector _runDirector;
        [SerializeField] private CameraFollowController _cameraFollow;
        [SerializeField] private Camera _worldCamera;
        [SerializeField] private Text[] _damageLabels;
        [SerializeField] private Image _playerHitOverlay;
        [SerializeField] private GameObject _bossBanner;
        [SerializeField] private Text _bossBannerText;

        private readonly float[] _labelUntil = new float[32];
        private readonly Vector3[] _labelWorldPositions = new Vector3[32];
        private int _nextLabel;
        private float _previousPlayerHealth;
        private Coroutine _hitStopRoutine;
        private Coroutine _bossBannerRoutine;
        private Image _bossBannerBackground;
        private Color _bossBannerBackgroundColor;
        private Color _bossBannerTextColor;

        // 전투 시야를 가리지 않으면서도 보스 출현을 인지할 수 있도록 경고를 짧고 투명하게 표시한다.
        private const float BossBannerDuration = 1.8f;
        private const float BossBannerPulseSpeed = 2.4f;
        private const float BossBannerBackgroundMinAlpha = 0.12f;
        private const float BossBannerBackgroundMaxAlpha = 0.30f;
        private const float BossBannerTextMinAlpha = 0.65f;

        private void OnEnable()
        {
            _enemyPool.EnemyDamaged += HandleEnemyDamaged;
            _player.HealthChanged += HandlePlayerHealthChanged;
            _runDirector.BossSpawned += HandleBossSpawned;
            _runDirector.RunFinished += HandleRunFinished;
            _previousPlayerHealth = _player.MaximumHealth;
            _playerHitOverlay.color = Color.clear;
            _bossBannerBackground = _bossBanner.GetComponent<Image>();
            _bossBannerBackgroundColor = _bossBannerBackground.color;
            _bossBannerTextColor = _bossBannerText.color;
            RestoreBossBannerColors();
            _bossBanner.SetActive(false);
            foreach (var label in _damageLabels) label.gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            _enemyPool.EnemyDamaged -= HandleEnemyDamaged;
            _player.HealthChanged -= HandlePlayerHealthChanged;
            _runDirector.BossSpawned -= HandleBossSpawned;
            _runDirector.RunFinished -= HandleRunFinished;
        }

        private void Update()
        {
            var now = Time.unscaledTime;
            for (var index = 0; index < _damageLabels.Length; index++)
            {
                var label = _damageLabels[index];
                if (!label.gameObject.activeSelf) continue;
                if (now >= _labelUntil[index])
                {
                    label.gameObject.SetActive(false);
                    continue;
                }
                _labelWorldPositions[index] += Vector3.up * (Time.unscaledDeltaTime * 0.7f);
                label.rectTransform.position = _worldCamera.WorldToScreenPoint(_labelWorldPositions[index]);
                var remaining = (_labelUntil[index] - now) / 0.55f;
                var color = label.color;
                color.a = Mathf.Clamp01(remaining);
                label.color = color;
            }

            if (_playerHitOverlay.color.a > 0f)
            {
                var color = _playerHitOverlay.color;
                color.a = Mathf.MoveTowards(color.a, 0f, Time.unscaledDeltaTime * 3.5f);
                _playerHitOverlay.color = color;
            }
        }

        private void HandleEnemyDamaged(
            EnemyActor enemy, float damage, Vector3 position, GameObject source)
        {
            ShowDamageNumber(damage, position);
            var isHeavy = damage >= 20f || enemy.Kind == EnemyKind.RootNetworkCore;
            _cameraFollow.AddShake(isHeavy ? 0.1f : 0.045f, isHeavy ? 0.1f : 0.035f);
            if (isHeavy && Mathf.Approximately(Time.timeScale, 1f))
            {
                if (_hitStopRoutine != null) StopCoroutine(_hitStopRoutine);
                _hitStopRoutine = StartCoroutine(BriefHitStop());
            }
        }

        private void ShowDamageNumber(float damage, Vector3 position)
        {
            var index = _nextLabel++ % _damageLabels.Length;
            var label = _damageLabels[index];
            _labelWorldPositions[index] = position + Vector3.up * 0.45f;
            _labelUntil[index] = Time.unscaledTime + 0.55f;
            label.text = Mathf.Max(1, Mathf.RoundToInt(damage)).ToString();
            label.color = damage >= 20f ? new Color(1f, 0.8f, 0.2f) : Color.white;
            label.rectTransform.position = _worldCamera.WorldToScreenPoint(_labelWorldPositions[index]);
            label.gameObject.SetActive(true);
        }

        private void HandlePlayerHealthChanged(float current, float maximum)
        {
            if (current < _previousPlayerHealth)
            {
                _playerHitOverlay.color = new Color(1f, 0.08f, 0.12f, 0.34f);
                _cameraFollow.AddShake(0.18f, 0.16f);
            }
            _previousPlayerHealth = current;
        }

        private void HandleBossSpawned(EnemyActor boss)
        {
            if (_bossBannerRoutine != null) StopCoroutine(_bossBannerRoutine);
            _bossBannerRoutine = StartCoroutine(ShowBossBanner());
            _cameraFollow.AddShake(0.8f, 0.22f);
        }

        /// <summary>결과 화면 위에 경고 배너가 남지 않도록 실행 종료 시 즉시 정리한다.</summary>
        private void HandleRunFinished(bool victory)
        {
            if (_bossBannerRoutine != null)
            {
                StopCoroutine(_bossBannerRoutine);
                _bossBannerRoutine = null;
            }
            RestoreBossBannerColors();
            _bossBanner.SetActive(false);
        }

        private IEnumerator BriefHitStop()
        {
            Time.timeScale = 0.08f;
            yield return new WaitForSecondsRealtime(0.025f);
            if (Mathf.Approximately(Time.timeScale, 0.08f)) Time.timeScale = 1f;
            _hitStopRoutine = null;
        }

        private IEnumerator ShowBossBanner()
        {
            // 두 줄 경고는 세로형 화면 중앙을 많이 덮으므로 현지화된 한 줄 문구로 표시한다.
            _bossBannerText.text =
                $"{GameLocalization.Text("WARNING")} · {GameLocalization.Text("ROOT NETWORK CORE")}";
            _bossBanner.SetActive(true);
            var elapsed = 0f;
            while (elapsed < BossBannerDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                var pulse = (Mathf.Sin(elapsed * Mathf.PI * 2f * BossBannerPulseSpeed) + 1f) * 0.5f;

                var backgroundColor = _bossBannerBackgroundColor;
                backgroundColor.a = Mathf.Lerp(
                    BossBannerBackgroundMinAlpha, BossBannerBackgroundMaxAlpha, pulse);
                _bossBannerBackground.color = backgroundColor;

                var textColor = _bossBannerTextColor;
                textColor.a = Mathf.Lerp(BossBannerTextMinAlpha, 1f, pulse);
                _bossBannerText.color = textColor;
                yield return null;
            }

            RestoreBossBannerColors();
            _bossBanner.SetActive(false);
            _bossBannerRoutine = null;
        }

        /// <summary>중단·재활성화 이후에도 경고 UI가 반투명 기준색으로 돌아오도록 한다.</summary>
        private void RestoreBossBannerColors()
        {
            if (_bossBannerBackground != null)
            {
                var backgroundColor = _bossBannerBackgroundColor;
                backgroundColor.a = BossBannerBackgroundMaxAlpha;
                _bossBannerBackground.color = backgroundColor;
            }

            if (_bossBannerText != null)
            {
                var textColor = _bossBannerTextColor;
                textColor.a = 1f;
                _bossBannerText.color = textColor;
            }
        }

        private void OnDestroy()
        {
            if (Mathf.Approximately(Time.timeScale, 0.08f)) Time.timeScale = 1f;
        }
    }
}
