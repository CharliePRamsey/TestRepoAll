// ------------------------------------------------------------------------------
// Copyright © 2018 Schell Games, LLC. All Rights Reserved.
// 
// Contact: Eric Policaro
// 
// Created: 01/18/2018 3:06 PM
// ------------------------------------------------------------------------------

using System;
using System.IO;
using Microsoft.Build.Framework;
using SG.MSBuild.Unreal;

namespace SG.MSBuild.Tasks
{
    public class UnrealBuild : EngineTask
    {
        [Required]
        public string UnrealProjectPath { get; set; }

        [Required]
        public string OutputPath { get; set; }

        public string Config { get; set; }

        public bool IsCodeBuild { get; set; }

        public bool TryPackageProcess { get; set; }

        public bool UseVersionStrict { get; set; }
        
        private const string PathUat = @"Build\BatchFiles\RunUAT.bat";
        private const string EngineFolder = "Engine";

        public override bool Execute()
        {
            if (Config.Equals("debug", StringComparison.CurrentCultureIgnoreCase))
                Config = "Development";

            if (Config.Equals("release", StringComparison.CurrentCultureIgnoreCase))
                Config = "Shipping";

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
            
            if (TryPackageProcess)
            {
                return PackageBuildProcess(engineFolder, file);
            }
            
            string PathBuildTool = @"Binaries\DotNET\UnrealBuildTool.exe";
            string buildTool = Path.Combine(engineFolder, PathBuildTool);
            // Engine Build
            string buildToolArgs = GetEditorBuildArgs(file.FullName);
            using (var buildToolProcess = new LoggedProcess(buildTool, buildToolArgs)
            {
                OutputHandler = OnProcessOutput,
                ErrorHandler = OnProcessError
            })
            {
                if (!buildToolProcess.Start())
                {
                    return false;
                }
            }

            buildToolArgs = GetBuildToolArgs(file.FullName);
            using (var buildToolProcess = new LoggedProcess(buildTool, buildToolArgs)
            {
                OutputHandler = OnProcessOutput,
                ErrorHandler = OnProcessError
            })
            {
                if (!buildToolProcess.Start())
                {
                    Log.LogError("Failed first generation");
                    return false;
                }

            }

            // Engine Code Build
            string sln = Path.Combine(directory.FullName, Path.GetFileNameWithoutExtension(file.Name) + ".sln");
            string slnArgs = $"\"{sln}\" /t:build /p:Platform=Win64;verbosity=diagnostic";
            using (var msbuildProcess = new LoggedProcess("msbuild", slnArgs)
            {
                OutputHandler = OnProcessOutput,
                ErrorHandler = OnProcessError
            })
            {
                if (!msbuildProcess.Start())
                    return false;
            }

            if (IsCodeBuild)
                return true;

            PackageBuildProcess(engineFolder, file);

            return true;
        }

        private bool PackageBuildProcess(string engineFolder, FileInfo projectFile)
        {
            string uat = Path.Combine(engineFolder, PathUat);
            string uatArgs = GetUATArgs(projectFile.FullName);
            using (var uatProcess = new LoggedProcess(uat, uatArgs)
            {
                OutputHandler = OnProcessOutput,
                ErrorHandler = OnProcessError
            })
            {
                if (!uatProcess.Start())
                    return false;
            }

            return true;
        }
        
        private string GetBuildToolArgs(string projectPath)
        {
            return $"-projectfiles -project=\"{projectPath}\" -game -rocket";
        }

        private string GetEditorBuildArgs(string projectPath)
        {
            string projectName = Path.GetFileNameWithoutExtension(projectPath);
            return $"{projectName} {Config} Win64 -project=\"{projectPath}\" -editorrecompile -NoHotReloadFromIDE";
        }

        private string GetUATArgs(string projectPath)
        {
            string fullOutputPath = Path.GetFullPath(OutputPath);
            Log.LogMessage(MessageImportance.High, fullOutputPath);
            return $"BuildCookRun -project=\"{projectPath}\" -noP4 -targetplatform={Platform} -clientconfig={Config} -nocompile -nocompileeditor -cook -stage -pak -archive -archivedirectory=\"{fullOutputPath}\" -package -SkipCookingEditorContent -prereqs -nodebuginfo -build -utf8output";
        }

        private string GetUnrealPath(string version)
        {
            if(HasValidOverride())
            {
                Log.LogMessage(MessageImportance.High, "Using override engine version: ", EngineOverride);
                return EngineOverride;
            }

            string unrealPath;
            if (!UnrealAppLocator.TryFindVersion(version, out unrealPath))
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