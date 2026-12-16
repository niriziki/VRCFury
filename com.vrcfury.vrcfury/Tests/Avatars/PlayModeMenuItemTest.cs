using NUnit.Framework;
using UnityEditor;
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
    }
}
