//-----------------------------------------------------------------
//  Copyright © 2015 Schell Games, LLC. All Rights Reserved. 
//
//  Author: Eric S. Policaro
//  Date:   10/8/2015
//-----------------------------------------------------------------

using System;
using System.Diagnostics;
using System.IO;
using antfx;
using Microsoft.Build.Framework;
using SG.MSBuild.Unity;

namespace SG.MSBuild.Tasks
{
    /// <summary>
    /// Custom MSBuild task for building a Unity player.
    /// </summary>
    public class UnityBuild : Microsoft.Build.Utilities.Task
    {
        [Required]
        public string RequiredVersion { get; set; }

        [Required]
        public string Platform { get; set; }
        
        public string Method { get; set; }

        public string UnityProjectPath { get; set; }

        public string OutputDirectory { get; set; }

        public string Args { get; set; }

        public bool Freestyle { get; set; }

        public string Config { get; set; }

        public bool FindVersionStrict { get; set; }

        public string UnityOverride { get; set; }

        public string ScriptingBackend { get; set; }

        public bool RemoveNoGraphicsFlag { get; set; }

        public override bool Execute()
        {
            if (string.IsNullOrEmpty(UnityProjectPath))
            {
                UnityProjectPath = Environment.CurrentDirectory;
            }

            if (!UnityProject.IsProject(UnityProjectPath))
            {
                Log.LogError("[UnityBuild] '{0}' path is not a Unity project", UnityProjectPath);
                return false;
            }

            var unityProcess = new Process();
            unityProcess.StartInfo = new ProcessStartInfo
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                FileName = GetUnityPath(),
                Arguments = GetArgs()
            };

            try
            {
                unityProcess.OutputDataReceived += (sender, args) =>
                {
                    if (!string.IsNullOrEmpty(args.Data))
                        Log.LogMessage(MessageImportance.High, "{0}", args.Data);
                };
                unityProcess.ErrorDataReceived += (sender, args) =>
                {
                    if (!string.IsNullOrEmpty(args.Data))
                        Log.LogWarning(args.Data);
                };

                if (!MSBuild.Platform.IsApple())
                {
                    FileInfo file = new FileInfo(UnityProjectPath);
                    string pathToLog = Path.Combine(file.FullName, "buildLog.txt");
                    File.WriteAllText(pathToLog, "");
                    var monitor = new LogFileMonitor(pathToLog);
                    monitor.OnLine += (sender, args) =>
                    {
                        Log.LogMessage(MessageImportance.Normal, args.Line.Trim());
                        if (args.Line.Trim().Contains("Build complete"))
                        {
                            Log.LogMessage(MessageImportance.High, "Detected build complete, stopping process");
                            unityProcess.Close();
                        }
                    };
                    monitor.Start();
                }

                Log.LogMessage(MessageImportance.High, "[UnityBuild] Build the Unity player...");
                unityProcess.Start();
                unityProcess.BeginOutputReadLine();
                unityProcess.BeginErrorReadLine();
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

        private string GetArgs()
        {
            var projectInfo = new FileInfo(UnityProjectPath);
            Log.LogMessage("Getting Args");
            Log.LogMessage($"Project at: {projectInfo.FullName}");
            if (Freestyle)
            {
                return string.Format($"-projectPath \"{projectInfo.FullName}\" -logFile \"buildLog.txt\" {Args}");
            }

            string outputArg = !string.IsNullOrEmpty(OutputDirectory)
                ? "-outputDir " + OutputDirectory : "";

            string scriptingArg = string.Format("-{0}",
                string.IsNullOrEmpty(ScriptingBackend) ? "mono" : ScriptingBackend.ToLower());

            return string.Format(
                @"-projectPath  ""{0}"" -executeMethod {1} -quit -batchmode {7} -buildTarget {2} {3} {4} {5} {6} -logFile",
                projectInfo.FullName,
                Method,
                Platform.ToLower(),
                IsConfigDebug() ? "-debug" : string.Empty,
                outputArg,
                scriptingArg,
                Args,
                RemoveNoGraphicsFlag ? "" : "-nographics"
            );
        }

        private bool IsConfigDebug()
        {
            if (string.IsNullOrEmpty(Config))
            {
                Config = Configuration.Debug;
                return true;
            }

            return Configuration.IsDebug(Config);
        }

        private string GetUnityPath()
        {
            if (!string.IsNullOrEmpty(UnityOverride))
            {
                Log.LogMessage("Using Unity Override Path: " + UnityOverride);
                if (File.Exists(UnityOverride))
                {
                    return UnityOverride;
                }

                Log.LogWarning("Specified Unity executable could not be found, will attempt to locate with the version number.");
            }

            Log.LogMessage("Find Unity: " + RequiredVersion);

            Log.LogMessage("Searching the Hub: " + UnityAppLocator.DefaultHubPath);
            string path;
            if (UnityAppLocator.TrySearchUnityHub(RequiredVersion, out path))
            {
                Log.LogMessage("Hub Installed Version: " + path);
                return path;
            }

            if (UnityAppLocator.TryFindVersion(RequiredVersion, out path))
            {
                Log.LogMessage("Unity Path: " + path);
                return path;
            }

            if (!FindVersionStrict)
                return UnityAppLocator.FindNewestVersion();

            throw new UnityVersionNotInstalled(RequiredVersion);
        }
    }
}