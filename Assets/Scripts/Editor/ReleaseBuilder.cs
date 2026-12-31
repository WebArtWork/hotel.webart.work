using System;
using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace WebArtWork.Hotel.EditorTools
{
	/// <summary>
	/// Builds what a release needs. Windows: <c>Builds/Windows/Game</c> and a portable zip (the installer is made from
	/// that folder by <c>installer/Installer.iss</c>). Android: <c>Builds/Android</c>.
	/// </summary>
	public static class ReleaseBuilder
	{
		const string PlayerFolder = "Builds/Windows/Game";
		const string Apk = "Builds/Android/" + GameInfo.FileName + ".apk";

		[MenuItem("Hotel/Build Windows Player")]
		public static void BuildWindows()
		{
			if (Directory.Exists(PlayerFolder)) Directory.Delete(PlayerFolder, true);
			Directory.CreateDirectory(PlayerFolder);
			Run(PlayerFolder + "/" + GameInfo.FileName + ".exe", BuildTarget.StandaloneWindows64, BuildTargetGroup.Standalone);

			foreach (var folder in Directory.GetDirectories(PlayerFolder))
				if (folder.Contains("DoNotShip") || folder.Contains("BackUpThisFolder")) Directory.Delete(folder, true);

			var zip = "Builds/Windows/" + GameInfo.FileName + "-" + PlayerSettings.bundleVersion + "-windows.zip";
			if (File.Exists(zip)) File.Delete(zip);
			ZipFile.CreateFromDirectory(PlayerFolder, zip);
		}

		[MenuItem("Hotel/Build Android APK")]
		public static void BuildAndroid()
		{
			Directory.CreateDirectory(Path.GetDirectoryName(Apk));
			EditorUserBuildSettings.buildAppBundle = false;
			Run(Apk, BuildTarget.Android, BuildTargetGroup.Android);
		}

		/// <summary>The game as it is now, to try it while the released player in Builds/Windows stays as it is.</summary>
		[MenuItem("Hotel/Build Test Player")]
		public static void BuildTest()
		{
			// "-testFolder Test-2" builds beside a test player that is still open.
			var arguments = System.Environment.GetCommandLineArgs();
			var at = System.Array.IndexOf(arguments, "-testFolder");
			var folder = at >= 0 && at + 1 < arguments.Length ? arguments[at + 1] : "Test";
			Run("Builds/" + folder + "/" + GameInfo.FileName + ".exe", BuildTarget.StandaloneWindows64, BuildTargetGroup.Standalone);
		}

		static void Run(string path, BuildTarget target, BuildTargetGroup group, params string[] defines)
		{
			var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
			{
				scenes = new[] { HotelSceneBuilder.ScenePath },
				locationPathName = path,
				target = target,
				targetGroup = group,
				options = BuildOptions.None,
				extraScriptingDefines = defines,
			});
			if (report.summary.result != BuildResult.Succeeded) throw new Exception(target + " build failed: " + report.summary.result + ", " + report.summary.totalErrors + " errors.");
			Debug.Log("[" + GameInfo.Name + "] " + target + " ready: " + path + " (" + report.summary.totalSize / (1024 * 1024) + " MB)");
		}
	}
}
