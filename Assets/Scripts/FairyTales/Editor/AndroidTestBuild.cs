using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace FairyTales.EditorTools
{
    /// <summary>
    /// A signed test APK to install on a phone, built from the command line with the editor closed:
    ///
    ///   Unity.exe -batchmode -quit -buildTarget Android -projectPath "…/IslamStories"
    ///     -executeMethod FairyTales.EditorTools.AndroidTestBuild.Apk -buildOutput "…/IslamStories-test.apk"
    ///
    /// Signs with the IslamStories key (~/bala-stories-keystore/user.keystore); the password is read
    /// from ~/keys/android/passwords.txt (second line, after the colon) and never written to the project.
    /// The version stays as it is in Player Settings; the AAB switch is restored after the build.
    /// </summary>
    public static class AndroidTestBuild
    {
        public static void Apk()
        {
            int code = 1;
            bool aab = EditorUserBuildSettings.buildAppBundle;
            try
            {
                var args = Environment.GetCommandLineArgs();
                int at = Array.IndexOf(args, "-buildOutput");
                var output = at >= 0 && at + 1 < args.Length ? args[at + 1] : Path.GetFullPath("../Builds/IslamStories-test.apk");
                Directory.CreateDirectory(Path.GetDirectoryName(output)!);

                var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                var keystore = Path.Combine(home, "bala-stories-keystore", "user.keystore");
                var passLine = File.ReadAllLines(Path.Combine(home, "keys", "android", "passwords.txt"))[1];
                var pass = passLine.Substring(passLine.IndexOf(':') + 1).Trim();
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = keystore;
                PlayerSettings.Android.keystorePass = pass;
                PlayerSettings.Android.keyaliasName = "bala-stories";
                PlayerSettings.Android.keyaliasPass = pass;
                EditorUserBuildSettings.buildAppBundle = false;

                var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
                Debug.Log($"[AndroidTestBuild] {PlayerSettings.bundleVersion} ({PlayerSettings.Android.bundleVersionCode}) → {output}");
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = output,
                    target = BuildTarget.Android,
                    options = BuildOptions.None,
                });
                var s = report.summary;
                Debug.Log($"[AndroidTestBuild] {s.result}: {s.totalSize / 1048576f:0.0} MB in {s.totalTime:mm\\:ss}, " +
                          $"{s.totalErrors} errors, {s.totalWarnings} warnings");
                if (s.result == BuildResult.Succeeded && File.Exists(output))
                {
                    Debug.Log($"[AndroidTestBuild] APK {new FileInfo(output).Length / 1048576f:0.0} MB");
                    code = 0;
                }
            }
            catch (Exception e)
            {
                Debug.LogError("[AndroidTestBuild] " + e);
            }
            finally
            {
                EditorUserBuildSettings.buildAppBundle = aab;
            }
            EditorApplication.Exit(code);
        }
    }
}
