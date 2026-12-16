using System.Collections.Generic;
using System.Linq;
using nadena.dev.ndmf;
using nadena.dev.modular_avatar.core;
using UnityEditor.Animations;
using UnityEngine;
using VF.Component;
using VF.Service;
using VF.Utils;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;

namespace VF.Plugin.Passes {
    internal class SpsOutputPass : Pass<SpsOutputPass> {
        public override string DisplayName => "SPS Output (MA Components)";

        /**
         * The animator parameters Modular Avatar derives from a physbone prefix remap. MA keeps
         * this list internal, so it has to be repeated here to expand prefix remaps the same way.
         *
         * The raycast ones arrived in MA 1.17 and have to follow the installed version rather than
         * being listed unconditionally: on an older MA, claiming a rename it does not perform sends
         * the warning looking for a name that never appears, and past a name that does.
         */
        private static readonly string[] PhysBoneSuffixes = {
            "_IsGrabbed", "_IsPosed", "_Angle", "_Stretch", "_Squish",
#if MA_HAS_RAYCAST_PHYSBONE_PARAMS
            "_Hit", "_Ratio", "_Distance",
#endif
        };

        /**
         * Modular Avatar renames the parameters of everything it merges, animator parameter curves
         * included, and then destroys the components describing those renames. Record them while
         * they still exist so passes running after MA can reach the final names.
         *
         * This is a snapshot: a plugin that adds a rename between here and MA is not reflected.
         * Only ordering relative to MA is guaranteed, not that nothing runs in between, so there is
         * no later point that still sees the components and no earlier one that sees more of them.
         */
        private static Dictionary<string, string> CaptureParameterRenames(
            BuildContext context, GameObject outputObj) {
            var renames = new Dictionary<string, string>();
            var remaps = ParameterInfo.ForContext(context).GetParameterRemappingsAt(outputObj);
            foreach (var pair in remaps.Where(p => p.Key.Item1 == ParameterNamespace.PhysBonesPrefix)) {
                foreach (var suffix in PhysBoneSuffixes) {
                    renames[pair.Key.Item2 + suffix] = pair.Value.ParameterName + suffix;
                }
            }
            // Applied second so a direct remap wins if a prefix expansion produced the same name.
            // MA collects both into one dictionary and so assumes that never happens.
            foreach (var pair in remaps.Where(p => p.Key.Item1 == ParameterNamespace.Animator)) {
                renames[pair.Key.Item2] = pair.Value.ParameterName;
            }
            return renames;
        }

