//-----------------------------------------------------------------
//  Copyright © 2015 Schell Games, LLC. All Rights Reserved. 
//
//  Author: Eric S. Policaro
//  Date:   10/8/2015
//-----------------------------------------------------------------

using System;
using System.Diagnostics;
using System.IO;
using Microsoft.Build.Framework;
using SG.MSBuild.Unity;

namespace SG.MSBuild.Tasks
{
    /// <summary>
    ///  Custom MSBuild task for building a Unity player.
    /// </summary>
    public class UnityBuild : Microsoft.Build.Utilities.Task
    {
        [Required]
        public string RequiredVersion { get; set; }

        [Required]
        public string UnityProjectPath { get; set; }

        [Required]
        public string Platform { get; set; }

        [Required]
        public string Method { get; set; }

        public string OutputDirectory { get; set; }

        public string Args { get; set; }

        public string Config { get; set; }

        public bool FindVersionStrict { get; set; }

        public override bool Execute()
        {
            if(!UnityProject.IsProject(UnityProjectPath))
            {
                Log.LogError("[UnityBuild] '{0}' path is not a Unity project", UnityProjectPath);
                return false;
            }

            using (var unityProcess = new Process())
            {
                unityProcess.StartInfo = new ProcessStartInfo
                {
                    FileName = GetUnityPath(),
                    Arguments = GetArgs()
                };

                try
                {
                    Log.LogMessage("[UnityBuild] Build the Unity player...");
                    unityProcess.Start();
                    unityProcess.WaitForExit();

                    return (unityProcess.ExitCode == 0);
                }
                catch (Exception ex)
                {
                    Log.LogError("Exception while building, check the logs");
                    Log.LogError(ex.Message);
                    Log.LogError(ex.StackTrace);
                    return false;
                }
            }
        }

        private string GetArgs()
        {
            var projectInfo = new FileInfo(UnityProjectPath);
            Log.LogMessage("Getting Args");
            string outputArg = !string.IsNullOrEmpty(OutputDirectory)
                ? "-outputDir " + OutputDirectory : "";
            return string.Format(
                @"-projectPath  ""{0}"" -executeMethod {1} -quit -log -batchmode -nographics -platform {2} {3} {4} {5}",
                projectInfo.FullName,
                Method,
                Platform,
                IsConfigDebug() ? "-debug" : string.Empty,
                outputArg,
                Args
            );
        }

        private bool IsConfigDebug()
        {
            if (string.IsNullOrEmpty(Config))
            {
                Config = "debug";
                return true;
            }

            return string.Compare("debug", Config, StringComparison.OrdinalIgnoreCase) == 0;
        }

        private string GetUnityPath()
        {
            Log.LogMessage("Find Unity: " + RequiredVersion);
            string path;
            if (UnityAppLocator.TryFindVersion(RequiredVersion, LogGeneral, out path))
            {
                Log.LogMessage("Unity Path: " + path);
                return path;
            }

            if (!FindVersionStrict)
                return UnityAppLocator.FindNewestVersion(LogGeneral);

            throw new UnityVersionNotInstalled(RequiredVersion);
        }

        private void LogGeneral(string msg)
        {
            Log.LogMessage(msg, MessageImportance.High);
        }
    }
}