//-----------------------------------------------------------------
//  Copyright © 2015 Schell Games, LLC. All Rights Reserved. 
//
//  Author: Eric S. Policaro
//  Date:   10/16/2015
//-----------------------------------------------------------------

using System.Diagnostics;
using System.IO;
using System.Reflection;
using Microsoft.Build.Framework;

namespace SG.MSBuild.Tasks
{
    public class PackIpa : Microsoft.Build.Utilities.Task
    {
        private readonly string DEFAULT_OPTIONS_PLIST = "exportOptions.plist";

        [Required]
        public string XcodeFolder { get; set; }

        [Required]
        public string OutputDir { get; set; }

        [Required]
        public string ArchiveDir { get; set; }

        [Required]
        public string ArchiveName { get; set; }

        [Required]
        public string IpaName { get; set; }

        public string OptionsPlist { get; set; }

        public override bool Execute()
        {
            if (!Platform.IsApple())
            {
                Log.LogWarning("[Pack Ipa] Command only available on OSX.");
                return true;
            }

            // Default is that 'Options.plist' file was copied to dll output folder
            if (string.IsNullOrEmpty(OptionsPlist))
            {
                OptionsPlist = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), DEFAULT_OPTIONS_PLIST);
            }

            string arguments = string.Format(
                        "-exportArchive -archivePath \"{0}\" -exportPath \"{1}/\" -exportOptionsPlist \"{2}\" -allowProvisioningUpdates",
                        Path.Combine(Path.GetFullPath(ArchiveDir), ArchiveName + ".xcarchive"),
                        Path.GetFullPath(OutputDir),
                        Path.GetFullPath(OptionsPlist));

            Log.LogMessage("[Pack Ipa] Exporting Archive with arguments: '{0}'", arguments);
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
                    Arguments = arguments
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
            
            RelabelIpa();

            Log.LogMessage(MessageImportance.High, "[Pack Ipa] Process complete {0}", 
                proc.ExitCode);
            return proc.ExitCode == 0;
        }

        private void RelabelIpa()
        {
            DirectoryInfo dir = new DirectoryInfo(Path.GetFullPath(OutputDir));
            foreach (FileInfo f in dir.GetFiles("Unity-iPhone.ipa"))
            {
                string newName = Path.Combine(f.DirectoryName, string.Format("{0}{1}", IpaName, f.Extension));
                Log.LogMessage(MessageImportance.High, "[Pack Ipa] Relabeling {0} -> {1}", f.FullName, newName);
                File.Move(f.FullName, newName);
            }
        }
    }
}
