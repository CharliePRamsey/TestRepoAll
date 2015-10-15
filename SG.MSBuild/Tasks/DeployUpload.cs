// ------------------------------------------------------------------------------
//  Copyright © 2015 Schell Games, LLC. All Rights Reserved.
//
//  Contact: Eric Policaro
//
//  Created: 10/15/2015 3:11:53 PM
// ------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Build.Framework;
using System.IO;

namespace SG.MSBuild.Tasks
{
    public class DeployUpload : Microsoft.Build.Utilities.Task
    {
        [Required]
        public string Url { get; set; }

        [Required]
        public string SourceDirectory { get; set; }

        [Required]
        public string Platform { get; set; }

        public string Configuration { get; set; }

        public override bool Execute()
        {
            if (string.IsNullOrEmpty(Configuration))
                Configuration = "debug";

            if (!ValidatePlatform())
            {
                Log.LogError("[Deploy] Platform not valid ({0}), must be iOS or Android", Platform);
                return false;
            }

            var dir = new DirectoryInfo(SourceDirectory);
            if (!dir.Exists)
            {
                Log.LogError("[Deploy] {0}, does not exist", dir);
                return false;
            }

            FileInfo appFile = GetApppFile(dir);
            if (appFile == null)
            {
                Log.LogError("[Deploy] No {0} app found in the given folder '{1}'", Platform, SourceDirectory);
                return false;
            }

            Log.LogMessage(MessageImportance.High, "[Deploy] Uploading {0} to {1}", appFile, Url);

            return true;
        }

        private bool ValidatePlatform()
        {
            return Enum.TryParse(Platform, true, out _mobilePlatform);
        }

        private FileInfo GetApppFile(DirectoryInfo dir)
        {
            if (MobilePlatform.iOS == _mobilePlatform)
            {
                return GetFirstFile(dir, "*.ipa");
            }
            
            if (MobilePlatform.Android == _mobilePlatform)
            {
                return GetFirstFile(dir, "*.apk");
            }

            throw new Exception("Platform is not valid, make sure everything parsed correctly.");
        }

        private FileInfo GetFirstFile(DirectoryInfo dir, string pattern)
        {
            return dir.EnumerateFiles(pattern, SearchOption.TopDirectoryOnly)
                      .FirstOrDefault(); 
        }

        private MobilePlatform _mobilePlatform;
    }
}
