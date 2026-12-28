using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Parameters = LocomotionAnimatorController;
using Locomotion = System.ValueTuple<UnityEditor.Animations.AnimatorState, int, bool>;

public static class CharacterMotionBuilder
{
    private const string AnimationRoot = "Assets/Animations";
    private const string ResourceFolder = AnimationRoot + "/Resources";
    private const string ControllerPath = ResourceFolder + "/CharacterMotion.controller";
    private const float ActionYaw = -9f;
    private const float UnarmedIdleYaw = -0.45f;
    private const float PistolIdleYaw = 3.8f;
    private const float PistolLeftStrafeYaw = 5.9f;
    private const float PistolRightStrafeYaw = -0.55f;
    private const float PistolForwardWalkYaw = -0.35f;
    private const float PistolBackwardWalkYaw = 2f;
    private const float PistolForwardRunYaw = -2.35f;
    private const float PistolBackwardRunYaw = -3.8f;
    private const float PistolRunStrafeSpeed = 1.35f;
    private const float LocomotionTransitionSeconds = 0.16f;
    private const float ActionExitProgress = 0.85f;
    private const float KnifeAttackSpeed = 1.8f;
    private const float ActionEntrySeconds = 0.08f;

    private static readonly string[] Directions = { "forward", "back", "left", "right" };
    private static readonly Vector2[] BlendPositions = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };

    // Center the torso between the measured hip and shoulder headings without flattening the stance.
    private static readonly float[] WalkYaw = { 1f, 1.15f, 1.75f, 4.7f };
    private static readonly float[] RunYaw = { -7.95f, -4.35f, 1.05f, -7.05f };

    [MenuItem("Tools/Wild Wild West/Build Character Animations")]
    public static void Build()
    {
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) != null)
        {
            return;
        }

        Avatar sourceAvatar = LoadSourceAvatar("man");
        AnimationClip idle = LoadHumanoidClip("unarmed idle 01", true, sourceAvatar, UnarmedIdleYaw);
        AnimationClip[] walk = Directions.Select((direction, index) =>
            LoadHumanoidClip($"standing walk {direction}", true, sourceAvatar, WalkYaw[index])).ToArray();
        AnimationClip[] run = Directions.Select((direction, index) =>
            LoadHumanoidClip($"standing run {direction}", true, sourceAvatar, RunYaw[index])).ToArray();
        AnimationClip fall = LoadHumanoidClip("fall a loop", true, sourceAvatar, ActionYaw, extractTranslation: true);

        Avatar pistolAvatar = LoadSourceAvatar("man 1");
        AnimationClip pistolIdle = LoadHumanoidClip("pistol idle", true, pistolAvatar, PistolIdleYaw);

        // The left clip has the same source-axis direction as standing walk left.
        AnimationClip strafeLeft = LoadHumanoidClip("pistol strafe", true, pistolAvatar, PistolLeftStrafeYaw);
        AnimationClip strafeRight = LoadHumanoidClip("pistol strafe (2)", true, pistolAvatar, PistolRightStrafeYaw);

        AnimationClip[] pistolWalk =
        {
            LoadHumanoidClip("pistol walk", true, pistolAvatar, PistolForwardWalkYaw),
            LoadHumanoidClip("pistol walk backward", true, pistolAvatar, PistolBackwardWalkYaw),
            strafeLeft, strafeRight
        };

        AnimationClip[] pistolRun =
        {
            LoadHumanoidClip("pistol run", true, pistolAvatar, PistolForwardRunYaw),
            LoadHumanoidClip("pistol run backward", true, pistolAvatar, PistolBackwardRunYaw),
            strafeLeft, strafeRight
        };

        AnimationClip pistolJump = LoadHumanoidClip("pistol jump", false, pistolAvatar, ActionYaw, extractTranslation: true);
        AnimationClip pistolForwardJump = LoadHumanoidClip("pistol jump (2)", false, pistolAvatar, ActionYaw, extractTranslation: true);

        var actions = new Dictionary<string, AnimationClip>
        {
            [Parameters.LandTrigger] = LoadHumanoidClip("fall a land to standing idle 01", false, sourceAvatar, ActionYaw, extractTranslation: true),
            [Parameters.MovingLandTrigger] = LoadHumanoidClip("fall a land to run forward", false, sourceAvatar, ActionYaw, extractTranslation: true),
            [Parameters.AttackTrigger] = LoadHumanoidClip("standing melee punch", false, sourceAvatar, ActionYaw),
            [Parameters.KnifeAttackTrigger] = LoadHumanoidClip("Stabbing", false, sourceAvatar, ActionYaw),
            [Parameters.HeavyAttackTrigger] = LoadHumanoidClip("standing melee kick", false, sourceAvatar, ActionYaw),
            [Parameters.HitTrigger] = LoadHumanoidClip("standing react small from front", false, sourceAvatar, ActionYaw),
            [Parameters.DeathTrigger] = LoadHumanoidClip(Parameters.ForwardDeathClip, false, sourceAvatar, ActionYaw),
            [Parameters.BackwardDeathTrigger] = LoadHumanoidClip("standing death backward 01", false, sourceAvatar, ActionYaw)
        };

        if (!AssetDatabase.IsValidFolder(ResourceFolder))
        {
            AssetDatabase.CreateFolder(AnimationRoot, "Resources");
        }

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        controller.AddParameter(Parameters.MotionParameter, AnimatorControllerParameterType.Int);
        controller.AddParameter(Parameters.PistolParameter, AnimatorControllerParameterType.Bool);
        controller.AddParameter(Parameters.ForwardJumpParameter, AnimatorControllerParameterType.Float);
        controller.AddParameter(Parameters.LateralParameter, AnimatorControllerParameterType.Float);
        controller.AddParameter(Parameters.ForwardParameter, AnimatorControllerParameterType.Float);
        controller.AddParameter(new AnimatorControllerParameter
        {
            name = Parameters.GaitSpeedParameter,
            type = AnimatorControllerParameterType.Float,
            defaultFloat = 1f
        });

        AnimatorStateMachine graph = controller.layers[0].stateMachine;
        AnimatorState idleState = graph.AddState("Idle");
        idleState.motion = idle;
        idleState.iKOnFeet = true;
        graph.defaultState = idleState;

        AnimatorState moveState = graph.AddState("Move");
        moveState.motion = BuildDirectionalTree(controller, "Walk Directions", idle, walk);
        moveState.iKOnFeet = true;

        AnimatorState runState = graph.AddState("Run");
        runState.motion = BuildDirectionalTree(controller, "Run Directions", idle, run);
        runState.speedParameter = Parameters.GaitSpeedParameter;
        runState.speedParameterActive = true;
        runState.iKOnFeet = true;

        AnimatorState airborneState = graph.AddState("Airborne");
        airborneState.motion = fall;

        var jump = NewTree(controller, "Pistol Jump Direction", BlendTreeType.Simple1D);
        jump.blendParameter = Parameters.ForwardJumpParameter;
        jump.useAutomaticThresholds = false;
        jump.AddChild(pistolJump, 0f);
        jump.AddChild(pistolForwardJump, 1f);

        AnimatorState pistolIdleState = AddPistolState(graph, "PistolIdle", pistolIdle);
        AnimatorState pistolMoveState = AddPistolState(graph, "PistolMove",
            BuildDirectionalTree(controller, "Pistol Walk Directions", pistolIdle, pistolWalk));
        AnimatorState pistolRunState = AddPistolState(graph, "PistolRun",
            BuildDirectionalTree(controller, "Pistol Run Directions", pistolIdle, pistolRun, PistolRunStrafeSpeed));
        AnimatorState pistolAirborneState = AddPistolState(graph, "PistolAirborne", jump, footIk: false);

        Locomotion[] locomotion =
        {
            (idleState, (int)Parameters.Motion.Idle, false),
            (moveState, (int)Parameters.Motion.Move, false),
            (airborneState, (int)Parameters.Motion.Airborne, false),
            (runState, (int)Parameters.Motion.Run, false),
            (pistolIdleState, (int)Parameters.Motion.Idle, true),
            (pistolMoveState, (int)Parameters.Motion.Move, true),
            (pistolAirborneState, (int)Parameters.Motion.Airborne, true),
            (pistolRunState, (int)Parameters.Motion.Run, true)
        };

        foreach (var (state, _, _) in locomotion)
        {
            foreach (var destination in locomotion)
            {
                if (state == destination.Item1)
                {
                    continue;
                }

                AddLocomotionTransition(state, destination, waitForExit: false);
            }
        }

        AddAction(controller, graph, locomotion, Parameters.DeathTrigger, actions[Parameters.DeathTrigger], true);
        AddAction(controller, graph, locomotion, Parameters.BackwardDeathTrigger, actions[Parameters.BackwardDeathTrigger], true);

        foreach (var action in actions)
        {
            if (action.Key != Parameters.DeathTrigger && action.Key != Parameters.BackwardDeathTrigger)
            {
                AddAction(controller, graph, locomotion, action.Key, action.Value, false);
            }
        }

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        Debug.Log($"Built {ControllerPath} from {controller.animationClips.Distinct().Count()} Humanoid clips.");
    }

    private static Avatar LoadSourceAvatar(string model)
    {
        string path = $"{AnimationRoot}/Rigs/{model}.fbx";

        if (AssetImporter.GetAtPath(path) is not ModelImporter importer)
        {
            throw new InvalidOperationException($"Source rig is missing: {path}");
        }

        if (importer.animationType != ModelImporterAnimationType.Human ||
            importer.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
        {
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.autoGenerateAvatarMappingIfUnspecified = true;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>()
            .FirstOrDefault(avatar => avatar.isHuman && avatar.isValid)
            ?? throw new InvalidOperationException($"No valid Humanoid Avatar in {path}.");
    }

    private static AnimationClip LoadHumanoidClip(string name, bool looping, Avatar sourceAvatar,
        float yawOffset = 0f, bool extractTranslation = false)
    {
        string path = $"{AnimationRoot}/Clips/{GetClipFolder(name)}/{name}.fbx";

        if (AssetImporter.GetAtPath(path) is not ModelImporter importer)
        {
            throw new InvalidOperationException($"Animation source is missing: {path}");
        }

        ModelImporterClipAnimation[] clips = importer.clipAnimations;

        if (clips.Length == 0)
        {
            clips = importer.defaultClipAnimations;
        }

        if (clips.Length != 1)
        {
            throw new InvalidOperationException($"Expected one FBX take in {path}, got {clips.Length}.");
        }

        ModelImporterClipAnimation clip = clips[0];

        if (importer.animationType != ModelImporterAnimationType.Human ||
            importer.avatarSetup != ModelImporterAvatarSetup.CopyFromOther || importer.sourceAvatar != sourceAvatar ||
            clip.name != name || clip.loopTime != looping || clip.loopPose != looping ||
            clip.lockRootPositionXZ != !extractTranslation || clip.lockRootHeightY != !extractTranslation ||
            !clip.lockRootRotation || clip.keepOriginalOrientation ||
            !Mathf.Approximately(clip.rotationOffset, yawOffset))
        {
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            importer.sourceAvatar = sourceAvatar;
            clip.name = name;
            clip.loopTime = looping;
            clip.loopPose = looping;
            clip.lockRootPositionXZ = !extractTranslation;
            clip.lockRootHeightY = !extractTranslation;
            clip.lockRootRotation = true;
            clip.keepOriginalOrientation = false;
            clip.rotationOffset = yawOffset;
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
            .FirstOrDefault(candidate => candidate.name == name && candidate.humanMotion)
            ?? throw new InvalidOperationException($"No valid Humanoid clip imported from {path}. Check the Avatar mapping.");
    }

    private static string GetClipFolder(string name)
    {
        if (name.StartsWith("pistol ", StringComparison.Ordinal))
        {
            return "Pistol";
        }

        if (name == "Stabbing" || name.StartsWith("standing melee ", StringComparison.Ordinal) ||
            name.StartsWith("standing death ", StringComparison.Ordinal) ||
            name.StartsWith("standing react ", StringComparison.Ordinal))
        {
            return "Combat";
        }

        return "Locomotion";
    }

    private static BlendTree NewTree(AnimatorController controller, string name, BlendTreeType type)
    {
        var tree = new BlendTree { name = name, blendType = type };
        AssetDatabase.AddObjectToAsset(tree, controller);

        return tree;
    }

    private static BlendTree BuildDirectionalTree(AnimatorController controller, string name,
        AnimationClip idle, AnimationClip[] clips, float strafeSpeed = 1f)
    {
        BlendTree tree = NewTree(controller, name, BlendTreeType.SimpleDirectional2D);
        tree.blendParameter = Parameters.LateralParameter;
        tree.blendParameterY = Parameters.ForwardParameter;
        tree.AddChild(idle, Vector2.zero);

        for (int i = 0; i < clips.Length; i++)
            tree.AddChild(clips[i], BlendPositions[i]);

        if (strafeSpeed != 1f)
        {
            ChildMotion[] children = tree.children;

            for (int i = 0; i < children.Length; i++)
            {
                if (children[i].position == Vector2.left || children[i].position == Vector2.right)
                {
                    children[i].timeScale = strafeSpeed;
                }
            }

            tree.children = children;
        }

        return tree;
    }

    private static AnimatorState AddPistolState(AnimatorStateMachine graph, string name, Motion motion, bool footIk = true)
    {
        AnimatorState state = graph.AddState(name);
        state.motion = motion;
        state.iKOnFeet = footIk;

        return state;
    }

    private static void AddLocomotionTransition(AnimatorState source, Locomotion destination, bool waitForExit)
    {
        var (state, motion, pistol) = destination;
        AnimatorStateTransition transition = source.AddTransition(state);
        transition.hasFixedDuration = true;
        transition.duration = LocomotionTransitionSeconds;
        transition.hasExitTime = waitForExit;

        if (waitForExit)
        {
            transition.exitTime = ActionExitProgress;
        }

        transition.AddCondition(AnimatorConditionMode.Equals, motion, Parameters.MotionParameter);
        transition.AddCondition(pistol ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot,
            0f, Parameters.PistolParameter);
    }

    private static void AddAction(AnimatorController controller, AnimatorStateMachine graph,
        Locomotion[] locomotion, string trigger, AnimationClip clip, bool terminal)
    {
        controller.AddParameter(trigger, AnimatorControllerParameterType.Trigger);

        AnimatorState state = graph.AddState(trigger);
        state.motion = clip;

        if (trigger == Parameters.KnifeAttackTrigger)
        {
            state.speed = KnifeAttackSpeed;
        }

        AnimatorStateTransition enter = graph.AddAnyStateTransition(state);
        enter.hasExitTime = false;
        enter.canTransitionToSelf = trigger == Parameters.KnifeAttackTrigger;
        enter.hasFixedDuration = true;
        enter.duration = ActionEntrySeconds;
        enter.AddCondition(AnimatorConditionMode.If, 0f, trigger);

        if (terminal)
        {
            return;
        }

        foreach (var destination in locomotion)
            AddLocomotionTransition(state, destination, waitForExit: true);
    }
}
