//-----------------------------------------------------------------
//  Copyright © 2013 Schell Games, LLC. All Rights Reserved. 
//
//  Author: Eric S. Policaro
//  Date:   10/31/2013
//-----------------------------------------------------------------
using System;
using System.Diagnostics;
using System.IO;
using Microsoft.Build.Framework;

namespace SG.MSBuild.Tasks
{
    public class PackIpa : Microsoft.Build.Utilities.Task
    {
        [Required]
        public string XcodeFolder { get; set; }

        [Required]
        public string OutputDir { get; set; }

        [Required]
        public string AppName { get; set; }

        [Required]
        public string IpaName { get; set; }

        public override bool Execute()
        {
            if (!IsOsxEnvironment())
            {
                Log.LogWarning("[Pack Ipa] Command only available on OSX.");
                return true;
            }

            Log.LogMessage("[Pack Ipa] Packing Ipa...");
            var proc = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                    WorkingDirectory = Path.GetFullPath(XcodeFolder),
                    FileName = "xcrun",
                    Arguments = string.Format(
                        "-sdk iphoneos PackageApplication -v \"build/{0}\" -out \"{1}/{2}\"",
                        AppName + ".app", 
                        Path.GetFullPath(OutputDir),
                        IpaName + ".ipa"
                    )
                }
            };
            proc.OutputDataReceived += (sender, args) => 
            {
               if(!string.IsNullOrEmpty(args.Data))
                        Log.LogMessage(MessageImportance.High, "{0}", args.Data);
            };
            proc.ErrorDataReceived += (sender, args) =>
            {
                if(!string.IsNullOrEmpty(args.Data))
                        Log.LogError(args.Data);
            };
            
            proc.Start();
            proc.BeginOutputReadLine();
            proc.BeginErrorReadLine();
            proc.WaitForExit();
            Log.LogMessage("[Pack Ipa] Process complete {0}", proc.ExitCode);
            return proc.ExitCode == 0;
        }

        private bool IsOsxEnvironment()
        {
            return Environment.OSVersion.Platform == PlatformID.MacOSX ||
                   Environment.OSVersion.Platform == PlatformID.Unix;
        }           
    }
}
