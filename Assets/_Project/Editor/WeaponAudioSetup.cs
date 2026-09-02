using System;
using System.IO;
using System.Linq;
using Afterlight.Combat;
using Afterlight.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Afterlight.Editor
{
    /// <summary>
    /// 무기 동작에 맞춘 저작권 제약 없는 전용 PCM 효과음을 생성하고 Gameplay 씬에 연결한다.
    /// 외부 CC0 원음을 사용하는 효과음도 항상 같은 구간과 믹싱 값을 사용해 반복 생성 결과가 일정하다.
    /// </summary>
    public static class WeaponAudioSetup
    {
        private const int SampleRate = 44100;
        private const string AudioFolder = "Assets/_Project/Audio/Sfx/GeneratedWeapons";
        private const string LightningSourcePath =
            "Assets/_Project/Audio/Sfx/External/Thunder2_Yoyodaman234_CC0.mp3";
        private const string FrostArrowSourcePath =
            "Assets/_Project/Audio/Sfx/External/IceMagic_CC0/IceMagicArrow_lotteria001_CC0.mp3";
        private const string FrostFlyBySourcePath =
            "Assets/_Project/Audio/Sfx/External/IceArrowLayers_CC0/ArrowsFlyBy_DigPro120_CC0.mp3";
        private const string FrostWhooshSourcePath =
            "Assets/_Project/Audio/Sfx/External/IceArrowLayers_CC0/StickReverseWhooshes_Sadiquecat_CC0.mp3";
        private const string FrostAirSourcePath =
            "Assets/_Project/Audio/Sfx/External/IceArrowLayers_CC0/SoftSwishAirRelease_mbezzola_CC0.mp3";
        private const string PulseImpactSourcePath =
            "Assets/ThirdParty/Kenney_SciFi_Sounds/Audio/impactMetal_000.ogg";
        private const string MineExplosionSourcePath =
            "Assets/ThirdParty/Kenney_SciFi_Sounds/Audio/explosionCrunch_002.ogg";
        private const string FrostImpactSourcePath =
            "Assets/_Project/Audio/Sfx/External/IceShatters_CC0/LedasLuzta5.ogg";
        private const string DeathShardImpactSourcePath =
            "Assets/_Project/Audio/Sfx/External/IceShatters_CC0/LedasLuzta33.ogg";
        private const string ScenePath = "Assets/_Project/Scenes/Gameplay.unity";

        [MenuItem("Afterlight/Audio/Generate Weapon SFX")]
        public static void Setup()
        {
            Directory.CreateDirectory(AudioFolder);
            Write("ArcBeam", 0.58f, ArcBeam);
            Write("OrbitSlice", 0.16f, OrbitSlice);
            Write("FrostLaunch", 0.52f, FrostLaunch);
            Write("DeathShardLaunch", 0.26f, DeathShardLaunch);
            Write("UiClickStrong", 0.13f, UiClickStrong);
            AssetDatabase.Refresh();
            WriteFrostEffectsFromCc0Sources();
            WriteLightningFromCc0Source();
            AssetDatabase.Refresh();

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var feedback = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<CombatFeedbackEmitter>(true)).First();
            var sources = feedback.GetComponents<AudioSource>();
            var signatureSource = sources.FirstOrDefault() ?? feedback.gameObject.AddComponent<AudioSource>();
            var repeatSource = sources.Skip(1).FirstOrDefault() ??
                               feedback.gameObject.AddComponent<AudioSource>();
            ConfigureWeaponSource(signatureSource, signatureSource.outputAudioMixerGroup, 36);
            ConfigureWeaponSource(repeatSource, signatureSource.outputAudioMixerGroup, 184);
            var data = new SerializedObject(feedback);
            data.FindProperty("_signatureAudioSource").objectReferenceValue = signatureSource;
            data.FindProperty("_repeatAudioSource").objectReferenceValue = repeatSource;
            Assign(data, "_arcBeamClip", "ArcBeam");
            Assign(data, "_orbitHitClip", "OrbitSlice");
            AssignAsset(data, "_impactClip", PulseImpactSourcePath);
            AssignAsset(data, "_mineExplosionClip", MineExplosionSourcePath);
            Assign(data, "_frostLaunchClip", "FrostLaunch");
            AssignAsset(data, "_frostImpactClip", FrostImpactSourcePath);
            Assign(data, "_frostVolleyClip", "FrostVolley");
            Assign(data, "_frostBurstClip", "FrostBurst");
            Assign(data, "_deathShardLaunchClip", "DeathShardLaunch");
            AssignAsset(data, "_deathShardImpactClip", DeathShardImpactSourcePath);
            Assign(data, "_lightningStrikeClip", "LightningStrike");
            SetVolume(data, "_frostBurstVolume", 0.92f);
            SetVolume(data, "_frostVolleyVolume", 0.48f);
            SetVolume(data, "_lightningStrikeVolume", 0.86f);
            SetVolume(data, "_impactVolume", 0.48f);
            SetVolume(data, "_mineExplosionVolume", 0.34f);
            SetVolume(data, "_frostImpactVolume", 0.32f);
            SetVolume(data, "_deathShardImpactVolume", 0.26f);
            data.FindProperty("_impactSoundInterval").floatValue = 0.055f;
            data.ApplyModifiedPropertiesWithoutUndo();
            EnsureMasterLimiter(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            // 메뉴에서 프로젝트를 직접 실행해도 최종 출력 보호가 동일하게 동작해야 한다.
            var menuScene = EditorSceneManager.OpenScene(
                "Assets/_Project/Scenes/MainMenu.unity", OpenSceneMode.Single);
            EnsureMasterLimiter(menuScene);
            EditorSceneManager.MarkSceneDirty(menuScene);
            EditorSceneManager.SaveScene(menuScene);
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
            Debug.Log("AFTERLIGHT_WEAPON_AUDIO_OK: dedicated weapon clips generated and assigned.");
        }

        private static void Assign(SerializedObject data, string property, string file) =>
            data.FindProperty(property).objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/{file}.wav");

        /// <summary>검증된 무료 원본을 직접 연결해 불필요한 재합성 없이 본래의 질감을 보존한다.</summary>
        private static void AssignAsset(SerializedObject data, string property, string assetPath)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
            if (clip == null)
                throw new InvalidOperationException($"Required audio asset is missing: {assetPath}");
            data.FindProperty(property).objectReferenceValue = clip;
        }

        /// <summary>씬에 남아 있는 과거 음량 오버라이드를 의도한 믹싱 값으로 갱신한다.</summary>
        private static void SetVolume(SerializedObject data, string property, float value) =>
            data.FindProperty(property).floatValue = value;

        /// <summary>
        /// 중요음과 반복음은 같은 Effects 믹서로 보내되 Unity 음성 우선순위를 다르게 설정한다.
        /// 실제 음성 예산이 찼을 때 숫자가 큰 반복음부터 가상화되어 낙뢰·빙결 폭발이 보존된다.
        /// </summary>
        private static void ConfigureWeaponSource(
            AudioSource source, UnityEngine.Audio.AudioMixerGroup group, int priority)
        {
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            source.volume = 1f;
            source.pitch = 1f;
            source.priority = priority;
            source.outputAudioMixerGroup = group;
        }

        /// <summary>
        /// 씬의 유일한 AudioListener에 최종 피크 보호기를 사전 배치한다.
        /// Resources.Load나 런타임 검색에 의존하지 않고 빌드된 씬 직렬화 상태를 그대로 사용한다.
        /// </summary>
        private static void EnsureMasterLimiter(Scene scene)
        {
            var listeners = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<AudioListener>(true)).ToArray();
            if (listeners.Length != 1)
                throw new InvalidOperationException(
                    $"Scene {scene.name} must contain exactly one AudioListener, found {listeners.Length}.");
            var limiter = listeners[0].GetComponent<MasterAudioLimiter>() ??
                          listeners[0].gameObject.AddComponent<MasterAudioLimiter>();
            var limiterData = new SerializedObject(limiter);
            limiterData.FindProperty("_ceiling").floatValue = 0.89f;
            limiterData.FindProperty("_releaseDuration").floatValue = 0.08f;
            limiterData.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Write(string name, float duration, Func<float, int, float> generator)
        {
            var count = Mathf.CeilToInt(duration * SampleRate);
            var samples = new short[count];
            for (var index = 0; index < count; index++)
            {
                var value = Mathf.Clamp(generator(index / (float)SampleRate, index), -0.92f, 0.92f);
                samples[index] = (short)(value * short.MaxValue);
            }
            File.WriteAllBytes($"{AudioFolder}/{name}.wav", BuildWave(samples));
        }

        /// <summary>
        /// 실제 근거리 낙뢰 CC0 녹음에서 가장 강한 크랙을 찾아 짧은 시간차로 세 번 배치한다.
        /// 원음의 중고역 방전음을 강조하고 긴 저역 잔향은 줄여 작은 모바일 스피커에서도
        /// '파-파-팍' 하는 연속 스파크가 들리게 한다. 합성 노이즈나 전자음을 추가하지 않는다.
        /// </summary>
        private static void WriteLightningFromCc0Source()
        {
            var source = AssetDatabase.LoadAssetAtPath<AudioClip>(LightningSourcePath);
            if (source == null)
                throw new InvalidOperationException($"CC0 lightning source is missing: {LightningSourcePath}");

            source.LoadAudioData();
            var interleaved = new float[source.samples * source.channels];
            if (!source.GetData(interleaved, 0))
                throw new InvalidOperationException("Could not decode the CC0 lightning source clip.");

            var mono = new float[source.samples];
            var strongestFrame = 0;
            var strongestValue = 0f;
            for (var frame = 0; frame < source.samples; frame++)
            {
                var sum = 0f;
                for (var channel = 0; channel < source.channels; channel++)
                    sum += interleaved[frame * source.channels + channel];
                mono[frame] = sum / source.channels;
                var magnitude = Mathf.Abs(mono[frame]);
                if (magnitude > strongestValue)
                {
                    strongestValue = magnitude;
                    strongestFrame = frame;
                }
            }

            const float outputDuration = 0.64f;
            var mix = new float[Mathf.RoundToInt(outputDuration * SampleRate)];
            var strongestTime = strongestFrame / (float)source.frequency;
            var crackStart = Mathf.Max(0f, strongestTime - 0.014f);

            // 첫 타격은 가장 크고, 뒤의 두 방전은 조금씩 짧고 작게 배치해 한 번의 둔한 천둥이
            // 아니라 전기가 연속으로 갈라지는 리듬을 만든다.
            MixSegment(mix, 0f, mono, source.frequency, crackStart, 0.15f, 1.03f, 0.88f);
            MixSegment(mix, 0.052f, mono, source.frequency, crackStart, 0.13f, 1.12f, 0.68f);
            MixSegment(mix, 0.118f, mono, source.frequency, crackStart, 0.14f, 0.96f, 0.58f);
            MixSegment(mix, 0f, mono, source.frequency, crackStart, 0.58f, 1f, 0.28f);

            // 260Hz 아래의 긴 럼블은 약하게 남기고, 실제 원음에 들어 있는 중고역 크랙을
            // 소프트 컴프레션해 피크뿐 아니라 짧은 평균 에너지까지 확보한다.
            var lowPass = 0f;
            var lowPassAlpha = 1f - Mathf.Exp(-2f * Mathf.PI * 260f / SampleRate);
            for (var index = 0; index < mix.Length; index++)
            {
                lowPass += lowPassAlpha * (mix[index] - lowPass);
                var highPassed = mix[index] - lowPass;
                var emphasized = mix[index] * 0.42f + highPassed * 1.5f;
                mix[index] = (float)Math.Tanh(emphasized * 1.7f);
            }

            WriteNormalizedMix("LightningStrike", mix, 0.89f, 0.002f, 0.1f);
        }

        /// <summary>
        /// 이동 중 방사는 실제 Ice Magic Arrow의 밝은 발사 구간에 짧은 발사체 후시를 더한다.
        /// 마지막 방사는 실제 다발 화살 비행 원음과 아이스 애로 원음을 시간차로 겹쳐 여러 얼음 화살이
        /// 부채처럼 빠르게 펼쳐지는 '촤라락' 리듬을 만든다. 파쇄음·금속음·합성 노이즈는 사용하지 않는다.
        /// </summary>
        private static void WriteFrostEffectsFromCc0Sources()
        {
            var arrowClip = LoadRequiredClip(FrostArrowSourcePath, "ice arrow");
            var flyByClip = LoadRequiredClip(FrostFlyBySourcePath, "arrow fly-by");
            var whooshClip = LoadRequiredClip(FrostWhooshSourcePath, "projectile whoosh");
            var airClip = LoadRequiredClip(FrostAirSourcePath, "cold air swish");
            var arrow = DecodeMono(arrowClip, "ice arrow");
            var flyBy = DecodeMono(flyByClip, "arrow fly-by");
            var whoosh = DecodeMono(whooshClip, "projectile whoosh");
            var air = DecodeMono(airClip, "cold air swish");

            // 원음 앞부분에서 가장 또렷한 발사 트랜지언트를 잡는다. 충돌·잔향 구간은 배제한다.
            var searchEnd = Mathf.Min(arrow.Length, Mathf.RoundToInt(arrowClip.frequency * 1.05f));
            var arrowPeakFrame = FindStrongestFrame(arrow, 0, searchEnd);
            var arrowStartTime = Mathf.Max(0f,
                arrowPeakFrame / (float)arrowClip.frequency - 0.032f);

            var whooshStartTime = FindLoudestWindowStart(whoosh, whooshClip.frequency, 0.17f);
            var flyByStartTime = FindLoudestWindowStart(flyBy, flyByClip.frequency, 0.62f);
            var airStartTime = FindLoudestWindowStart(air, airClip.frequency, 0.52f);

            WriteFrostVolley(arrow, arrowClip.frequency, arrowStartTime,
                whoosh, whooshClip.frequency, whooshStartTime);
            WriteFrostBurst(arrow, arrowClip.frequency, arrowStartTime,
                flyBy, flyByClip.frequency, flyByStartTime,
                whoosh, whooshClip.frequency, whooshStartTime,
                air, airClip.frequency, airStartTime);
        }

        /// <summary>필수 외부 원음을 읽고, 누락 시 잘못된 무음 파일을 생성하지 않도록 즉시 중단한다.</summary>
        private static AudioClip LoadRequiredClip(string path, string description)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null)
                throw new InvalidOperationException($"CC0 {description} source is missing: {path}");
            return clip;
        }

        /// <summary>
        /// 이동 중 한 번의 방사는 짧고 밝아야 하므로 날카로운 스위시를 주성분으로 사용한다.
        /// 아이스 애로 원음은 냉기 질감만 보태며, 0.22초 반복 주기와 겹쳐 소리가 뭉개지지 않게 한다.
        /// </summary>
        private static void WriteFrostVolley(float[] arrow, int arrowRate, float arrowStartTime,
            float[] whoosh, int whooshRate, float whooshStartTime)
        {
            const float duration = 0.19f;
            var mix = new float[Mathf.RoundToInt(duration * SampleRate)];
            MixSegment(mix, 0f, whoosh, whooshRate, whooshStartTime,
                0.17f, 1.08f, 0.58f);
            MixSegment(mix, 0.004f, arrow, arrowRate, arrowStartTime,
                0.15f, 1.12f, 0.78f);
            WriteNormalizedMix("FrostVolley", mix, 0.88f, 0.003f, 0.04f);
        }

        /// <summary>
        /// 마지막 방사는 실제 여러 화살의 비행음을 주성분으로 쓰고, 여섯 번의 아이스 애로 발사음을
        /// 시간차로 배치한다. 자연 공기층은 냉기 바람의 폭만 보태므로 전자음이나 파쇄음으로 들리지 않는다.
        /// </summary>
        private static void WriteFrostBurst(float[] arrow, int arrowRate, float arrowStartTime,
            float[] flyBy, int flyByRate, float flyByStartTime,
            float[] whoosh, int whooshRate, float whooshStartTime,
            float[] air, int airRate, float airStartTime)
        {
            const float duration = 0.70f;
            var mix = new float[Mathf.RoundToInt(duration * SampleRate)];
            var arrowOffsets = new[] { 0f, 0.075f, 0.155f, 0.235f, 0.325f, 0.405f };
            var arrowSpeeds = new[] { 1.06f, 1.14f, 0.98f, 1.20f, 1.10f, 1.02f };

            // 다발 화살 원음이 실제 화살의 물리적 비행감을 담당하고, 공기층은 낮은 비율로만 보강한다.
            MixSegment(mix, 0f, flyBy, flyByRate, flyByStartTime,
                0.62f, 1.02f, 0.84f);
            MixSegment(mix, 0.015f, air, airRate, airStartTime,
                0.52f, 0.94f, 0.18f);

            for (var index = 0; index < arrowOffsets.Length; index++)
            {
                MixSegment(mix, arrowOffsets[index], arrow, arrowRate, arrowStartTime,
                    0.15f, arrowSpeeds[index], 0.32f);
            }

            // 세 번의 짧은 발사체 후시는 부채꼴이 좌우로 펼쳐지는 리듬을 더 분명히 만든다.
            MixSegment(mix, 0.025f, whoosh, whooshRate, whooshStartTime, 0.17f, 1.12f, 0.24f);
            MixSegment(mix, 0.205f, whoosh, whooshRate, whooshStartTime, 0.17f, 1.02f, 0.21f);
            MixSegment(mix, 0.385f, whoosh, whooshRate, whooshStartTime, 0.17f, 0.95f, 0.18f);

            WriteNormalizedMix("FrostBurst", mix, 0.90f, 0.004f, 0.11f);
        }

        /// <summary>
        /// 서로 다른 샘플레이트의 외부 원음을 출력 버퍼에 선형 보간해 더한다.
        /// 소스별 피크를 먼저 맞춰 파일 자체의 음량 차이가 결과 음색을 지배하지 않게 한다.
        /// </summary>
        private static void MixSegment(float[] destination, float destinationStart,
            float[] source, int sourceRate, float sourceStart, float sourceDuration,
            float playbackSpeed, float gain)
        {
            var sourcePeak = GetPeak(source);
            var outputDuration = sourceDuration / Mathf.Max(0.01f, playbackSpeed);
            var outputStart = Mathf.RoundToInt(destinationStart * SampleRate);
            var outputCount = Mathf.RoundToInt(outputDuration * SampleRate);
            for (var localIndex = 0; localIndex < outputCount; localIndex++)
            {
                var destinationIndex = outputStart + localIndex;
                if (destinationIndex < 0 || destinationIndex >= destination.Length)
                    continue;

                var localTime = localIndex / (float)SampleRate;
                var sourceTime = sourceStart + localTime * playbackSpeed;
                var fadeIn = Mathf.Clamp01(localTime / 0.003f);
                var fadeOut = Mathf.Clamp01((outputDuration - localTime) / 0.035f);
                destination[destinationIndex] += SampleLinear(source, sourceRate, sourceTime) /
                    sourcePeak * gain * fadeIn * fadeOut;
            }
        }

        /// <summary>원음의 임의 시점을 선형 보간해 재생 속도 변경 시 계단 잡음을 줄인다.</summary>
        private static float SampleLinear(float[] source, int sourceRate, float time)
        {
            var position = Mathf.Clamp(time * sourceRate, 0f, source.Length - 1f);
            var lower = Mathf.FloorToInt(position);
            var upper = Mathf.Min(lower + 1, source.Length - 1);
            return Mathf.Lerp(source[lower], source[upper], position - lower);
        }

        /// <summary>완성된 믹스를 목표 피크로 정규화하고 시작·끝 클릭을 방지한 PCM WAV로 저장한다.</summary>
        private static void WriteNormalizedMix(string name, float[] mix, float targetPeak,
            float fadeInDuration, float fadeOutDuration)
        {
            var peak = GetPeak(mix);
            var duration = mix.Length / (float)SampleRate;
            var pcm = new short[mix.Length];
            for (var index = 0; index < mix.Length; index++)
            {
                var time = index / (float)SampleRate;
                var fadeIn = Mathf.Clamp01(time / fadeInDuration);
                var fadeOut = Mathf.Clamp01((duration - time) / fadeOutDuration);
                var value = Mathf.Clamp(mix[index] / peak * targetPeak * fadeIn * fadeOut,
                    -0.92f, 0.92f);
                pcm[index] = (short)(value * short.MaxValue);
            }
            File.WriteAllBytes($"{AudioFolder}/{name}.wav", BuildWave(pcm));
        }

        private static float GetPeak(float[] samples)
        {
            var peak = samples.Max(sample => Mathf.Abs(sample));
            return Mathf.Max(0.001f, peak);
        }

        /// <summary>
        /// 긴 외부 녹음에서 지정 길이 동안 에너지가 가장 높은 연속 구간을 찾는다.
        /// 파일마다 앞의 무음 길이가 달라도 실제 화살·공기 소리가 있는 구간을 안정적으로 선택한다.
        /// </summary>
        private static float FindLoudestWindowStart(float[] samples, int sampleRate, float duration)
        {
            var windowSize = Mathf.Clamp(Mathf.RoundToInt(duration * sampleRate), 1, samples.Length);
            double energy = 0d;
            for (var index = 0; index < windowSize; index++)
                energy += samples[index] * samples[index];

            var bestEnergy = energy;
            var bestStart = 0;
            for (var end = windowSize; end < samples.Length; end++)
            {
                energy += samples[end] * samples[end];
                var leaving = samples[end - windowSize];
                energy -= leaving * leaving;
                if (energy <= bestEnergy)
                    continue;
                bestEnergy = energy;
                bestStart = end - windowSize + 1;
            }

            return bestStart / (float)sampleRate;
        }

        private static float[] DecodeMono(AudioClip source, string description)
        {
            source.LoadAudioData();
            var interleaved = new float[source.samples * source.channels];
            if (!source.GetData(interleaved, 0))
                throw new InvalidOperationException($"Could not decode the CC0 {description} source clip.");

            var mono = new float[source.samples];
            for (var frame = 0; frame < source.samples; frame++)
            {
                var sum = 0f;
                for (var channel = 0; channel < source.channels; channel++)
                    sum += interleaved[frame * source.channels + channel];
                mono[frame] = sum / source.channels;
            }
            return mono;
        }

        private static int FindStrongestFrame(float[] samples, int start, int end)
        {
            var strongestFrame = Mathf.Clamp(start, 0, samples.Length - 1);
            var strongestValue = 0f;
            for (var index = Mathf.Max(0, start); index < Mathf.Min(samples.Length, end); index++)
            {
                var magnitude = Mathf.Abs(samples[index]);
                if (magnitude <= strongestValue) continue;
                strongestValue = magnitude;
                strongestFrame = index;
            }
            return strongestFrame;
        }

        private static float ArcBeam(float t, int i)
        {
            var attack = Mathf.Clamp01(t / 0.018f);
            var release = Mathf.Clamp01((0.58f - t) / 0.14f);
            var sweep = 170f + 980f * t / 0.58f;
            var beam = Mathf.Sin(2f * Mathf.PI * sweep * t) * 0.34f;
            var hum = Mathf.Sin(2f * Mathf.PI * 92f * t) * 0.22f;
            var crackle = Noise(i * 19 + 7) * (0.10f + 0.08f * Mathf.Sin(t * 71f));
            return (beam + hum + crackle) * attack * release;
        }

        private static float OrbitSlice(float t, int i)
        {
            var envelope = Mathf.Exp(-t * 25f);
            var metal = Mathf.Sin(2f * Mathf.PI * 1180f * t) * 0.38f +
                        Mathf.Sin(2f * Mathf.PI * 1840f * t) * 0.2f;
            return (metal + Noise(i + 31) * 0.18f) * envelope;
        }

        private static float MineBlast(float t, int i)
        {
            var envelope = Mathf.Exp(-t * 6.2f);
            var body = Mathf.Sin(2f * Mathf.PI * (78f - 42f * t) * t) * 0.48f;
            return (body + Noise(i * 5 + 101) * 0.38f * Mathf.Exp(-t * 9f)) * envelope;
        }

        private static float FrostLaunch(float t, int i)
        {
            // 두꺼운 상승 에너지와 넓은 바람층 위에 작은 결정 반짝임만 얹어 금속성을 피한다.
            var progress = Mathf.Clamp01(t / 0.52f);
            var attack = Mathf.Clamp01(t / 0.035f);
            var release = Mathf.Clamp01((0.52f - t) / 0.16f);
            var energy = Mathf.Sin(2f * Mathf.PI * (150f + 360f * progress) * t) * 0.38f;
            var sub = Mathf.Sin(2f * Mathf.PI * 74f * t) * 0.2f;
            var whoosh = (Noise(i * 3 + 211) + Noise(i * 17 + 97)) * 0.12f * progress;
            var sparkle = Mathf.Sin(2f * Mathf.PI * (1120f + 420f * progress) * t) * 0.08f;
            return (energy + sub + whoosh + sparkle) * attack * release;
        }

        private static float FrostImpact(float t, int i)
        {
            // 얇은 종소리 대신 짧은 파쇄 노이즈와 둔한 충격을 결합한다.
            var crack = Noise(i * 23 + 401) * 0.42f * Mathf.Exp(-t * 31f);
            var body = Mathf.Sin(2f * Mathf.PI * 185f * t) * 0.34f * Mathf.Exp(-t * 24f);
            var ice = Mathf.Sin(2f * Mathf.PI * 1680f * t) * 0.12f * Mathf.Exp(-t * 38f);
            return crack + body + ice;
        }

        private static float DeathShardLaunch(float t, int i)
        {
            // 짧은 껍질 파열 뒤 세 갈래 파편이 퍼지는 상승성 마찰음을 결합한다.
            var crack = Noise(i * 31 + 1709) * 0.42f * Mathf.Exp(-t * 34f);
            var progress = Mathf.Clamp01(t / 0.26f);
            var spray = Mathf.Sin(2f * Mathf.PI * (620f + 1250f * progress) * t) *
                        0.28f * Mathf.Clamp01((0.26f - t) / 0.19f);
            var body = Mathf.Sin(2f * Mathf.PI * 210f * t) * 0.22f * Mathf.Exp(-t * 16f);
            return crack + spray + body;
        }

        private static float DeathShardImpact(float t, int i)
        {
            // 금속성 대신 결정 파편이 부서지는 얇은 노이즈와 짧은 육중함을 사용한다.
            var splinter = Noise(i * 43 + 2203) * 0.36f * Mathf.Exp(-t * 36f);
            var snap = Mathf.Sin(2f * Mathf.PI * 920f * t) * 0.18f * Mathf.Exp(-t * 32f);
            var body = Mathf.Sin(2f * Mathf.PI * 165f * t) * 0.25f * Mathf.Exp(-t * 27f);
            return splinter + snap + body;
        }

        /// <summary>작은 모바일 스피커에서도 묻히지 않는 짧고 높은 피크의 UI 확인음이다.</summary>
        private static float UiClickStrong(float t, int i)
        {
            var progress = Mathf.Clamp01(t / 0.13f);
            var envelope = Mathf.Exp(-t * 28f) * Mathf.Clamp01((0.13f - t) / 0.025f);
            var frequency = Mathf.Lerp(760f, 330f, progress);
            var body = Mathf.Sin(2f * Mathf.PI * frequency * t) * 0.76f;
            var transient = Noise(i * 29 + 8801) * 0.48f * Mathf.Exp(-t * 85f);
            return body * envelope + transient;
        }

        private static float Pulse(float time, float center, float width)
        {
            var normalized = (time - center) / Mathf.Max(0.0001f, width);
            return Mathf.Exp(-normalized * normalized);
        }

        private static float Noise(int seed)
        {
            unchecked
            {
                var value = (uint)seed;
                value ^= value << 13;
                value ^= value >> 17;
                value ^= value << 5;
                return value / (float)uint.MaxValue * 2f - 1f;
            }
        }

        private static byte[] BuildWave(short[] samples, int sampleRate = SampleRate)
        {
            using var stream = new MemoryStream(44 + samples.Length * sizeof(short));
            using var writer = new BinaryWriter(stream);
            writer.Write(new[] { 'R', 'I', 'F', 'F' });
            writer.Write(36 + samples.Length * sizeof(short));
            writer.Write(new[] { 'W', 'A', 'V', 'E' });
            writer.Write(new[] { 'f', 'm', 't', ' ' });
            writer.Write(16); writer.Write((short)1); writer.Write((short)1);
            writer.Write(sampleRate); writer.Write(sampleRate * sizeof(short));
            writer.Write((short)sizeof(short)); writer.Write((short)16);
            writer.Write(new[] { 'd', 'a', 't', 'a' });
            writer.Write(samples.Length * sizeof(short));
            foreach (var sample in samples) writer.Write(sample);
            return stream.ToArray();
        }
    }
}
