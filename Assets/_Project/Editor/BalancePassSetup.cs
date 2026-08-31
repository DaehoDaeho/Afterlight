using System;
using System.Collections.Generic;
using System.Linq;
using Afterlight.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Afterlight.Editor
{
    /// <summary>업그레이드 식별자 오류를 복구하고 8분 런용 최대 랭크를 일괄 적용한다.</summary>
    public static class BalancePassSetup
    {
        private const string UpgradeFolder = "Assets/_Project/Data/Upgrades";
        private const string ScenePath = "Assets/_Project/Scenes/Gameplay.unity";

        [MenuItem("Afterlight/Apply Release Balance Pass")]
        public static void Setup()
        {
            EnsurePulsePiercingUpgrade();
            EnsureFrostCoreContent();
            var maximumRanks = new Dictionary<UpgradeKind, int>
            {
                { UpgradeKind.PulseDamage, 4 }, { UpgradeKind.PulseCooling, 4 },
                { UpgradeKind.PulseProjectile, 2 }, { UpgradeKind.OrbitUnlock, 1 },
                { UpgradeKind.OrbitDamage, 4 }, { UpgradeKind.OrbitBlade, 2 },
                { UpgradeKind.OrbitSpeed, 4 }, { UpgradeKind.ArcUnlock, 1 },
                { UpgradeKind.ArcDamage, 4 }, { UpgradeKind.ArcCooling, 4 },
                { UpgradeKind.ArcChain, 5 }, { UpgradeKind.ArcShock, 1 },
                { UpgradeKind.MineUnlock, 1 }, { UpgradeKind.MineDamage, 4 },
                { UpgradeKind.MineFrequency, 4 }, { UpgradeKind.MineRadius, 4 },
                { UpgradeKind.MineCapacity, 3 }, { UpgradeKind.MineOverheat, 1 },
                { UpgradeKind.Repair, 99 }, { UpgradeKind.PulsePiercing, 3 },
                { UpgradeKind.FrostCoreUnlock, 1 }, { UpgradeKind.FrostCoreDamage, 4 },
                { UpgradeKind.FrostCoreCooling, 4 }, { UpgradeKind.FrostCoreShards, 4 }
            };

            foreach (var pair in maximumRanks)
            {
                var path = $"{UpgradeFolder}/{pair.Key}.asset";
                var definition = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(path);
                if (definition == null)
                    throw new InvalidOperationException($"Upgrade asset was not found: {path}");
                var serialized = new SerializedObject(definition);
                serialized.FindProperty("_kind").enumValueIndex = (int)pair.Key;
                serialized.FindProperty("_maximumRank").intValue = pair.Value;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(definition);
            }

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var controller = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<PlayerUpgradeController>(true))
                .First();
            var catalog = maximumRanks.Keys
                .Select(kind => AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(
                    $"{UpgradeFolder}/{kind}.asset"))
                .ToArray();
            var controllerData = new SerializedObject(controller);
            var catalogProperty = controllerData.FindProperty("_upgradeCatalog");
            catalogProperty.arraySize = catalog.Length;
            for (var index = 0; index < catalog.Length; index++)
            {
                catalogProperty.GetArrayElementAtIndex(index).objectReferenceValue = catalog[index];
            }
            controllerData.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("AFTERLIGHT_BALANCE_PASS_OK: 24 upgrade identities, ranks and scene catalog applied.");
        }

        /// <summary>신규 관통 카드를 재실행 가능한 제작 자산으로 생성하거나 갱신한다.</summary>
        private static void EnsurePulsePiercingUpgrade()
        {
            var path = $"{UpgradeFolder}/{UpgradeKind.PulsePiercing}.asset";
            var definition = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(path);
            if (definition == null)
            {
                definition = ScriptableObject.CreateInstance<UpgradeDefinition>();
                definition.name = UpgradeKind.PulsePiercing.ToString();
                AssetDatabase.CreateAsset(definition, path);
            }

            var serialized = new SerializedObject(definition);
            serialized.FindProperty("_kind").enumValueIndex = (int)UpgradeKind.PulsePiercing;
            serialized.FindProperty("_title").stringValue = "PENETRATION ARRAY";
            serialized.FindProperty("_description").stringValue =
                "Pulse Needle pierces 1 additional enemy (maximum 3)";
            serialized.FindProperty("_value").floatValue = 1f;
            serialized.FindProperty("_weight").floatValue = 0.85f;
            serialized.FindProperty("_maximumRank").intValue = 3;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);
        }

        /// <summary>빙결 코어 프리팹·강화 자산·씬 참조를 재실행 가능하게 구성한다.</summary>
        private static void EnsureFrostCoreContent()
        {
            EnsureUpgrade(UpgradeKind.FrostCoreUnlock, "CRYO CORE", "Unlocks a traveling core that releases freezing shards", 1f, 0.7f, 1);
            EnsureUpgrade(UpgradeKind.FrostCoreDamage, "CRYO AMPLIFIER", "Cryo Core shard damage +3", 3f, 0.85f, 4);
            EnsureUpgrade(UpgradeKind.FrostCoreCooling, "CRYO COOLING", "Cryo Core firing interval -15%", 0.85f, 0.8f, 4);
            EnsureUpgrade(UpgradeKind.FrostCoreShards, "SHARD ARRAY", "Cryo Core attacks 1 additional target (maximum 7)", 1f, 0.8f, 4);

            const string prefabPath = "Assets/_Project/Prefabs/Combat/FrostCore.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<Afterlight.Combat.FrostCoreActor>(prefabPath);
            if (prefab == null)
            {
                // 적 에너지탄의 원형 실루엣만 재사용하고 청록색·크기·동작은 별도로 설정한다.
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/_Project/Prefabs/Combat/EnemyEnergyProjectile.prefab");
                var sourceRenderer = source.GetComponent<SpriteRenderer>();
                var root = new GameObject("FrostCore");
                root.transform.localScale = Vector3.one * 0.72f;
                var renderer = root.AddComponent<SpriteRenderer>();
                renderer.sprite = sourceRenderer.sprite;
                renderer.sharedMaterial = sourceRenderer.sharedMaterial;
                renderer.sortingOrder = 11;
                renderer.color = new Color(0.45f, 0.95f, 1f, 1f);
                var actor = root.AddComponent<Afterlight.Combat.FrostCoreActor>();
                var actorData = new SerializedObject(actor);
                actorData.FindProperty("_renderer").objectReferenceValue = renderer;
                actorData.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                UnityEngine.Object.DestroyImmediate(root);
            }

            // 기존에 생성된 프리팹도 반복 실행 시 원형 냉기 코어 외형으로 보정한다.
            var visualSource = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Project/Prefabs/Combat/EnemyEnergyProjectile.prefab");
            var coreAsset = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            coreAsset.transform.localScale = Vector3.one * 0.42f;
            var coreRenderer = coreAsset.GetComponent<SpriteRenderer>();
            coreRenderer.sprite = visualSource.GetComponent<SpriteRenderer>().sprite;
            coreRenderer.color = new Color(0.45f, 0.95f, 1f, 1f);
            EditorUtility.SetDirty(coreRenderer);
            EditorUtility.SetDirty(coreAsset.transform);

            const string shardPrefabPath = "Assets/_Project/Prefabs/Combat/FrostShard.prefab";
            var shardPrefab = AssetDatabase.LoadAssetAtPath<Afterlight.Combat.FrostShardActor>(shardPrefabPath);
            if (shardPrefab == null)
            {
                var shardRoot = new GameObject("FrostShard");
                shardRoot.transform.localScale = new Vector3(0.16f, 0.34f, 1f);
                var shardRenderer = shardRoot.AddComponent<SpriteRenderer>();
                shardRenderer.sprite = visualSource.GetComponent<SpriteRenderer>().sprite;
                shardRenderer.sharedMaterial = visualSource.GetComponent<SpriteRenderer>().sharedMaterial;
                shardRenderer.sortingOrder = 12;
                shardRenderer.color = new Color(0.7f, 1f, 1f, 1f);
                var collider = shardRoot.AddComponent<CircleCollider2D>();
                collider.isTrigger = true;
                collider.radius = 0.28f;
                shardRoot.AddComponent<Afterlight.Combat.FrostShardActor>();
                PrefabUtility.SaveAsPrefabAsset(shardRoot, shardPrefabPath);
                UnityEngine.Object.DestroyImmediate(shardRoot);
            }

            // 씬이 이미 열려 있지 않아도 안전하게 참조를 연결할 수 있도록 직접 연다.
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var player = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Afterlight.Combat.PulseNeedleWeapon>(true))
                .First().gameObject;
            var weapon = player.GetComponent<Afterlight.Combat.FrostCoreWeapon>() ??
                         player.AddComponent<Afterlight.Combat.FrostCoreWeapon>();
            var targetRegistry = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Afterlight.Combat.EnemyTargetRegistry>(true)).First();
            var feedback = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Afterlight.Combat.CombatFeedbackEmitter>(true)).First();

            // 기존 무기 중 효과음 참조가 빠진 오비트와 아크에도 동일한 전투 피드백 서비스를 주입한다.
            var orbit = player.GetComponent<Afterlight.Combat.OrbitCutterWeapon>();
            var orbitData = new SerializedObject(orbit);
            orbitData.FindProperty("_feedback").objectReferenceValue = feedback;
            orbitData.ApplyModifiedPropertiesWithoutUndo();
            var arc = player.GetComponent<Afterlight.Combat.ArcRelayWeapon>();
            var arcData = new SerializedObject(arc);
            arcData.FindProperty("_feedback").objectReferenceValue = feedback;
            arcData.ApplyModifiedPropertiesWithoutUndo();
            prefab = AssetDatabase.LoadAssetAtPath<Afterlight.Combat.FrostCoreActor>(prefabPath);
            var weaponData = new SerializedObject(weapon);
            weaponData.FindProperty("_targets").objectReferenceValue = targetRegistry;
            weaponData.FindProperty("_corePrefab").objectReferenceValue = prefab;
            weaponData.FindProperty("_shardPrefab").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<Afterlight.Combat.FrostShardActor>(shardPrefabPath);
            weaponData.FindProperty("_feedback").objectReferenceValue = feedback;
            weaponData.ApplyModifiedPropertiesWithoutUndo();

            var controller = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<PlayerUpgradeController>(true)).First();
            var controllerData = new SerializedObject(controller);
            controllerData.FindProperty("_frostCore").objectReferenceValue = weapon;
            controllerData.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void EnsureUpgrade(
            UpgradeKind kind, string title, string description, float value, float weight, int maximumRank)
        {
            var path = $"{UpgradeFolder}/{kind}.asset";
            var definition = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(path);
            if (definition == null)
            {
                definition = ScriptableObject.CreateInstance<UpgradeDefinition>();
                definition.name = kind.ToString();
                AssetDatabase.CreateAsset(definition, path);
            }

            var data = new SerializedObject(definition);
            data.FindProperty("_kind").enumValueIndex = (int)kind;
            data.FindProperty("_title").stringValue = title;
            data.FindProperty("_description").stringValue = description;
            data.FindProperty("_value").floatValue = value;
            data.FindProperty("_weight").floatValue = weight;
            data.FindProperty("_maximumRank").intValue = maximumRank;
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);
        }
    }
}
