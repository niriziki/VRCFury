using System.IO;
using System.Linq;
using UnityEditor;
using VF.Utils;

namespace VF {
    internal static class BadInstallDetector {
        [VFInit]
        private static void Init() {
            // SPS-NDMF: disabled, hardcoded com.vrcfury.vrcfury path check is irrelevant
            return;
            #pragma warning disable CS0162
            var isLocalPackage = Directory.Exists("Packages/com.vrcfury.vrcfury") &&
                                 Path.GetFullPath("Packages/com.vrcfury.vrcfury").StartsWith(Path.GetFullPath("Packages"));
            var manifestPath = "Packages/manifest.json";
            var manifestContainsVrcfury = File.Exists(manifestPath) && File.ReadLines(manifestPath)
                .Any(line => line.Contains("com.vrcfury.vrcfury"));

            if (isLocalPackage && manifestContainsVrcfury) {
                DialogUtils.DisplayDialog(
                    "VRCFury",
                    "The VRCFury install is partially corrupt. The updater may have broken, or you may have updated " +
                    $"from an old manual install to a package-managed version using {AlcomUtils.GetName()}.\n" +
                    "\n" +
                    "Please download and import " +
                    "https://vrcfury.com/installer to resolve this issue.",
                    "Ok"
                );
            }
        }
    }
}
