using System;
using System.Collections.Generic;
using System.Linq;
using DaoTriThuc.Presentation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace DaoTriThuc.EditorTools.Art
{
    internal sealed class ArtAnimatorBuilder
    {
        private const string Folder = "Assets/_Project/Art/Animation";
        private const string RobotBase = "SK_Robot_Base";
        private const string MonsterBase = "SK_Monster_Normal";
        private const string Guard = "SK_Robot_Guard";
        private const string Breaker = "SK_Monster_Breaker";
        internal const string Flyer = "SK_Monster_Flyer";
        private const string Boss = "SK_Monster_Boss";
        private const string IsWalking = "IsWalking";
        private static readonly string[] RobotStates = { "Idle", "Attack", "Hit", "Die" };
        private static readonly string[] MonsterStates = { "Walk", "Idle", "Hit", "Die" };
        private static readonly string[] GuardStates = { "Idle", "Attack_Melee", "Block", "Hit", "Die" };
        private static readonly string[] BreakerStates = { "Walk", "Idle", "Attack_Smash", "Hit", "Die" };
        private static readonly string[] FlyerStates = { "Idle_Fly", "Attack", "Hit", "Die" };
        private static readonly string[] BossStates = { "Idle", "Walk", "Attack_Smash", "Hit", "Die" };
        private readonly AnimatorController robot;
        private readonly AnimatorController monster;

        internal ArtAnimatorBuilder()
        {
            ArtMaterials.EnsureFolder(Folder);
            robot = EnsureController("Robot", RobotBase, RobotStates, "Die", "Hit", "Attack");
            monster = EnsureController("Monster", MonsterBase, MonsterStates, "Die", "Hit");
        }

        internal RuntimeAnimatorController ForModel(string model)
        {
            if (model == Guard)
                return EnsureController("Robot", Guard, GuardStates, "Die", "Hit", "Attack_Melee", "Block");
            if (model == Breaker)
                return EnsureController("Monster", Breaker, BreakerStates, "Die", "Hit", "Attack_Smash");
            if (model == Flyer)
                return EnsureController("Flyer", Flyer, FlyerStates, "Die", "Hit", "Attack");
            if (model == Boss)
                return EnsureController("Monster", Boss, BossStates, "Die", "Hit", "Attack_Smash");

            bool isMonster = model.StartsWith("SK_Monster_", StringComparison.Ordinal);
            var template = isMonster ? monster : robot;
            if (model == (isMonster ? MonsterBase : RobotBase))
                return template;

            string family = isMonster ? "Monster" : "Robot";
            var clips = LoadClips(model, family, isMonster ? MonsterStates : RobotStates);
            // Keep each model's skin bindings and authored walk timings.
            var mappings = template.layers[0].stateMachine.states.Select(state =>
                new KeyValuePair<AnimationClip, AnimationClip>(
                    (AnimationClip)state.state.motion, clips[state.state.name])).ToList();

            string path = $"{Folder}/AC_{model.Substring(3)}.overrideController";
            var asset = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(path);
            if (asset == null)
            {
                asset = new AnimatorOverrideController(template);
                asset.ApplyOverrides(mappings);
                AssetDatabase.CreateAsset(asset, path);
            }
            else
            {
                var current = new List<KeyValuePair<AnimationClip, AnimationClip>>();
                asset.GetOverrides(current);
                if (asset.runtimeAnimatorController != template || !mappings.All(current.Contains))
                {
                    asset.runtimeAnimatorController = template;
                    asset.ApplyOverrides(mappings);
                    EditorUtility.SetDirty(asset);
                    AssetDatabase.SaveAssetIfDirty(asset);
                }
            }
            return asset;
        }

        internal static float WalkSpeed(string model) => model switch
        {
            "SK_Monster_Normal" => 1.04f,
            "SK_Monster_Fast" => 1.39f,
            "SK_Monster_Tank" => 0.65f,
            Breaker => 1f,
            Boss => 1f,
            _ => throw new ArgumentOutOfRangeException(nameof(model), model, "Missing monster walk speed.")
        };

        private static AnimatorController EnsureController(string family, string model, string[] stateNames,
            params string[] triggers)
        {
            string controllerName = model == RobotBase || model == MonsterBase ? family : model.Substring(3);
            string path = $"{Folder}/AC_{controllerName}.controller";
            var clips = LoadClips(model, family, stateNames);
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller != null)
            {
                foreach (var child in controller.layers[0].stateMachine.states)
                {
                    var state = child.state;
                    if (state.motion != clips[state.name])
                    {
                        state.motion = clips[state.name];
                        EditorUtility.SetDirty(state);
                        EditorUtility.SetDirty(controller);
                    }
                }
                AssetDatabase.SaveAssetIfDirty(controller);
                return controller;
            }

            controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            var machine = controller.layers[0].stateMachine;
            var states = new Dictionary<string, AnimatorState>();
            foreach (string name in stateNames)
            {
                var state = machine.AddState(name, new Vector3(280f, 40f + states.Count * 65f));
                state.motion = clips[name];
                states.Add(name, state);
            }
            machine.defaultState = states[stateNames[0]];
            foreach (string trigger in triggers)
                controller.AddParameter(trigger, AnimatorControllerParameterType.Trigger);

            if (states.TryGetValue("Walk", out var walk))
            {
                controller.AddParameter(new AnimatorControllerParameter
                {
                    name = CharacterAnimDefaults.WalkSpeedParameter,
                    type = AnimatorControllerParameterType.Float,
                    defaultFloat = 1f
                });
                walk.speedParameter = CharacterAnimDefaults.WalkSpeedParameter;
                walk.speedParameterActive = true;
            }

            foreach (var state in states.Values.Where(state => state.name != "Die"))
            {
                foreach (string trigger in triggers.Where(trigger => trigger != state.name))
                {
                    var transition = state.AddTransition(states[trigger]);
                    transition.hasExitTime = false;
                    transition.duration = 0f;
                    transition.AddCondition(AnimatorConditionMode.If, 0f, trigger);
                }
                if (triggers.Contains(state.name))
                {
                    var finish = state.AddTransition(machine.defaultState);
                    finish.hasExitTime = true;
                    finish.exitTime = 1f;
                    finish.duration = 0f;
                }
                EditorUtility.SetDirty(state);
            }

            if (model == Boss)
            {
                controller.AddParameter(IsWalking, AnimatorControllerParameterType.Bool);
                AddMovementTransition(states["Idle"], states["Walk"], AnimatorConditionMode.If);
                AddMovementTransition(states["Walk"], states["Idle"], AnimatorConditionMode.IfNot);
            }

            EditorUtility.SetDirty(machine);
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssetIfDirty(controller);
            return controller;
        }

        private static void AddMovementTransition(AnimatorState from, AnimatorState to, AnimatorConditionMode condition)
        {
            var transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.duration = 0f;
            transition.AddCondition(condition, 0f, IsWalking);
            EditorUtility.SetDirty(from);
        }

        private static Dictionary<string, AnimationClip> LoadClips(string model, string family, string[] stateNames)
        {
            string path = $"{ArtImportRules.ModelFolder}/Characters/{model}.fbx";
            var clips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().ToArray();
            return stateNames.ToDictionary(state => state, state => clips.Single(clip =>
                ArtImportRules.ClipName(clip.name) == $"A_{family}_{state}"));
        }
    }
}
