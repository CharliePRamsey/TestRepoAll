//-----------------------------------------------------------------
//  Copyright © 2013 Schell Games, LLC. All Rights Reserved. 
//
//  Author: Russell Ball
//  Date:   02/09/2017
//-----------------------------------------------------------------

using System.Diagnostics;
using System.IO;
using Microsoft.Build.Framework;

namespace SG.MSBuild.Tasks
{
    public class Xcodearchive : Microsoft.Build.Utilities.Task
    {
        [Required]
        public string XcodeFolder { get; set; }
        
        [Required]
        public string ArchiveDir { get; set; }

        [Required]
        public string ArchiveName { get; set; }

        [Required]
        public string XcodeConfig { get; set; }

        [Required]
        public string CodeSignIdentity { get; set; }

        [Required]
        public string Profile { get; set; }

        public override bool Execute()
        {
            if (!Platform.IsApple())
            {
                Log.LogWarning("[Xcodearchive] Command only available on OSX.");
                return true;
            }

            Log.LogMessage("[Xcodearchive] Archiving Xcode project...");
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
                        "archive -scheme Unity-iPhone -archivePath \"{0}\" -configuration {1} CODE_SIGN_IDENTITY=\"{2}\" PROVISIONING_PROFILE={3}",
                        Path.Combine(Path.GetFullPath(ArchiveDir), ArchiveName+".xcarchive"),
                        XcodeConfig,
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
                    Log.LogWarning(args.Data);
            };

            proc.Start();
            proc.BeginOutputReadLine();
            proc.BeginErrorReadLine();
            proc.WaitForExit();
            Log.LogMessage("[Xcodearchive] Process complete {0}", proc.ExitCode);
            return proc.ExitCode == 0;
        }
    }
}
