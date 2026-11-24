using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using nadena.dev.ndmf;
using UnityEngine;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;

namespace VF.Tests {
    internal static class SpsBuildTestUtil {
        /**
         * Runs the NDMF build in place through Transforming, which includes Modular Avatar.
         * NDMF files whatever a pass throws in the error report rather than rethrowing, so the
         * caller has to check what comes back.
         *
         * The build emits benign Unity-internal [Assert] logs (DontSave objects touched by asset
         * persistence). They are ignored from here on; setting this in SetUp would not reach the
         * test, which runs in a log scope of its own.
         */
        public static IList<ErrorContext> Build(GameObject avatar) {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            var processorType = typeof(BuildContext).Assembly.GetType("nadena.dev.ndmf.AvatarProcessor");
            var process = processorType
                .GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                .First(m => {
                    var ps = m.GetParameters();
                    return m.Name == "ProcessAvatar" && ps.Length == 2
                        && ps[0].ParameterType == typeof(GameObject) && ps[1].ParameterType == typeof(BuildPhase);
                });
            return ErrorReport.CaptureErrors(
                () => process.Invoke(null, new object[] { avatar, BuildPhase.Transforming }));
        }

        public static IList<string[]> FindToggles(GameObject avatar, string parameterName) {
            var found = new List<string[]>();
            var seen = new HashSet<VRCExpressionsMenu>();
            void Walk(VRCExpressionsMenu menu, string[] path) {
                if (menu == null || !seen.Add(menu)) return;
                foreach (var control in menu.controls) {
                    var controlPath = path.Append(control.name).ToArray();
                    if (control.parameter?.name == parameterName) found.Add(controlPath);
                    Walk(control.subMenu, controlPath);
                }
            }
            Walk(avatar.GetComponent<VRCAvatarDescriptor>().expressionsMenu, new string[0]);
            return found;
        }

        public static VRCExpressionsMenu.Control FindControl(GameObject avatar, params string[] path) {
            var menu = avatar.GetComponent<VRCAvatarDescriptor>().expressionsMenu;
            VRCExpressionsMenu.Control control = null;
            foreach (var name in path) {
                control = menu != null ? menu.controls.FirstOrDefault(c => c.name == name) : null;
                if (control == null) return null;
                menu = control.subMenu;
            }
            return control;
        }
    }
}
