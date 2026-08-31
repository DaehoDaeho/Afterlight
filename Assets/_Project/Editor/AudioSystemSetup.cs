using System;
using System.Linq;
using System.Reflection;
using Afterlight.Gameplay;
using Afterlight.Combat;
using Afterlight.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Afterlight.Editor
{
    /// <summary>
    /// AudioMixer 채널과 CC0 음악·효과음을 생성하고 두 런타임 씬에 직렬화한다.
    /// Mixer 생성에만 Unity 편집기 내부 API를 반사 호출하며 런타임은 공개 API만 사용한다.
    /// </summary>
    public static class AudioSystemSetup
    {
        private const string MixerPath = "Assets/_Project/Audio/AfterlightAudio.mixer";
        private const string MainMenuScene = "Assets/_Project/Scenes/MainMenu.unity";
        private const string GameplayScene = "Assets/_Project/Scenes/Gameplay.unity";
        private const string MusicRoot = "Assets/ThirdParty/SRG774_DarkSciFiAudio/ogg/";
        private const string EffectsRoot = "Assets/ThirdParty/Kenney_SciFi_Sounds/Audio/";
        private const string GeneratedRoot = "Assets/_Project/Audio/Sfx/GeneratedWeapons/";

        [MenuItem("Afterlight/Setup Audio System")]
        public static void Setup()
        {
            EnsureFolder("Assets/_Project", "Audio");
            var mixer = CreateMixerIfMissing();
            var music = RequireGroup(mixer, "Music");
            var effects = RequireGroup(mixer, "Effects");
            var ui = RequireGroup(mixer, "UI");
            ConfigureScene(MainMenuScene, music, effects, ui);
            ConfigureScene(GameplayScene, music, effects, ui);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("AFTERLIGHT_AUDIO_OK: AudioMixer music, effects, UI and CC0 clips applied.");
        }

        private static AudioMixer CreateMixerIfMissing()
        {
            var existing = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            if (existing != null &&
                existing.FindMatchingGroups("Music").Length > 0 &&
                existing.FindMatchingGroups("Effects").Length > 0 &&
                existing.FindMatchingGroups("UI").Length > 0)
                return existing;

            if (existing != null) AssetDatabase.DeleteAsset(MixerPath);
            var controllerType = Type.GetType("UnityEditor.Audio.AudioMixerController, UnityEditor");
            if (controllerType == null)
                throw new InvalidOperationException("Unity AudioMixerController editor type was not found.");

            var factory = controllerType.GetMethod(
                "CreateMixerControllerAtPath",
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (factory == null)
                throw new MissingMethodException(controllerType.FullName, "CreateMixerControllerAtPath");
            var controller = factory.Invoke(null, new object[] { MixerPath }) as UnityEngine.Object;
            if (controller == null)
                throw new InvalidOperationException("Unity could not create the AudioMixer controller asset.");
            var createGroup = controllerType.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .FirstOrDefault(method => method.Name == "CreateNewGroup" && method.GetParameters().Length == 2);
            if (createGroup == null)
                throw new MissingMethodException(controllerType.FullName, "CreateNewGroup");

            var master = controllerType.GetProperty(
                "masterGroup", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                ?.GetValue(controller);
            var addChild = controllerType.GetMethod(
                "AddChildToParent",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (master == null || addChild == null)
                throw new MissingMethodException(controllerType.FullName, "AddChildToParent/masterGroup");
            foreach (var name in new[] { "Music", "Effects", "UI" })
            {
                var child = createGroup.Invoke(controller, new object[] { name, true });
                addChild.Invoke(controller, new[] { child, master });
            }
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(MixerPath, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
        }

        private static AudioMixerGroup RequireGroup(AudioMixer mixer, string name)
        {
            var group = mixer?.FindMatchingGroups(name).FirstOrDefault();
            return group != null
                ? group
                : throw new InvalidOperationException($"AudioMixer group was not created: {name}");
        }

        private static void ConfigureScene(
            string scenePath, AudioMixerGroup music, AudioMixerGroup effects, AudioMixerGroup ui)
        {
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            EnsureSingleAudioListener(scene);
            var serviceRoot = scene.GetRootGameObjects().First(root => root.name == "GamePersistenceController");
            var oldAudio = serviceRoot.GetComponent<GameAudioController>();
            if (oldAudio != null) UnityEngine.Object.DestroyImmediate(oldAudio);
            foreach (var source in serviceRoot.GetComponents<AudioSource>())
                UnityEngine.Object.DestroyImmediate(source);

            var controller = serviceRoot.AddComponent<GameAudioController>();
            Assign(controller, "_musicGroup", music);
            Assign(controller, "_effectsGroup", effects);
            Assign(controller, "_uiGroup", ui);
            Assign(controller, "_menuMusic", Clip(MusicRoot + "title.ogg"));
            Assign(controller, "_gameplayMusic", Clip(MusicRoot + "pulse.ogg"));
            Assign(controller, "_bossMusic", Clip(MusicRoot + "urgent.ogg"));
            Assign(controller, "_victoryClip", Clip(MusicRoot + "victory.ogg"));
            Assign(controller, "_defeatClip", Clip(MusicRoot + "transmission.ogg"));
            Assign(controller, "_levelUpClip", Clip(EffectsRoot + "forceField_001.ogg"));
            Assign(controller, "_enemyDefeatedClip", Clip(EffectsRoot + "explosionCrunch_000.ogg"));
            Assign(controller, "_playerHitClip", Clip(EffectsRoot + "impactMetal_004.ogg"));
            Assign(controller, "_experienceCollectedClip", Clip(EffectsRoot + "forceField_000.ogg"));
            Assign(controller, "_healthCollectedClip", Clip(EffectsRoot + "forceField_002.ogg"));
            Assign(controller, "_uiClickClip", Clip(GeneratedRoot + "UiClickStrong.wav"));
            AssignFloat(controller, "_effectsBaseVolume", 1f);
            AssignFloat(controller, "_uiClickVolumeScale", 1f);

            var canvas = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Canvas>(true))
                .First(item => item.name == "UIRoot");
            var oldView = canvas.GetComponent<UiAudioView>();
            if (oldView != null) UnityEngine.Object.DestroyImmediate(oldView);
            var view = canvas.gameObject.AddComponent<UiAudioView>();
            AssignArray(view, "_buttons", canvas.GetComponentsInChildren<Button>(true));

            if (scene.name == "Gameplay")
            {
                var combatSource = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<AudioSource>(true))
                    .FirstOrDefault(source => source.gameObject.name == "CombatFeedback");
                if (combatSource != null)
                {
                    combatSource.outputAudioMixerGroup = effects;
                    combatSource.playOnAwake = false;
                    combatSource.spatialBlend = 0f;
                    combatSource.volume = 1f;
                }
                var feedback = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<CombatFeedbackEmitter>(true))
                    .FirstOrDefault();
                if (feedback != null)
                {
                    AssignFloat(feedback, "_fireVolume", 0.65f);
                    AssignFloat(feedback, "_impactVolume", 0.75f);
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        /// <summary>
        /// 각 출시 씬의 메인 카메라에 정확히 하나의 AudioListener가 존재하도록 보장한다.
        /// 씬 전환 시 이전 카메라는 파괴되므로 Listener를 영구 서비스가 아닌 씬 카메라에 둔다.
        /// </summary>
        private static void EnsureSingleAudioListener(Scene scene)
        {
            var cameras = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Camera>(true))
                .ToArray();
            var mainCamera = cameras.FirstOrDefault(camera => camera.CompareTag("MainCamera")) ??
                             cameras.FirstOrDefault() ??
                             throw new InvalidOperationException($"Scene camera was not found: {scene.name}");
            foreach (var listener in scene.GetRootGameObjects()
                         .SelectMany(root => root.GetComponentsInChildren<AudioListener>(true)))
            {
                if (listener.gameObject != mainCamera.gameObject)
                    UnityEngine.Object.DestroyImmediate(listener);
            }

            if (mainCamera.GetComponent<AudioListener>() == null)
                mainCamera.gameObject.AddComponent<AudioListener>();
        }

        private static AudioClip Clip(string path) =>
            AssetDatabase.LoadAssetAtPath<AudioClip>(path) ??
            throw new InvalidOperationException($"Audio clip was not imported: {path}");

        private static void EnsureFolder(string parent, string child)
        {
            var path = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, child);
        }

        private static void Assign(UnityEngine.Object target, string property, UnityEngine.Object value)
        {
            var serialized = new SerializedObject(target);
            var field = serialized.FindProperty(property) ??
                throw new InvalidOperationException($"Missing serialized field: {property}");
            field.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>직렬화된 오디오 레벨 값을 타입 안전하게 설정한다.</summary>
        private static void AssignFloat(UnityEngine.Object target, string property, float value)
        {
            var serialized = new SerializedObject(target);
            var field = serialized.FindProperty(property) ??
                throw new InvalidOperationException($"Missing serialized field: {property}");
            field.floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssignArray(UnityEngine.Object target, string property, Button[] values)
        {
            var serialized = new SerializedObject(target);
            var field = serialized.FindProperty(property) ??
                throw new InvalidOperationException($"Missing serialized field: {property}");
            field.arraySize = values.Length;
            for (var index = 0; index < values.Length; index++)
                field.GetArrayElementAtIndex(index).objectReferenceValue = values[index];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
