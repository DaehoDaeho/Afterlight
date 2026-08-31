using Afterlight.Core;
using UnityEngine;

namespace Afterlight.Combat
{
    /// <summary>
    /// 무기 효과음과 월드 공간 파티클을 한 곳에서 재생한다.
    /// 화면을 대표하는 중요음과 자주 반복되는 적중음을 서로 다른 AudioSource로 분리해,
    /// 음성 수가 많아져도 낙뢰·빙결 폭발 같은 중요 효과음이 먼저 유지되게 한다.
    /// </summary>
    [RequireComponent(typeof(AudioSource), typeof(ParticleSystem))]
    public sealed class CombatFeedbackEmitter : MonoBehaviour
    {
        [SerializeField] private AudioClip _fireClip;
        [SerializeField] private AudioClip _impactClip;
        [SerializeField] private AudioClip _mineExplosionClip;
        [SerializeField] private AudioClip _arcBeamClip;
        [SerializeField] private AudioClip _orbitHitClip;
        [SerializeField] private AudioClip _frostLaunchClip;
        [SerializeField] private AudioClip _frostImpactClip;
        [SerializeField] private AudioClip _frostVolleyClip;
        [SerializeField] private AudioClip _frostBurstClip;
        [SerializeField] private AudioClip _deathShardLaunchClip;
        [SerializeField] private AudioClip _deathShardImpactClip;
        [SerializeField] private AudioClip _lightningStrikeClip;
        [SerializeField] private AudioSource _signatureAudioSource;
        [SerializeField] private AudioSource _repeatAudioSource;
        [SerializeField, Range(0f, 1f)] private float _fireVolume = 0.65f;
        [SerializeField, Range(0f, 1f)] private float _impactVolume = 0.75f;
        [SerializeField, Range(0f, 1f)] private float _mineExplosionVolume = 0.42f;
        [SerializeField, Range(0f, 1f)] private float _frostLaunchVolume = 0.72f;
        [SerializeField, Range(0f, 1f)] private float _frostImpactVolume = 0.3f;
        [SerializeField, Range(0f, 1f)] private float _frostVolleyVolume = 0.48f;
        [SerializeField, Range(0f, 1f)] private float _frostBurstVolume = 0.84f;
        [SerializeField, Range(0f, 1f)] private float _arcVolume = 0.52f;
        [SerializeField, Range(0f, 1f)] private float _orbitHitVolume = 0.32f;
        [SerializeField, Range(0f, 1f)] private float _deathShardLaunchVolume = 0.46f;
        [SerializeField, Range(0f, 1f)] private float _deathShardImpactVolume = 0.3f;
        [SerializeField, Range(0f, 1f)] private float _lightningStrikeVolume = 0.68f;
        [SerializeField, Min(0.03f)] private float _impactSoundInterval = 0.055f;
        [SerializeField, Min(1)] private int _impactParticleCount = 8;
        [SerializeField] private ParticleSystem _mineFlashParticles;
        [SerializeField] private ParticleSystem _mineSparkParticles;
        [SerializeField] private ParticleSystem _mineShockwaveParticles;

        private ParticleSystem _particles;
        private float _nextImpactSoundTime;
        private float _nextFrostImpactTime;
        private float _nextOrbitHitTime;
        private float _nextDeathShardLaunchTime;
        private float _nextDeathShardImpactTime;
        private float _nextLightningStrikeTime;
        private int _frostVolleyRequestCountForTests;
        private int _impactSoundRequestCountForTests;

        /// <summary>이동 중 얼음 화살 방사음 요청이 실제 발사 횟수와 연결됐는지 검증한다.</summary>
        public int FrostVolleyRequestCountForTests => _frostVolleyRequestCountForTests;

        /// <summary>펄스 니들 다중 관통 중 실제로 허용된 적중음 수를 회귀 테스트가 확인한다.</summary>
        public int ImpactSoundRequestCountForTests => _impactSoundRequestCountForTests;

        /// <summary>중요 효과음 채널의 Unity 음성 우선순위를 검사한다. 작은 숫자가 더 높다.</summary>
        public int SignatureSourcePriorityForTests => _signatureAudioSource != null
            ? _signatureAudioSource.priority : 256;

        /// <summary>반복 효과음 채널의 Unity 음성 우선순위를 검사한다.</summary>
        public int RepeatSourcePriorityForTests => _repeatAudioSource != null
            ? _repeatAudioSource.priority : -1;

