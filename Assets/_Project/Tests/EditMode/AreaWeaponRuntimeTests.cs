using Afterlight.Combat;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Afterlight.Tests.EditMode
{
    /// <summary>광역 무기의 핵심 발동 수치와 제작 자산이 출시 구성에서 빠지지 않았는지 검사한다.</summary>
    public sealed class AreaWeaponRuntimeTests
    {
        [Test]
        public void DeathShards_AlwaysUseThreeEvenlySeparatedDirections()
        {
            Assert.That(DeathShardWeapon.ShardsPerDeath, Is.EqualTo(3));
            var first = DeathShardWeapon.CalculateShardDirection(0, 17f);
            var second = DeathShardWeapon.CalculateShardDirection(1, 17f);
            var third = DeathShardWeapon.CalculateShardDirection(2, 17f);
            Assert.That(first.magnitude, Is.EqualTo(1f).Within(0.001f));
            Assert.That(Vector2.Dot(first, second), Is.EqualTo(-0.5f).Within(0.001f));
            Assert.That(Vector2.Dot(second, third), Is.EqualTo(-0.5f).Within(0.001f));
        }

        [Test]
        public void DeathShardPrefab_ContainsPooledProjectileActor()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<DeathShardActor>(
                "Assets/_Project/Prefabs/DeathShard.prefab");
            Assert.That(prefab, Is.Not.Null);
            Assert.That(prefab.GetComponent<LineRenderer>(), Is.Not.Null);
        }

        [Test]
        public void Lightning_DefaultsAreCloserAndMoreFrequent()
        {
            var root = new GameObject("LightningTest");
            var weapon = root.AddComponent<LightningStormWeapon>();
            Assert.That(weapon.ActivationInterval, Is.EqualTo(1.75f).Within(0.001f));
            Assert.That(weapon.PlacementRadius, Is.EqualTo(3.8f).Within(0.001f));
            Object.DestroyImmediate(root);
        }

        [Test]
        public void GameplayLightningVisuals_StartHiddenAndSparksAreStretched()
        {
            var scene = EditorSceneManager.OpenScene(
                "Assets/_Project/Scenes/Gameplay.unity", OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var lightningRoots = roots.SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .Where(item => item.name == "LightningVisuals").ToArray();
            Assert.That(lightningRoots.Length, Is.EqualTo(1),
                "설정 재실행으로 LightningVisuals 루트가 중복 생성됐습니다.");
            var lightningRoot = lightningRoots[0];
            var lines = lightningRoot.GetComponentsInChildren<LineRenderer>(true);
            Assert.That(lines.Length, Is.EqualTo(3));
            Assert.That(lines.All(line => !line.enabled && line.positionCount == 0 && !line.gameObject.activeSelf),
                Is.True, "사용 전 낙뢰 라인이 점 형태로 렌더링될 수 있습니다.");

            var particles = roots.SelectMany(root => root.GetComponentsInChildren<ParticleSystem>(true))
                .Where(system => system.name.StartsWith("Lightning"))
                .ToArray();
            Assert.That(particles.Length, Is.EqualTo(2));
            Assert.That(particles.All(system =>
                    system.GetComponent<ParticleSystemRenderer>().renderMode == ParticleSystemRenderMode.Stretch),
                Is.True, "낙뢰 불꽃이 사각 빌보드로 렌더링되고 있습니다.");
        }

        [TestCase("DeathShardLaunch")]
        [TestCase("DeathShardImpact")]
        [TestCase("LightningStrike")]
        [TestCase("UiClickStrong")]
        [TestCase("FrostBurst")]
        [TestCase("FrostVolley")]
        public void AreaWeaponAudioClip_IsImported(string clipName)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(
                $"Assets/_Project/Audio/Sfx/GeneratedWeapons/{clipName}.wav");
            Assert.That(clip, Is.Not.Null);
            Assert.That(clip.length, Is.GreaterThan(0.1f));
            if (clipName == "LightningStrike")
                Assert.That(clip.length, Is.InRange(0.62f, 0.66f),
                    "낙뢰 효과음은 긴 저역 천둥 대신 세 번의 짧은 방전과 잔향만 포함해야 합니다.");
        }

        [Test]
        public void FrostBurst_HasLayeredArrowFanEnergy()
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(
                "Assets/_Project/Audio/Sfx/GeneratedWeapons/FrostBurst.wav");
            Assert.That(clip, Is.Not.Null);
            Assert.That(clip.length, Is.InRange(0.68f, 0.72f),
                "마지막 빙결 방사는 여러 얼음 화살이 빠르게 펼쳐지는 길이를 유지해야 합니다.");

            var samples = new float[clip.samples * clip.channels];
            Assert.That(clip.GetData(samples, 0), Is.True);
            var activeWindows = 0;
            const int windowCount = 8;
            for (var window = 0; window < windowCount; window++)
            {
                var start = samples.Length * window / windowCount;
                var end = samples.Length * (window + 1) / windowCount;
                var energy = 0f;
                for (var index = start; index < end; index++)
                    energy += samples[index] * samples[index];
                var rms = Mathf.Sqrt(energy / Mathf.Max(1, end - start));
                // 실제 스위시 원음은 저역 폭발보다 RMS가 낮으므로 무음과 분명히 구별되는 기준을 쓴다.
                if (rms >= 0.01f)
                    activeWindows++;
            }

            Assert.That(samples.Max(value => Mathf.Abs(value)), Is.GreaterThanOrEqualTo(0.72f),
                "빙결 화살 방사음의 첫 체감 피크가 너무 낮습니다.");
            Assert.That(activeWindows, Is.GreaterThanOrEqualTo(4),
                "빙결 화살 방사음의 시간차 다발 레이어가 너무 짧습니다.");
        }

        [Test]
        public void FrostVolley_IsShortEnoughForEveryEmission()
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(
                "Assets/_Project/Audio/Sfx/GeneratedWeapons/FrostVolley.wav");
            Assert.That(clip, Is.Not.Null);
            Assert.That(clip.length, Is.InRange(0.18f, 0.20f),
                "이동 중 얼음 화살 효과음이 0.22초 발사 주기보다 길어 서로 뭉칩니다.");

            var samples = new float[clip.samples * clip.channels];
            Assert.That(clip.GetData(samples, 0), Is.True);
            Assert.That(samples.Max(value => Mathf.Abs(value)), Is.GreaterThanOrEqualTo(0.75f),
                "이동 중 얼음 화살의 짧은 발사 피크가 너무 약합니다.");
        }

        [Test]
        public void GameplayWeaponMix_KeepsSignatureEffectsAudible()
        {
            var scene = EditorSceneManager.OpenScene(
                "Assets/_Project/Scenes/Gameplay.unity", OpenSceneMode.Single);
            var feedback = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<CombatFeedbackEmitter>(true)).Single();
            var data = new SerializedObject(feedback);
            Assert.That(data.FindProperty("_frostBurstVolume").floatValue, Is.GreaterThanOrEqualTo(0.9f),
                "빙결 코어 방사음이 Gameplay 씬의 낮은 오버라이드에 묻힙니다.");
            Assert.That(data.FindProperty("_frostVolleyClip").objectReferenceValue, Is.Not.Null,
                "이동 중 얼음 화살 방사 전용 효과음이 Gameplay 씬에 연결되지 않았습니다.");
            Assert.That(data.FindProperty("_frostVolleyVolume").floatValue, Is.InRange(0.45f, 0.55f),
                "반복 방사음은 들리면서도 0.22초 간격에서 과도하게 겹치지 않는 음량이어야 합니다.");
            Assert.That(data.FindProperty("_lightningStrikeVolume").floatValue, Is.GreaterThanOrEqualTo(0.85f),
                "낙뢰의 연속 방전음이 Gameplay 씬 믹스에서 너무 작습니다.");
            var signature = data.FindProperty("_signatureAudioSource").objectReferenceValue as AudioSource;
            var repeat = data.FindProperty("_repeatAudioSource").objectReferenceValue as AudioSource;
            Assert.That(signature, Is.Not.Null, "중요 무기 효과음 채널이 씬에 직렬화되지 않았습니다.");
            Assert.That(repeat, Is.Not.Null, "반복 무기 효과음 채널이 씬에 직렬화되지 않았습니다.");
            Assert.That(signature, Is.Not.SameAs(repeat), "중요음과 반복음이 같은 채널을 공유합니다.");
            Assert.That(signature.priority, Is.LessThan(repeat.priority),
                "실제 음성 예산이 찼을 때 중요 효과음이 반복 적중음보다 먼저 보존되어야 합니다.");
        }

        [Test]
        public void LightningStrike_UsesAudibleCc0MultiCrackInMobileBand()
        {
            var source = AssetDatabase.LoadAssetAtPath<AudioClip>(
                "Assets/_Project/Audio/Sfx/External/Thunder2_Yoyodaman234_CC0.mp3");
            Assert.That(source, Is.Not.Null, "CC0 낙뢰 원본이 프로젝트에서 누락됐습니다.");
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(
                "Assets/_Project/Audio/Sfx/GeneratedWeapons/LightningStrike.wav");
            Assert.That(clip, Is.Not.Null);
            var samples = ReadMono(clip);
            var peak = samples.Max(value => Mathf.Abs(value));
            var rms = CalculateRms(samples);
            var mobileBandRms = CalculateBandRms(samples, clip.frequency, 250f, 8000f);
            Assert.That(peak, Is.GreaterThanOrEqualTo(0.82f), "근거리 낙뢰의 첫 크랙이 너무 약합니다.");
            Assert.That(rms, Is.GreaterThanOrEqualTo(0.12f),
                "낙뢰가 피크만 크고 평균 에너지가 낮아 다른 전투음에 묻힙니다.");
            Assert.That(mobileBandRms, Is.GreaterThanOrEqualTo(0.095f),
                "낙뢰의 250Hz~8kHz 에너지가 부족해 모바일 스피커에서 방전음이 사라집니다.");
        }

        [Test]
        public void SignatureEffects_HaveConsistentEffectiveLoudness()
        {
            var scene = EditorSceneManager.OpenScene(
                "Assets/_Project/Scenes/Gameplay.unity", OpenSceneMode.Single);
            var feedback = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<CombatFeedbackEmitter>(true)).Single();
            var data = new SerializedObject(feedback);
            var names = new[] { "_frostBurstClip", "_arcBeamClip", "_lightningStrikeClip" };
            var volumes = new[] { "_frostBurstVolume", "_arcVolume", "_lightningStrikeVolume" };
            var effectiveLevels = new float[names.Length];
            for (var index = 0; index < names.Length; index++)
            {
                var clip = data.FindProperty(names[index]).objectReferenceValue as AudioClip;
                Assert.That(clip, Is.Not.Null, $"{names[index]} 중요 효과음이 누락됐습니다.");
                effectiveLevels[index] = CalculateRms(ReadMono(clip)) *
                                         data.FindProperty(volumes[index]).floatValue;
            }

            var quietest = effectiveLevels.Min();
            var loudest = effectiveLevels.Max();
            var differenceDb = 20f * Mathf.Log10(loudest / Mathf.Max(0.0001f, quietest));
            Assert.That(differenceDb, Is.LessThanOrEqualTo(7f),
                "낙뢰·빙결 폭발·아크의 체감 레벨 차이가 커 한 효과음이 다른 효과음에 묻힙니다.");
        }

        [Test]
        public void UiClickStrong_HasMobileAudiblePeakAndBody()
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(
                "Assets/_Project/Audio/Sfx/GeneratedWeapons/UiClickStrong.wav");
            Assert.That(clip, Is.Not.Null);
            var samples = new float[clip.samples * clip.channels];
            Assert.That(clip.GetData(samples, 0), Is.True);
            var peak = samples.Max(value => Mathf.Abs(value));
            var rms = Mathf.Sqrt(samples.Sum(value => value * value) / samples.Length);
            Assert.That(peak, Is.GreaterThanOrEqualTo(0.85f), "UI 클릭음 피크가 너무 낮습니다.");
            Assert.That(rms, Is.GreaterThanOrEqualTo(0.14f), "UI 클릭음의 체감 에너지가 너무 낮습니다.");
        }

        /// <summary>스테레오 클립도 채널 평균 모노로 바꿔 모바일 단일 스피커 조건에 가깝게 측정한다.</summary>
        private static float[] ReadMono(AudioClip clip)
        {
            var interleaved = new float[clip.samples * clip.channels];
            Assert.That(clip.GetData(interleaved, 0), Is.True);
            var mono = new float[clip.samples];
            for (var frame = 0; frame < clip.samples; frame++)
            {
                var sum = 0f;
                for (var channel = 0; channel < clip.channels; channel++)
                    sum += interleaved[frame * clip.channels + channel];
                mono[frame] = sum / clip.channels;
            }
            return mono;
        }

        private static float CalculateRms(float[] samples) =>
            Mathf.Sqrt(samples.Sum(value => value * value) / Mathf.Max(1, samples.Length));

        /// <summary>
        /// 1차 고역·저역 필터를 연속 적용해 작은 휴대폰 스피커에서 남는 중역 에너지를 근사한다.
        /// 정밀 EQ 분석이 아니라 저역 피크만 큰 음원이 회귀하는 것을 자동으로 잡는 안전망이다.
        /// </summary>
        private static float CalculateBandRms(
            float[] samples, int sampleRate, float highPassFrequency, float lowPassFrequency)
        {
            var deltaTime = 1f / sampleRate;
            var highPassRc = 1f / (2f * Mathf.PI * highPassFrequency);
            var highPassAlpha = highPassRc / (highPassRc + deltaTime);
            var lowPassRc = 1f / (2f * Mathf.PI * lowPassFrequency);
            var lowPassAlpha = deltaTime / (lowPassRc + deltaTime);
            var previousInput = 0f;
            var highPassed = 0f;
            var lowPassed = 0f;
            double energy = 0d;
            foreach (var sample in samples)
            {
                highPassed = highPassAlpha * (highPassed + sample - previousInput);
                previousInput = sample;
                lowPassed += lowPassAlpha * (highPassed - lowPassed);
                energy += lowPassed * lowPassed;
            }
            return Mathf.Sqrt((float)(energy / Mathf.Max(1, samples.Length)));
        }
    }
}
