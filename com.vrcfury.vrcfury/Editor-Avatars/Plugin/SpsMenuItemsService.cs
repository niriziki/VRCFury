using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using VF.Component;
using VF.Feature.Base;
using VF.Injector;
using VF.Service;
using VF.Utils;
using VRC.SDK3.Avatars.ScriptableObjects;

namespace VF.Plugin {
    /**
     * Hands the menu toggles that have an individual placement component over to that component,
     * so Modular Avatar puts them wherever the component is installed.
     *
     * A toggle leaves its generated place before the menu is sorted and split into pages, so the
     * pages are made from what is left. It then waits in a submenu of the generated menu until the
     * icons have been fixed up, because that step only reaches controls that are still in the menu.
     * Sorting, paging and the icon fix-up all work on the control objects themselves, so what they
     * change is what the component ends up holding.
     */
    [VFService]
    internal class SpsMenuItemsService {
        [VFAutowired] private readonly MenuService menuService;
        [VFAutowired] private readonly PipelineIdService pipelineId;
        [VFAutowired] private readonly VFGameObject avatarObject;

        private VRCExpressionsMenu.Control holding;

        [FeatureBuilderAction(FeatureOrder.FinalizeMenu, -1)]
        public void Hold() {
            var root = menuService.GetReadOnlyMenu();
            if (root == null) return;
            var blueprintId = pipelineId.Get();

            // Sockets at the same path get the same name here; the build tells them apart with a
            // suffix that depends on the order it visits them in.
            var ambiguous = avatarObject.GetComponentsInSelfAndChildren<VRCFuryHapticSocket>()
                .GroupBy(socket => SpsMenuParameterNames.ForSocket(blueprintId, avatarObject, socket.owner()))
                .Where(group => group.Count() > 1)
                .Select(group => group.Key)
                .ToImmutableHashSet();
            var sockets = new Dictionary<string, VRCFurySpsSocketMenuItem>();
            foreach (var item in avatarObject.GetComponentsInSelfAndChildren<VRCFurySpsSocketMenuItem>()) {
                var socket = item.GetComponent<VRCFuryHapticSocket>();
                if (socket == null) {
                    SpsErrors.ReportSocketMenuItemWithoutSocket(item.gameObject);
                    continue;
                }
                if (!socket.addMenuItem) continue;
                var name = SpsMenuParameterNames.ForSocket(blueprintId, avatarObject, item.owner());
                if (ambiguous.Contains(name)) {
                    SpsErrors.ReportAmbiguousSocketMenuItem(item.gameObject);
                    continue;
                }
                sockets[name] = item;
            }
            var modes = avatarObject.GetComponentsInSelfAndChildren<VRCFurySpsModeMenuItem>()
                .GroupBy(item => item.mode == VRCFurySpsModeMenuItem.Mode.Auto
                    ? SpsMenuParameterNames.ForAuto(blueprintId)
                    : SpsMenuParameterNames.ForLegacySupport(blueprintId))
                .ToDictionary(group => group.Key, group => group.ToArray());
            if (sockets.Count == 0 && modes.Count == 0) return;

            var held = VrcfObjectFactory.Create<VRCExpressionsMenu>();
            root.ForEachMenu(ForEachItem: (control, path) => {
                if (control.type != VRCExpressionsMenu.Control.ControlType.Toggle || control.parameter?.name == null) {
                    return VRCExpressionsMenuExtensions.ForEachMenuItemResult.Continue;
                }
                if (sockets.TryGetValue(control.parameter.name, out var socketItem) && socketItem.builtControl == null) {
                    socketItem.builtControl = control;
                    held.controls.Add(control);
                    return VRCExpressionsMenuExtensions.ForEachMenuItemResult.Delete;
                }
                if (modes.TryGetValue(control.parameter.name, out var modeItems) && modeItems[0].builtControl == null) {
                    foreach (var modeItem in modeItems) {
                        modeItem.builtControl = CopyFor(modeItem, control);
                        held.controls.Add(modeItem.builtControl);
                    }
                    return VRCExpressionsMenuExtensions.ForEachMenuItemResult.Delete;
                }
                return VRCExpressionsMenuExtensions.ForEachMenuItemResult.Continue;
            });
            foreach (var item in sockets.Values.Where(item => item.builtControl == null)) {
                SpsErrors.ReportSocketMenuToggleNotFound(item.gameObject);
            }
            if (held.controls.Count == 0) return;

            RemoveEmptySubmenus(root);
            holding = new VRCExpressionsMenu.Control {
                name = "SPS Menu Items",
                type = VRCExpressionsMenu.Control.ControlType.SubMenu,
                subMenu = held
            };
            root.controls.Add(holding);
        }

        [FeatureBuilderAction(FeatureOrder.FixMenuIconTextures, 1)]
        public void Release() {
            if (holding == null) return;
            var root = menuService.GetReadOnlyMenu();
            root.ForEachMenu(ForEachItem: (control, path) => control == holding
                ? VRCExpressionsMenuExtensions.ForEachMenuItemResult.Delete
                : VRCExpressionsMenuExtensions.ForEachMenuItemResult.Continue);
            // Paging may have left the holding submenu alone on a page of its own.
            RemoveEmptySubmenus(root);
        }

        private static VRCExpressionsMenu.Control CopyFor(VRCFurySpsModeMenuItem item, VRCExpressionsMenu.Control generated) {
            return new VRCExpressionsMenu.Control {
                name = string.IsNullOrWhiteSpace(item.label) ? generated.name : item.label,
                icon = item.icon != null ? item.icon : generated.icon,
                type = generated.type,
                parameter = new VRCExpressionsMenu.Control.Parameter { name = generated.parameter.name },
                value = generated.value,
                style = generated.style
            };
        }

        private static void RemoveEmptySubmenus(VRCExpressionsMenu root) {
            bool removed;
            do {
                removed = false;
                root.ForEachMenu(ForEachItem: (control, path) => {
                    if (control.type != VRCExpressionsMenu.Control.ControlType.SubMenu
                        || control.subMenu == null
                        || control.subMenu.controls.Count > 0) {
                        return VRCExpressionsMenuExtensions.ForEachMenuItemResult.Continue;
                    }
                    removed = true;
                    return VRCExpressionsMenuExtensions.ForEachMenuItemResult.Delete;
                });
            } while (removed);
        }
    }
}
