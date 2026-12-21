#if UNITY_ANDROID
using System.IO;
using UnityEditor.Android;

namespace Brickmates.EditorTools
{
    /// <summary>Adds REQUEST_INSTALL_PACKAGES so the in-game updater can open the installer for a downloaded update.</summary>
    public class BrickManifest : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 10;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string m = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            if (!File.Exists(m)) return;
            string s = File.ReadAllText(m);
            if (s.Contains("REQUEST_INSTALL_PACKAGES")) return;
            int i = s.IndexOf("<application");
            if (i < 0) return;
            s = s.Insert(i, "<uses-permission android:name=\"android.permission.REQUEST_INSTALL_PACKAGES\" />\n  ");
            File.WriteAllText(m, s);
            UnityEngine.Debug.Log("[Brickmates] Added REQUEST_INSTALL_PACKAGES to the manifest");
        }
    }
}
#endif