        private void Awake()
        {
            ResolveAudioSources();
            _particles = GetComponent<ParticleSystem>();
            if (_fireClip != null && _fireClip.loadState == AudioDataLoadState.Unloaded)
                _fireClip.LoadAudioData();
            if (_impactClip != null && _impactClip.loadState == AudioDataLoadState.Unloaded)
                _impactClip.LoadAudioData();
            if (_mineExplosionClip != null && _mineExplosionClip.loadState == AudioDataLoadState.Unloaded)
                _mineExplosionClip.LoadAudioData();
            LoadIfNeeded(_arcBeamClip);
            LoadIfNeeded(_orbitHitClip);
            LoadIfNeeded(_frostLaunchClip);
            LoadIfNeeded(_frostImpactClip);
            LoadIfNeeded(_frostVolleyClip);
            LoadIfNeeded(_frostBurstClip);
            LoadIfNeeded(_deathShardLaunchClip);
            LoadIfNeeded(_deathShardImpactClip);
            LoadIfNeeded(_lightningStrikeClip);
        }

        /// <summary>자동 발사가 성공한 위치에서 짧은 발사음을 재생한다.</summary>
        public void PlayFire(Vector3 position)
        {
            transform.position = position;
            if (_fireClip != null)
            {
                _repeatAudioSource.PlayOneShot(_fireClip, _fireVolume);
            }
        }

        /// <summary>명중 위치에서 충돌음과 월드 공간 스파크를 발생시킨다.</summary>
        public void PlayImpact(Vector3 position)
        {
            transform.position = position;
            _particles.Emit(_impactParticleCount);
            if (_impactClip == null || Time.unscaledTime < _nextImpactSoundTime) return;
            _nextImpactSoundTime = Time.unscaledTime + _impactSoundInterval;
            _impactSoundRequestCountForTests++;
            _repeatAudioSource.PlayOneShot(_impactClip, _impactVolume);
        }

        /// <summary>지뢰 반경에 맞춘 섬광, 불꽃, 충격파와 저자극 폭발음을 한 번에 재생한다.</summary>
        public void PlayMineExplosion(Vector3 position, float radius)
        {
            transform.position = position;
            EmitScaled(_mineFlashParticles, 1, Mathf.Max(0.5f, radius * 1.45f));
            EmitScaled(_mineSparkParticles, 18, Mathf.Max(0.08f, radius * 0.10f));
            EmitScaled(_mineShockwaveParticles, 1, Mathf.Max(0.8f, radius * 2f));
            if (_mineExplosionClip != null)
            {
                AudioPrioritySignal.RaiseSignatureEffect(0.24f, 0.64f);
                _signatureAudioSource.pitch = Random.Range(0.94f, 1.04f);
                _signatureAudioSource.PlayOneShot(_mineExplosionClip, _mineExplosionVolume);
                _signatureAudioSource.pitch = 1f;
            }
        }

        /// <summary>빙결 코어 발사음을 공용 음원보다 높은 피치와 낮은 음량으로 구분한다.</summary>
        public void PlayFrostLaunch(Vector3 position)
        {
            transform.position = position;
            if (_frostLaunchClip == null) return;
            AudioPrioritySignal.RaiseSignatureEffect(0.18f, 0.68f);
            _signatureAudioSource.PlayOneShot(_frostLaunchClip, _frostLaunchVolume);
        }

        /// <summary>여러 파편이 동시에 맞아도 소리가 겹쳐 시끄러워지지 않도록 짧게 제한한다.</summary>
        public void PlayFrostImpact(Vector3 position)
        {
            transform.position = position;
            _particles.Emit(Mathf.Max(2, _impactParticleCount / 2));
            if (_frostImpactClip == null || Time.unscaledTime < _nextFrostImpactTime) return;
            _nextFrostImpactTime = Time.unscaledTime + 0.055f;
            _repeatAudioSource.PlayOneShot(_frostImpactClip, _frostImpactVolume);
        }

        /// <summary>코어가 이동 중 얼음 화살 고리를 방사할 때마다 짧은 얼음 파쇄음을 재생한다.</summary>
        public void PlayFrostVolley(Vector3 position)
        {
            transform.position = position;
            _frostVolleyRequestCountForTests++;
            if (_frostVolleyClip != null)
                _repeatAudioSource.PlayOneShot(_frostVolleyClip, _frostVolleyVolume);
        }

        /// <summary>코어 종점의 대량 파편 방출에 짧고 절제된 파열음을 재생한다.</summary>
        public void PlayFrostBurst(Vector3 position)
        {
            transform.position = position;
            _particles.Emit(_impactParticleCount * 2);
            if (_frostBurstClip == null) return;
            AudioPrioritySignal.RaiseSignatureEffect(0.38f, 0.56f);
            _signatureAudioSource.PlayOneShot(_frostBurstClip, _frostBurstVolume);
        }