        protected override void Execute(BuildContext context) {
            var spsCtx = context.GetState<SpsContext>();
            if (spsCtx.AvatarOutput == null) {
                RemoveConsumedComponents(context.AvatarRootObject);
                // Left in place, it would show up as an empty menu folder.
                foreach (var spsMenus in context.AvatarRootObject.GetComponentsInChildren<VRCFurySpsMenus>(true)) {
                    UnityEngine.Object.DestroyImmediate(spsMenus);
                }
                return;
            }

            var output = spsCtx.AvatarOutput;
            var avatarObj = context.AvatarRootObject;

            var outputObj = new GameObject("SPS-NDMF Output");
            outputObj.transform.SetParent(avatarObj.transform, false);

            spsCtx.ParameterRenames = CaptureParameterRenames(context, outputObj);

            // Controllers → MA Merge Animator
            foreach (var kvp in output.Controllers) {
                if (kvp.Value is AnimatorController ac) {
                    var defaults = kvp.Key == VRCAvatarDescriptor.AnimLayerType.FX
                        ? SplitDefaultsLayer(spsCtx, output.Controllers.Values, ac)
                        : null;
                    PreserveFirstLayerWeight(output.Controllers.Values, kvp.Key, ac);
                    AddMergeAnimator(outputObj, ac, kvp.Key, 0);
                    if (defaults != null) {
                        AddMergeAnimator(outputObj, defaults, kvp.Key, int.MinValue);
                    }
                }
            }

            // Menu → SPS Menus component if it is in charge of the placement, else MA Menu Installer.
            // Without a Path Override the upstream pipeline generates everything under a
            // root-level "SPS" folder; hand its contents to the component.
            if (output.Menu != null) {
                var spsMenus = avatarObj.GetComponentInChildren<VRCFurySpsMenus>(true);
                if (spsMenus != null
                    && !string.IsNullOrWhiteSpace(SpsSuppliedParameters.GetOptions(spsMenus).menuPath)) {
                    SpsErrors.ReportSpsMenusUnused(spsMenus.gameObject);
                    spsMenus = null;
                }
                if (spsMenus != null) {
                    var spsControl = output.Menu.controls.FirstOrDefault(c =>
                        c.type == VRCExpressionsMenu.Control.ControlType.SubMenu
                        && c.subMenu != null
                        && c.name == "SPS");
                    if (spsControl != null && spsControl.subMenu.controls.Count > 0) {
                        spsMenus.builtMenu = spsControl.subMenu;
                        spsMenus.builtIcon = spsControl.icon;
                    } else if (spsControl == null && output.Menu.controls.Count > 0) {
                        // Unexpected menu shape: pass everything through unchanged.
                        spsMenus.builtMenu = output.Menu;
                    }
                } else if (output.Menu.controls.Count > 0) {
                    var installer = outputObj.AddComponent<ModularAvatarMenuInstaller>();
                    installer.menuToAppend = output.Menu;
                }
            }

            // Params → MA Parameters
            if (output.Params != null) {
                var maParams = outputObj.AddComponent<ModularAvatarParameters>();
                foreach (var param in output.Params.parameters) {
                    maParams.parameters.Add(new ParameterConfig {
                        nameOrPrefix = param.name,
                        syncType = ConvertSyncType(param.valueType),
                        defaultValue = param.defaultValue,
                        saved = param.saved,
                        localOnly = !param.networkSynced
                    });
                }
            }

            RemoveConsumedComponents(avatarObj);
        }

        private static void AddMergeAnimator(
            GameObject outputObj, AnimatorController controller,
            VRCAvatarDescriptor.AnimLayerType type, int layerPriority) {
            var merge = outputObj.AddComponent<ModularAvatarMergeAnimator>();
            merge.animator = controller;
            merge.layerType = type;
            merge.layerPriority = layerPriority;
            merge.pathMode = MergeAnimatorPathMode.Absolute;
            merge.matchAvatarWriteDefaults = true;
        }

        /**
         * Upstream keeps the layer holding the recorded defaults at the bottom of the avatar's FX, so
         * the avatar's own layers animating the same properties still win over it. Merged with the
         * rest of SPS it would land above them, so it goes into a controller of its own that Modular
         * Avatar puts below them.
         */
        private static AnimatorController SplitDefaultsLayer(
            SpsContext spsCtx, IEnumerable<RuntimeAnimatorController> allControllers, AnimatorController controller) {
            var defaultsLayer = spsCtx.Injector?.GetService<FixWriteDefaultsService>()?.GetDefaultLayer();
            if (defaultsLayer == null || !defaultsLayer.TryGetLayerId(out var index)) return null;

            var layers = controller.layers;
            var defaults = new AnimatorController {
                name = controller.name,
                parameters = controller.parameters,
                layers = new[] { layers[index] }
            };
            if (UnityEditor.AssetDatabase.Contains(controller)) {
                UnityEditor.AssetDatabase.AddObjectToAsset(defaults, controller);
            }
            controller.layers = layers.Where((_, i) => i != index).ToArray();
            ShiftLayerControls(allControllers, VRCAvatarDescriptor.AnimLayerType.FX, index + 1, -1);
            return defaults;
        }

