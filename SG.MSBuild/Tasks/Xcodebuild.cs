//-----------------------------------------------------------------
//  Copyright © 2013 Schell Games, LLC. All Rights Reserved. 
//
//  Author: Eric S. Policaro
//  Date:   09/26/2014
//-----------------------------------------------------------------

using System.Diagnostics;
using System.IO;
using System.Text;
using Microsoft.Build.Framework;

namespace SG.MSBuild.Tasks
{
    public class Xcodebuild : Microsoft.Build.Utilities.Task
    {
        [Required]
        public string XcodeFolder { get; set; }

        public string CodeSignIdentity { get; set; }

        public string Profile { get; set; }

        public string AdditionalArguments { get; set; }

        public string WorkspaceName { get; set; }

        public override bool Execute()
        {
            if (!Platform.IsApple())
            {
                Log.LogWarning("[Xcodebuild] Command only available on OSX.");
                return true;
            }

            Log.LogMessage("[Xcodebuild] Building Xcode project...");
            StringBuilder arguments = new StringBuilder();
            // with the shift to automatic signing, these command line arguments
            // are becoming obsolete
            if (!string.IsNullOrEmpty(CodeSignIdentity))
                arguments.AppendFormat("CODE_SIGN_IDENTITY=\"{0}\" ", CodeSignIdentity);
            if (!string.IsNullOrEmpty(Profile))
                arguments.AppendFormat("PROVISIONING_PROFILE={0}  ", Profile);
            if(!string.IsNullOrEmpty(WorkspaceName))
                arguments.AppendFormat(" -workspace \"{0}\"", Path.Combine(Path.GetFullPath(XcodeFolder), WorkspaceName + ".xcworkspace"));
            if (!string.IsNullOrEmpty(AdditionalArguments))
                arguments.AppendFormat(" {0}",AdditionalArguments);
            if (arguments.Length > 0)
                arguments.Append("CODE_SIGN_RESOURCE_RULES_PATH=\"\\$(SDKROOT)/ResourceRules.plist\"");
            Log.LogMessage("[Xcodebuild] Arguments:'{0}'", arguments.ToString());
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
            Log.LogMessage("[Xcodebuild] Process complete {0}", proc.ExitCode);
            return proc.ExitCode == 0;
        }
    }
}
