//-----------------------------------------------------------------
//  Copyright © 2019 Schell Games, LLC. All Rights Reserved. 
//
//  Author: Eric S. Policaro
//  Date:   3/11/2019
//-----------------------------------------------------------------

using System;
using System.Diagnostics;
using System.IO;
using Microsoft.Build.Framework;
using SG.MSBuild.Unreal;

namespace SG.MSBuild.Tasks
{
    public class UnrealLightBake : Microsoft.Build.Utilities.Task
    {
        [Required]
        public string UnrealVersion { get; set; }

        [Required] 
        public string ProjectPath { get; set; }

        public string Map { get; set; } = "AllMaps";

        public bool UseVersionStrict { get; set; }

        public string EngineOverride { get; set; }
        
        private const string PathUat = @"Build\BatchFiles\RunUAT.bat";
        private const string EngineFolderName = "Engine";

        public override bool Execute()
        {
            string engineExe = GetUnrealExePath(UnrealVersion);
            string engineFolder = FindEngineFolder(engineExe);
            string toolPath = Path.Combine(engineFolder, PathUat);
            string mapArg = string.IsNullOrEmpty(Map) ? "" : $"-Map={Map}";
            string args = $"{Path.GetFullPath(ProjectPath)} -run=resavepackages -buildlighting -MapsOnly -ProjectOnly -AllowCommandletRendering {mapArg} -Messaging";
            using(var lightBuild = new LoggedProcess(engineExe, args)
            {
                OutputHandler = OnProcessOutput,
                ErrorHandler = OnProcessError
            })
            {
                return lightBuild.Start();
            }
        }

        bool HasValidOverride()
        {
            return !string.IsNullOrEmpty(EngineOverride) && File.Exists(EngineOverride);
        }
        
        private string GetUnrealExePath(string version)
        {
            if(HasValidOverride())
            {
                Log.LogMessage(MessageImportance.High, "Using override engine version: ", EngineOverride);
                return EngineOverride;
            }

            string unrealPath = "";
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
    }
}
