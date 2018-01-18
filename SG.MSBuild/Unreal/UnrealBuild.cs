// ------------------------------------------------------------------------------
// Copyright © 2018 Schell Games, LLC. All Rights Reserved.
// 
// Contact: Eric Policaro
// 
// Created: 01/18/2018 3:06 PM
// ------------------------------------------------------------------------------

using System;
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

        private const string PATH_BUILD_TOOL = @"Binaries\DotNET\UnrealBuildTool.exe";
        private const string PATH_UAT = @"Build\BatchFiles\RunUAT.bat";

        public override bool Execute()
        {
            Log.LogMessage("Locating...");
            string unrealPath = GetUnrealPath(RequiredVersion);
            if (!string.IsNullOrEmpty(unrealPath))
            {
                string engineFolder = FindEngineFolder(unrealPath);
                if (string.IsNullOrEmpty(engineFolder))
                {
                    Log.LogError("Error navigating Unreal engine installation.");
                    return false;
                }

                string buildTool = Path.Combine(engineFolder, PATH_BUILD_TOOL);
                Log.LogMessage("BUILD TOOL EXISTS: {0}", File.Exists(buildTool));
                string runUAT = Path.Combine(engineFolder, PATH_UAT);
                Log.LogMessage("UAT TOOL EXISTS: {0}", File.Exists(runUAT));
                var file = new FileInfo(UnrealProjectPath);
                var directory = file.Directory;
                
                bool ok = true;
                using (var step1 = new Process())
                {
                    step1.StartInfo = new ProcessStartInfo
                    {
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        CreateNoWindow = true,
                        FileName = buildTool,
                        Arguments = GetBuildToolArgs(UnrealProjectPath)
                    };

                    try
                    {
                        step1.OutputDataReceived += (sender, args) =>
                        {
                            if (!string.IsNullOrEmpty(args.Data))
                                Log.LogMessage(MessageImportance.High, "{0}", args.Data);
                        };

                        step1.ErrorDataReceived += (sender, args) =>
                        {
                            if (!string.IsNullOrEmpty(args.Data))
                                Log.LogWarning(args.Data);
                        };

                        step1.Start();
                        step1.BeginOutputReadLine();
                        step1.BeginErrorReadLine();
                        step1.WaitForExit();

                        ok = step1.ExitCode == 0;
                    }
                    catch (Exception ex)
                    {
                        Log.LogError("Exception while building, check the logs");
                        Log.LogError(ex.Message);
                        Log.LogError(ex.StackTrace);
                    }
                }

                using (var step2 = new Process())
                {
                    string sln = Path.Combine(directory.FullName, Path.GetFileNameWithoutExtension(file.Name) + ".sln");
                    step2.StartInfo = new ProcessStartInfo
                    {
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        CreateNoWindow = true,
                        FileName = "msbuild",
                        Arguments = $"\"{sln}\" /t:build /p:Platform=Win64;verbosity=diagnostic"
                    };

                    step2.OutputDataReceived += (sender, args) =>
                    {
                        if (!string.IsNullOrEmpty(args.Data))
                            Log.LogMessage(MessageImportance.High, "{0}", args.Data);
                    };

                    step2.ErrorDataReceived += (sender, args) =>
                    {
                        if (!string.IsNullOrEmpty(args.Data))
                            Log.LogWarning(args.Data);
                    };

                    step2.Start();
                    step2.BeginOutputReadLine();
                    step2.BeginErrorReadLine();
                    step2.WaitForExit();

                    ok = step2.ExitCode == 0;
                }

                using (var step3 = new Process())
                {
                    step3.StartInfo = new ProcessStartInfo
                    {
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        CreateNoWindow = true,
                        FileName = runUAT,
                        Arguments = GetUATArgs(UnrealProjectPath)
                    };

                    try
                    {
                        step3.OutputDataReceived += (sender, args) =>
                        {
                            if (!string.IsNullOrEmpty(args.Data))
                                Log.LogMessage(MessageImportance.High, "{0}", args.Data);
                        };

                        step3.ErrorDataReceived += (sender, args) =>
                        {
                            if (!string.IsNullOrEmpty(args.Data))
                                Log.LogWarning(args.Data);
                        };

                        step3.Start();
                        step3.BeginOutputReadLine();
                        step3.BeginErrorReadLine();
                        step3.WaitForExit();

                        ok = step3.ExitCode == 0;
                    }
                    catch (Exception ex)
                    {
                        Log.LogError("Exception while building, check the logs");
                        Log.LogError(ex.Message);
                        Log.LogError(ex.StackTrace);
                    }
                }

                return ok;
            }

            return false;
        }

        private string GetBuildToolArgs(string projectPath)
        {
            return $"-projectfiles -project=\"{projectPath}\" -game -rocket -progress";
        }

        private string GetUATArgs(string projectPath)
        {
            return $"BuildCookRun -project=\"{projectPath}\" -noP4 -platform=Win64 -clientconfig=Development -cook -allmaps -build -stage -pak -archive -archivedirectory=\"C:\\Builds\"";
        }

        private string GetUnrealPath(string version)
        {
            string unrealPath;
            if(!UnrealAppLocator.TryFindVersion(version, out unrealPath))
            {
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
                if (dir.Name == "Engine")
                {
                    return dir.FullName;
                }
                else
                {
                    dir = dir.Parent;
                }
            }

            return "";
        }
    }
}