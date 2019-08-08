//-----------------------------------------------------------------
//  Copyright © 2013 Schell Games, LLC. All Rights Reserved. 
//
//  Author: Russell Ball
//  Date:   02/09/2017
//-----------------------------------------------------------------

using System.Diagnostics;
using System.IO;
using System.Text;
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

        public string CodeSignIdentity { get; set; }

        public string Profile { get; set; }

        public string AdditionalArguments { get; set; }
        public string WorkspaceName { get; set; }

        public override bool Execute()
        {
            if (!Platform.IsApple())
            {
                Log.LogWarning("[Xcodearchive] Command only available on OSX.");
                return true;
            }

            StringBuilder arguments = new StringBuilder("archive -scheme Unity-iPhone");
            arguments.AppendFormat(" -archivePath \"{0}\"", Path.Combine(Path.GetFullPath(ArchiveDir), ArchiveName+".xcarchive"));
            arguments.AppendFormat(" -configuration {0}", XcodeConfig);
            if (!string.IsNullOrEmpty(WorkspaceName))
                arguments.AppendFormat(" -workspace \"{0}\"", Path.Combine(Path.GetFullPath(XcodeFolder), WorkspaceName + ".xcworkspace"));
            if (!string.IsNullOrEmpty(CodeSignIdentity))
                arguments.AppendFormat(" CODE_SIGN_IDENTITY=\"{0}\"", CodeSignIdentity);
            if (!string.IsNullOrEmpty(Profile))
                arguments.AppendFormat(" PROVISIONING_PROFILE={0}", Profile);
            if (!string.IsNullOrEmpty(AdditionalArguments))
                arguments.AppendFormat(" {0}", AdditionalArguments);
            arguments.AppendFormat(" -allowProvisioningUpdates");

            Log.LogMessage("[Xcodearchive] Archiving Xcode project with arguments:'{0}'", arguments.ToString());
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
                    Arguments = arguments.ToString()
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