        /**
         * Modular Avatar forces the weight of the merged controller's first layer to 1, because in a
         * standalone controller unity ignores layer 0's serialized weight. VRCFury builds controllers
         * that are merged into an existing one, so it can legitimately give its first layer a weight of
         * 0 (which CleanupEmptyLayersService does for any layer without a real clip). Prepend an empty
         * layer so the weights VRCFury chose survive the merge.
         */
        private static void PreserveFirstLayerWeight(
            IEnumerable<RuntimeAnimatorController> allControllers, VRCAvatarDescriptor.AnimLayerType type,
            AnimatorController controller) {
            var layers = controller.layers;
            if (layers.Length == 0 || layers[0].defaultWeight == 1) return;

            var stateMachine = new AnimatorStateMachine {
                name = "SPS Base",
                hideFlags = HideFlags.HideInHierarchy
            };
            if (UnityEditor.AssetDatabase.Contains(controller)) {
                UnityEditor.AssetDatabase.AddObjectToAsset(stateMachine, controller);
            }

            controller.layers = new[] {
                new AnimatorControllerLayer {
                    name = "SPS Base",
                    defaultWeight = 1,
                    stateMachine = stateMachine
                }
            }.Concat(layers).ToArray();
            ShiftLayerControls(allControllers, type, 0, 1);
        }

        /**
         * Layer controls name their target by index, and nothing else follows a layer that SPS adds
         * or removes here.
         */
        internal static void ShiftLayerControls(
            IEnumerable<RuntimeAnimatorController> controllers, VRCAvatarDescriptor.AnimLayerType type,
            int fromIndex, int delta) {
            var typeName = VRCFEnumUtils.GetName(type);
            var controls = controllers.OfType<AnimatorController>()
                .SelectMany(c => c.layers)
                .SelectMany(l => AllBehaviours(l.stateMachine))
                .OfType<VRCAnimatorLayerControl>()
                .Where(c => VRCFEnumUtils.GetName(c.playable) == typeName && c.layer >= fromIndex);
            foreach (var control in controls) {
                control.layer += delta;
            }
        }

        private static IEnumerable<StateMachineBehaviour> AllBehaviours(AnimatorStateMachine stateMachine) {
            return stateMachine.behaviours
                .Concat(stateMachine.states.SelectMany(s => s.state.behaviours))
                .Concat(stateMachine.stateMachines.SelectMany(s => AllBehaviours(s.stateMachine)));
        }

        /**
         * These have already been consumed by the build. Avatar Optimizer runs later in the Optimizing
         * phase and assumes unknown components depend on everything they reference, so leaving them
         * behind for the VRChat SDK's final IEditorOnly sweep degrades its optimization.
         *
         * Plugs stay until SpsExternalAnimationRewritePass, which still looks them up.
         */
        private static void RemoveConsumedComponents(GameObject avatarObj) {
            if (avatarObj == null) return;
            // These stay for Modular Avatar to read, including the ones with nothing to place:
            // removing one would leave its Menu Installer with nothing to install, which MA
            // warns about.
            foreach (var c in avatarObj.GetComponentsInChildren<VRCFurySpsSocketMenuItem>(true)) {
                c.built = true;
            }
            foreach (var c in avatarObj.GetComponentsInChildren<VRCFurySpsModeMenuItem>(true)) {
                c.built = true;
            }
            foreach (var c in avatarObj.GetComponentsInChildren<VRCFurySpsMenus>(true)) {
                c.built = true;
            }
            foreach (var c in avatarObj.GetComponentsInChildren<VRCFuryHapticSocket>(true)) {
                UnityEngine.Object.DestroyImmediate(c);
            }
            foreach (var c in avatarObj.GetComponentsInChildren<VF.Model.VRCFury>(true)) {
                UnityEngine.Object.DestroyImmediate(c);
            }
        }

        internal static void RemoveConsumedPlugs(GameObject avatarObj) {
            if (avatarObj == null) return;
            foreach (var c in avatarObj.GetComponentsInChildren<VRCFuryHapticPlug>(true)) {
                UnityEngine.Object.DestroyImmediate(c);
            }
        }

        private static ParameterSyncType ConvertSyncType(
            VRCExpressionParameters.ValueType vrcType) {
            switch (vrcType) {
                case VRCExpressionParameters.ValueType.Bool: return ParameterSyncType.Bool;
                case VRCExpressionParameters.ValueType.Int: return ParameterSyncType.Int;
                case VRCExpressionParameters.ValueType.Float: return ParameterSyncType.Float;
                default: return ParameterSyncType.NotSynced;
            }
        }
    }
}