        /// <summary>아크 릴레이가 발동할 때 높은 피치의 전기성 타격음을 한 번 재생한다.</summary>
        public void PlayArc(Vector3 position)
        {
            transform.position = position;
            if (_arcBeamClip == null) return;
            AudioPrioritySignal.RaiseSignatureEffect(0.25f, 0.62f);
            _signatureAudioSource.PlayOneShot(_arcBeamClip, _arcVolume);
        }

        /// <summary>오비트 칼날의 연속 적중음이 겹치지 않도록 제한해 짧게 재생한다.</summary>
        public void PlayOrbitHit(Vector3 position)
        {
            if (_orbitHitClip == null || Time.unscaledTime < _nextOrbitHitTime) return;
            _nextOrbitHitTime = Time.unscaledTime + 0.09f;
            transform.position = position;
            _repeatAudioSource.PlayOneShot(_orbitHitClip, _orbitHitVolume);
        }

        /// <summary>
        /// 적 사망 한 번에 파편이 세 개 생성되어도 파열음은 한 번만 들리도록 짧게 제한한다.
        /// </summary>
        public void PlayDeathShardLaunch(Vector3 position)
        {
            if (_deathShardLaunchClip == null || Time.unscaledTime < _nextDeathShardLaunchTime) return;
            _nextDeathShardLaunchTime = Time.unscaledTime + 0.045f;
            transform.position = position;
            _repeatAudioSource.pitch = Random.Range(0.96f, 1.06f);
            _repeatAudioSource.PlayOneShot(_deathShardLaunchClip, _deathShardLaunchVolume);
            _repeatAudioSource.pitch = 1f;
        }

        /// <summary>연쇄 처치 중 명중음이 과도하게 겹치지 않도록 가벼운 파편 충돌음을 제한 재생한다.</summary>
        public void PlayDeathShardImpact(Vector3 position)
        {
            transform.position = position;
            _particles.Emit(Mathf.Max(2, _impactParticleCount / 2));
            if (_deathShardImpactClip == null || Time.unscaledTime < _nextDeathShardImpactTime) return;
            _nextDeathShardImpactTime = Time.unscaledTime + 0.055f;
            _repeatAudioSource.PlayOneShot(_deathShardImpactClip, _deathShardImpactVolume);
        }

        /// <summary>낙뢰의 전기 파열과 저역 충격을 합친 전용 타격음을 재생한다.</summary>
        public void PlayLightningStrike(Vector3 position)
        {
            if (_lightningStrikeClip == null || Time.unscaledTime < _nextLightningStrikeTime) return;
            _nextLightningStrikeTime = Time.unscaledTime + 0.12f;
            transform.position = position;
            AudioPrioritySignal.RaiseSignatureEffect(0.3f, 0.56f);
            _signatureAudioSource.pitch = Random.Range(0.97f, 1.03f);
            _signatureAudioSource.PlayOneShot(_lightningStrikeClip, _lightningStrikeVolume);
            _signatureAudioSource.pitch = 1f;
        }

        /// <summary>
        /// 에디터 설정이 아직 적용되지 않은 개발 씬에서도 무음이나 NullReference가 발생하지 않도록
        /// 기존 AudioSource를 중요음 채널로 사용하고 반복음 채널을 보완한다. 출시 씬에서는 두 참조가
        /// 모두 미리 직렬화되므로 이 경로가 새 오브젝트를 생성하지 않는다.
        /// </summary>
        private void ResolveAudioSources()
        {
            var sources = GetComponents<AudioSource>();
            if (_signatureAudioSource == null && sources.Length > 0)
                _signatureAudioSource = sources[0];
            if (_repeatAudioSource == null && sources.Length > 1)
                _repeatAudioSource = sources[1];
            if (_signatureAudioSource == null)
                _signatureAudioSource = gameObject.AddComponent<AudioSource>();
            if (_repeatAudioSource == null)
                _repeatAudioSource = gameObject.AddComponent<AudioSource>();
        }

        private static void LoadIfNeeded(AudioClip clip)
        {
            if (clip != null && clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
        }

        private static void EmitScaled(ParticleSystem particles, int count, float size)
        {
            if (particles == null) return;
            var parameters = new ParticleSystem.EmitParams { startSize = size, applyShapeToPosition = true };
            particles.Emit(parameters, count);
        }
    }
}
