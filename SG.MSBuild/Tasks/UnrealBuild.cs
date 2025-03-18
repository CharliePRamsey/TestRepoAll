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
        [Required] public string UnrealProjectPath { get; set; }

        [Required] public string Product { get; set; }
        
        [Required] public string TargetType { get; set; }

        public string AdditionalCommandLineOptions { get; set; }

        public string BuildType
        {
            get => _buildType.ToString();
            set
            {
                _buildType = UnrealBuildType.RunUAT;
                if (!Enum.TryParse(value, true, out _buildType))
                {
                    Log.LogWarning($"{value} is not a member of the UnrealBuildTypeEnum, using default (RunUAT)");
                }
            }
        }

        private UnrealBuildType _buildType;
        
        /// <summary>
        /// Standard path from the engine folder to the Build batch.
        /// </summary>
        private const string PathBuildBat = @"Build\BatchFiles\Build.bat";

        /// <summary>
        /// Standard path from the engine folder to the Unreal Automation Tool
        /// </summary>
        private const string PathUat = @"Build\BatchFiles\RunUAT.bat";
        
        /// <summary>
        /// Standard path from the engine folder to the Unreal Editor Cmd line version.
        /// </summary>
        private const string PathUEExe = @"Binaries\Win64\UnrealEditor-Cmd.exe";

        /// <summary>
        /// Name of the folder containing compiled engine exes and libraries
        /// </summary>
        private const string EngineFolderName = "Engine";

        public override bool Execute()
        {
            Config = UnrealConfig.TranslateConfigForUnreal(Config);

            Log.LogMessage("Locating Unreal Version {0}...", RequiredVersion);
            string unrealExe = GetUnrealExePath(RequiredVersion);
            if (string.IsNullOrEmpty(unrealExe))
            {
                Log.LogError($"Could not locate an Unreal engine installation with version: {RequiredVersion}");
                return false;
            }
            
            string engineFolder = FindEngineFolder(unrealExe);
            if (string.IsNullOrEmpty(engineFolder))
            {
                Log.LogError("Error navigating Unreal Engine installation.");
                return false;
            }

            var uprojectFile = new FileInfo(UnrealProjectPath);
            DirectoryInfo uprojectDirectory = uprojectFile.Directory;
            if (uprojectDirectory == null)
            {
                throw new BuildException("The project is located at the disk root and there's no way that's sane or possible");
            }
            
            if (_buildType == UnrealBuildType.Build)
            {
                return ExecuteBuildBat(engineFolder, uprojectFile);
            }
            if (_buildType == UnrealBuildType.RunUAT)
            {
                string cmdExe = Path.Combine(engineFolder, PathUEExe);
                return ExecuteRunUAT(cmdExe, engineFolder, uprojectFile);
            }
            return false;
        }

        private bool ExecuteBuildBat(string engineFolder, FileInfo uprojectFile)
        {
            string buildBat = Path.Combine(engineFolder, PathBuildBat);

            string buildBatArgs = GetBuildBatArgs(uprojectFile.FullName);
            Log.LogMessage($"Starting {buildBat} {buildBatArgs}");
            using (var buildToolProcess = new LoggedProcess(buildBat, buildBatArgs)
            {
                OutputHandler = OnProcessOutput,
                ErrorHandler = OnProcessError
            })
            {
                if (!buildToolProcess.Start())
                {
                    Log.LogError("Failed to start Build.bat");
                    return false;
                }
            }

            return true;
        }

        private bool ExecuteRunUAT(string cmdExe, string engineFolder, FileInfo projectFile)
        {
            string uat = Path.Combine(engineFolder, PathUat);
            string uatArgs = GetUATArgs(projectFile.FullName, cmdExe);
            Log.LogMessage($"Starting {uat} {uatArgs}");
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
        
        private string GetBuildBatArgs(string projectPath)
        {
            return $"{Config} {Platform} -project=\"{projectPath}\" -targettype={TargetType} -progress " +
                   $"-NoEngineChanges -NoHotReloadFromIDE -nop4 {AdditionalCommandLineOptions}";
        }

        private string GetUATArgs(string projectPath, string cmdExePath)
        {
            string fullOutputPath = Path.GetFullPath(OutputPath);
            return $"-ScriptsForProject=\"{projectPath}\" Turnkey -command=VerifySdk " +
                   $"-platform={Platform} -UpdateIfNeeded -project=\"{projectPath}\" BuildCookRun -nop4 -utf8output " +
                   $"-cook -project=\"{projectPath}\" -target={Product} -unrealexe={cmdExePath} -platform={Platform} " +
                   "-installed -stage -archive -package -build -iostore -compressed -prereqs " +
                   $"-archivedirectory=\"{fullOutputPath}\" -clientconfig={Config} {AdditionalCommandLineOptions}";
        }

        private string GetUnrealExePath(string version)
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
                if (dir.Name == EngineFolderName)
                {
                    return dir.FullName;
                }

                dir = dir.Parent;
            }

            return string.Empty;
        }
    }
}