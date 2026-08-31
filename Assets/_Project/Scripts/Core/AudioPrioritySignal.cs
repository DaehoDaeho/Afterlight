using System;
using UnityEngine;

namespace Afterlight.Core
{
    /// <summary>
    /// 전투 어셈블리가 게임플레이 오디오 구현을 직접 참조하지 않고도
    /// 화면을 대표하는 중요 효과음의 재생 시점을 알리는 경량 신호다.
    /// 수신 측은 요청된 시간 동안 BGM을 낮춰 중요한 효과음의 가청성을 확보한다.
    /// </summary>
    public static class AudioPrioritySignal
    {
        /// <summary>중요 효과음이 시작됐을 때 유지 시간과 BGM 배율을 함께 전달한다.</summary>
        public static event Action<float, float> SignatureEffectStarted;

        /// <summary>
        /// 중요 효과음 재생을 알린다. 잘못된 값이 전체 믹스를 음소거하거나 영구 덕킹하지 않도록
        /// 런타임에서 안전한 범위로 제한한 뒤 구독자에게 전달한다.
        /// </summary>
        public static void RaiseSignatureEffect(float holdDuration = 0.22f, float musicMultiplier = 0.66f)
        {
            SignatureEffectStarted?.Invoke(
                Mathf.Clamp(holdDuration, 0.05f, 1f),
                Mathf.Clamp(musicMultiplier, 0.35f, 1f));
        }
    }
}
