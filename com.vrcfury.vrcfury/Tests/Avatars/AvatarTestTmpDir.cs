using NUnit.Framework;
using UnityEditor;

namespace VF.Tests {
    /**
     * Upstream tests expect the temp files package to exist at all times.
     * Here it only gets a path while an SPS build runs, so give them one.
     */
    [SetUpFixture]
    public sealed class AvatarTestTmpDir {
        private const string Dir = "Assets/ZZZ_GeneratedAssets/spsndmf-tests";
        private string previous;

        [OneTimeSetUp]
        public void SetTmpDir() {
            previous = TmpFilePackage.TmpDirPath;
            TmpFilePackage.TmpDirPath = Dir;
        }

        [OneTimeTearDown]
        public void RestoreTmpDir() {
            TmpFilePackage.TmpDirPath = previous;
            AssetDatabase.DeleteAsset(Dir);
        }
    }
}
