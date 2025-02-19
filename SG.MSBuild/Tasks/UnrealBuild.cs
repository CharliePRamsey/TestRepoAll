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

        public string AdditionalCommandLineOptions { get; set; }

        public string BuildType
        {
            get => _buildType.ToString();
            set
            {
                _buildType = UnrealBuildType.PackageOnly;
                if (!Enum.TryParse(value, true, out _buildType))
                {
                    Log.LogWarning($"{value} is not a member of the UnrealBuildTypeEnum, using default (PackageOnly)");
                }
            }
        }

        private UnrealBuildType _buildType;

        /// <summary>
        /// Standard path from the engine folder to the Unreal Automation Tool
        /// </summary>
        private const string PathUat = @"Build\BatchFiles\RunUAT.bat";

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
            
            if (_buildType != UnrealBuildType.PackageOnly)
            {
                if (SetupEditorForCompilation(engineFolder, uprojectFile))
                {
                    if (_buildType == UnrealBuildType.Code)
                    {
                        return true;
                    }
                }
                else
                {
                    return false;
                }
            }

            return PackageBuildProcess(engineFolder, uprojectFile);
        }

        private void TryTranslateConfigNameForUnreal()
        {
            if (Config.Equals("debug", StringComparison.CurrentCultureIgnoreCase))
                Config = "Development";

            if (Config.Equals("release", StringComparison.CurrentCultureIgnoreCase))
                Config = "Shipping";
        }

        private bool SetupEditorForCompilation(string engineFolder, FileInfo uprojectFile)
        {
            string PathBuildTool = @"Binaries\DotNET\UnrealBuildTool\UnrealBuildTool.exe";
            string ubtExe = Path.Combine(engineFolder, PathBuildTool);

            // Generate Project Files
            string buildToolArgs = GetBuildToolArgs(uprojectFile.FullName);
            using (var buildToolProcess = new LoggedProcess(ubtExe, buildToolArgs)
            {
                OutputHandler = OnProcessOutput,
                ErrorHandler = OnProcessError
            })
            {
                if (!buildToolProcess.Start())
                {
                    Log.LogError("Failed project file generation");
                    return false;
                }
            }

            // Engine Build
            string editorArgs = GetEditorBuildArgs(uprojectFile.FullName);
            using (var editorBuild = new LoggedProcess(ubtExe, editorArgs)
            {
                OutputHandler = OnProcessOutput,
                ErrorHandler = OnProcessError
            })
            {
                if (!editorBuild.Start())
                {
                    return false;
                }
            }

            return true;
        }

        private bool EngineCodeBuildProcess(string engineFolder, string uprojectName)
        {
            string sln = Path.Combine(engineFolder, Path.GetFileNameWithoutExtension(uprojectName) + ".sln");
            string slnArgs = $"\"{sln}\" /t:build /p:Platform=Win64 /p:Configuration={Config};verbosity=diagnostic";
            using (var msbuildProcess = new LoggedProcess("msbuild", slnArgs)
            {
                OutputHandler = OnProcessOutput,
                ErrorHandler = OnProcessError
            })
            {
                return msbuildProcess.Start();
            }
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
            return $"{Product} {Config} Win64 -project=\"{projectPath}\" -editorrecompile -NoHotReloadFromIDE {AdditionalCommandLineOptions}";
        }

        private string GetUATArgs(string projectPath)
        {
            string fullOutputPath = Path.GetFullPath(OutputPath);
            Log.LogMessage(MessageImportance.High, fullOutputPath);
            return $"BuildCookRun -project=\"{projectPath}\" -noP4 -targetplatform={Platform} -clientconfig={Config} -nocompile -nocompileeditor -installed " +
                   $"-cook -stage -archive -archivedirectory=\"{fullOutputPath}\" -package -prereqs -build -utf8output {AdditionalCommandLineOptions}";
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