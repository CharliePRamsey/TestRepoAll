//-----------------------------------------------------------------
//  Copyright © 2013 Schell Games, LLC. All Rights Reserved. 
//
//  Author: Eric S. Policaro
//  Date:   09/26/2014
//-----------------------------------------------------------------
using System;
using System.Diagnostics;
using System.IO;
using Microsoft.Build.Framework;

namespace SG.MSBuild.Tasks
{
    public class Xcodebuild : Microsoft.Build.Utilities.Task
    {
        [Required]
        public string XcodeFolder { get; set; }

        [Required]
        public string CodeSignIdentity { get; set; }

        [Required]
        public string Profile { get; set; }

        public override bool Execute()
        {
            if (!IsOsxEnvironment())
            {
                Log.LogWarning("[Xcodebuild] Command only available on OSX.");
                return true;
            }

            Log.LogMessage("[Xcodebuild] Build Xcode project...");
            Log.LogMessage("Profile: " + Profile);
            Log.LogMessage("Identity: " + CodeSignIdentity);
            Log.LogMessage("Project Folder: " + Path.GetFullPath(XcodeFolder));
            var proc = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                    WorkingDirectory = Path.GetFullPath(XcodeFolder),
                    FileName = "xcodebuild",
                    Arguments = string.Format(
                        "CODE_SIGN_IDENTITY=\"{0}\" PROVISIONING_PROFILE={1} CODE_SIGN_RESOURCE_RULES_PATH=\"\\$(SDKROOT)/ResourceRules.plist\"",
                        CodeSignIdentity, 
                        Profile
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
            Log.LogMessage("[Xcodebuild] Process complete {0}", proc.ExitCode);
            return proc.ExitCode == 0;
        }

        private bool IsOsxEnvironment()
        {
            return (Environment.OSVersion.Platform == PlatformID.MacOSX ||
                Environment.OSVersion.Platform == PlatformID.Unix);
        }           
    }
}
