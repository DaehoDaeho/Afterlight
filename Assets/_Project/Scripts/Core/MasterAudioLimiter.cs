using System;
using UnityEngine;

namespace Afterlight.Core
{
    /// <summary>
    /// AudioListener의 최종 출력에서 동시 효과음으로 생기는 순간 피크만 제한한다.
    /// 평상시에는 게인 1을 유지하고 임계값을 넘는 프레임에만 즉시 반응하므로,
    /// 개별 무기의 음색이나 사용자가 지정한 볼륨 균형은 바꾸지 않는다.
    /// </summary>
    [RequireComponent(typeof(AudioListener))]
    public sealed class MasterAudioLimiter : MonoBehaviour
    {
        [SerializeField, Range(0.75f, 0.98f)] private float _ceiling = 0.89f;
        [SerializeField, Min(0.02f)] private float _releaseDuration = 0.08f;

        private float _currentGain = 1f;
        private float _releaseCoefficient = 0.001f;

        private void Awake()
        {
            // 오디오 스레드에서는 Unity API를 호출하지 않도록 출력 샘플레이트 기반 계수를 미리 계산한다.
            var sampleRate = Mathf.Max(8000, AudioSettings.outputSampleRate);
            _releaseCoefficient = 1f - (float)Math.Exp(
                -1d / (Math.Max(0.02f, _releaseDuration) * sampleRate));
        }

        /// <summary>
        /// 오디오 스레드에서 채널별 위상을 유지한 채 한 프레임의 최대 피크를 기준으로 동일한 게인을 적용한다.
        /// 메모리 할당과 Unity API 호출을 하지 않아 모바일 오디오 콜백을 방해하지 않는다.
        /// </summary>
        private void OnAudioFilterRead(float[] data, int channels)
        {
            Process(data, channels, _ceiling, _releaseCoefficient, ref _currentGain);
        }

        private static void Process(
            float[] data, int channels, float ceiling, float releaseCoefficient, ref float gain)
        {
            if (data == null || data.Length == 0 || channels <= 0) return;
            ceiling = Math.Max(0.01f, Math.Min(0.999f, ceiling));
            releaseCoefficient = Math.Max(0.000001f, Math.Min(1f, releaseCoefficient));
            for (var frame = 0; frame < data.Length; frame += channels)
            {
                var peak = 0f;
                var frameEnd = Math.Min(data.Length, frame + channels);
                for (var index = frame; index < frameEnd; index++)
                    peak = Math.Max(peak, Math.Abs(data[index]));

                var requiredGain = peak > ceiling ? ceiling / peak : 1f;
                if (requiredGain < gain)
                {
                    gain = requiredGain;
                }
                else
                {
                    // 복원 중인 다음 프레임도 아직 임계값을 넘는다면 그 프레임의 허용 게인에서
                    // 멈춘다. 이를 생략하면 릴리스 계수가 requiredGain을 소폭 추월해 피크가 샌다.
                    var releasedGain = gain + (1f - gain) * releaseCoefficient;
                    gain = Math.Min(requiredGain, releasedGain);
                }
                for (var index = frame; index < frameEnd; index++)
                    data[index] *= gain;
            }
        }

#if UNITY_EDITOR
        /// <summary>오디오 장치 없이도 스테레오 피크 제한과 채널 비율을 검증하는 테스트 전용 진입점이다.</summary>
        public static float LimitBufferForTests(float[] data, int channels, float ceiling)
        {
            var gain = 1f;
            Process(data, channels, ceiling, 0.01f, ref gain);
            return gain;
        }

        /// <summary>씬에 직렬화된 최종 출력 상한을 EditMode 테스트가 확인한다.</summary>
        public float CeilingForTests => _ceiling;
#endif
    }
}
