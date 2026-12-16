using static VF.Localization.VFLocale;
using System;
using System.Runtime.CompilerServices;
using HarmonyLib;

namespace VF.Utils {
    internal static class HarmonyTest {
        private static bool testPatchCalled;
        private static int testTargetCalls;
        public static readonly string PatchingError = TestPatching();

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void TestPatchTarget() {
            // Keep this body non-empty. With an empty body, patching this method was reported to crash the
            // editor during startup on Linux (Unity 2022.3.22f1), and adding this line was reported to fix it.
            // The likely cause is that the empty method compiles to fewer bytes than the jump Harmony writes
            // over the start of a method, so the jump overwrites the code that follows it.
            System.Threading.Interlocked.Increment(ref testTargetCalls);
        }

        private static void TestPatchPrefix() {
            testPatchCalled = true;
        }

        public static string TestPatching() {
            try {
#if UNITY_EDITOR_OSX
                Hooks.LegacyHarmonyAppleSilicon.Initialize();
#endif
                testPatchCalled = false;
                HarmonyUtils.harmony.Patch(
                    typeof(HarmonyTest).VFStaticMethod(nameof(TestPatchTarget)),
                    prefix: new HarmonyMethod(typeof(HarmonyTest).VFStaticMethod(nameof(TestPatchPrefix)))
                );
                TestPatchTarget();
                if (testPatchCalled) return null;
            } catch (Exception) {
            }
            return Tr("harmonyTest.patchingIsNotSupported");
        }
    }
}
