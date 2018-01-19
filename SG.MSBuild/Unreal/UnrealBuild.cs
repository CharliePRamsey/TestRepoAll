// ------------------------------------------------------------------------------
// Copyright © 2018 Schell Games, LLC. All Rights Reserved.
// 
// Contact: Eric Policaro
// 
// Created: 01/18/2018 3:06 PM
// ------------------------------------------------------------------------------

using System.Diagnostics;
using System.IO;
using Microsoft.Build.Framework;

namespace SG.MSBuild.Unreal
{
    public class UnrealBuild : Microsoft.Build.Utilities.Task
    {
        [Required]
        public string RequiredVersion { get; set; }

        [Required]
        public string UnrealProjectPath { get; set; }

        [Required]
        public string OutputPath { get; set; }

        [Required]
        public string Platform { get; set; }

        [Required]
        public string Config { get; set; }

        public bool UseVersionStrict { get; set; }
        
        private const string PathUat = @"Build\BatchFiles\RunUAT.bat";
        private const string EngineFolder = "Engine";

        public override bool Execute()
        {
            Log.LogMessage("Locating Unreal Version {0}...", RequiredVersion);
            string unrealPath = GetUnrealPath(RequiredVersion);
            if (string.IsNullOrEmpty(unrealPath))
                return false;

            string engineFolder = FindEngineFolder(unrealPath);
            if (string.IsNullOrEmpty(engineFolder))
            {
                Log.LogError("Error navigating Unreal engine installation.");
                return false;
            }
                
            var file = new FileInfo(UnrealProjectPath);
            var directory = file.Directory;
            if (directory == null)
            {
                Log.LogError("The Unreal exe found it's way to the disk root and there's no way that's possible");
                return false;
            }

            // (ESP): Not sure if this is required or not. For now I'm going to leave it
            // string PathBuildTool = @"Binaries\DotNET\UnrealBuildTool.exe";
            // in until we do some testing in a project environment.
            //            string buildTool = Path.Combine(engineFolder, PathBuildTool);
            //            string buildToolArgs = GetBuildToolArgs(UnrealProjectPath);
            //            using (var buildToolProcess = new LoggedProcess(buildTool, buildToolArgs)
            //            {
            //                OutputHandler = OnProcessOutput,
            //                ErrorHandler = OnProcessError
            //            })
            //            {
            //                if(!buildToolProcess.Start())
            //                    return false;
            //            }

            string sln = Path.Combine(directory.FullName, Path.GetFileNameWithoutExtension(file.Name) + ".sln");
            string slnArgs = $"\"{sln}\" /t:build /p:Platform={Platform};verbosity=diagnostic";
            using (var msbuildProcess = new LoggedProcess("msbuild", slnArgs)
            {
                OutputHandler = OnProcessOutput,
                ErrorHandler = OnProcessError
            })
            {
                if(!msbuildProcess.Start())
                    return false;
            }
                
            string uat = Path.Combine(engineFolder, PathUat);
            string uatArgs = GetUATArgs(UnrealProjectPath);
            using (var uatProcess = new LoggedProcess(uat, uatArgs)
            {
                OutputHandler = OnProcessOutput,
                ErrorHandler = OnProcessError
            })
            {
                if(!uatProcess.Start())
                    return false;
            }

            return true;
        }

        private void OnProcessOutput(object sender, DataReceivedEventArgs a)
        {
            if (!string.IsNullOrEmpty(a.Data))
                Log.LogMessage(MessageImportance.High, "{0}", a.Data);
        }

        private void OnProcessError(object sender, DataReceivedEventArgs a)
        {
            if (!string.IsNullOrEmpty(a.Data))
                Log.LogWarning(a.Data);
        }

        // (ESP): Not sure if this is required or not. For now I'm going to leave it
        // in until we do some testing in a project environment.
        private string GetBuildToolArgs(string projectPath)
        {
            return $"-projectfiles -project=\"{projectPath}\" -game -rocket";
        }

        private string GetUATArgs(string projectPath)
        {
            return $"BuildCookRun -project=\"{projectPath}\" -noP4 -platform={Platform} -clientconfig={Config} -cook -allmaps -build -stage -pak -archive -archivedirectory=\"{OutputPath}\"";
        }

        private string GetUnrealPath(string version)
        {
            string unrealPath;
            if(!UnrealAppLocator.TryFindVersion(version, out unrealPath))
            {
                if(!UseVersionStrict)
                    unrealPath = UnrealAppLocator.FindNewestVersion();
            }

            return unrealPath;
        }

        private string FindEngineFolder(string editorExe)
        {
            var editorFile = new FileInfo(editorExe);
            DirectoryInfo dir = editorFile.Directory;
            while (dir != null)
            {
                if (dir.Name == EngineFolder)
                {
                    return dir.FullName;
                }

                dir = dir.Parent;
            }

            return string.Empty;
        }
    }
}