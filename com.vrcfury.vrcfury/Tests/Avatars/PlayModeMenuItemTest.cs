using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using VF.Component;
using VF.Menu;

namespace VF.Tests {
    [Category("VRCFury")]
    public class PlayModeMenuItemTest {
        private const string Key = "com.vrcfury.playMode";

        [Test]
        public void PlayModeSettingLeftByUpstreamVrcfuryIsIgnored() {
            var hadKey = EditorPrefs.HasKey(Key);
            var original = EditorPrefs.GetBool(Key, true);
            try {
                EditorPrefs.SetBool(Key, false);
                Assert.That(PlayModeMenuItem.Get(), Is.True);
            } finally {
                if (hadKey) EditorPrefs.SetBool(Key, original);
                else EditorPrefs.DeleteKey(Key);
            }
        }

        [Test]
        public void NothingIsSetUpForASceneWithoutSps() {
            var original = TmpFilePackage.TmpDirPath;
            try {
                TmpFilePackage.TmpDirPath = null;
                typeof(PlayModeTrigger)
                    .GetMethod("ProcessSps", BindingFlags.NonPublic | BindingFlags.Static)
                    .Invoke(null, new object[] { new VRCFuryHapticSocket[0], new VRCFuryHapticPlug[0] });
                Assert.That(TmpFilePackage.TmpDirPath, Is.Null);
            } finally {
                TmpFilePackage.TmpDirPath = original;
            }
        }
    }
}
