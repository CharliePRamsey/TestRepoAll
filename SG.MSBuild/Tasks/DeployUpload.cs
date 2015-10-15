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
        public string PathToFile { get; set; }

        public string Configuration { get; set; }

        public override bool Execute()
        {
            if (string.IsNullOrEmpty(Configuration))
                Configuration = "debug";

            var file = new FileInfo(PathToFile);
            if (!file.Exists)
            {
                Log.LogError("[Deploy] No app located here: {0}", PathToFile);
                return false;
            }

            if (!ValidateFile(file))
            {
                Log.LogError("[Deploy] File is not valid (must be ipa or apk): {0}", PathToFile);
                return false;
            }


            Log.LogMessage(MessageImportance.High, "[Deploy] Uploading {0} to {1}", PathToFile);

            return true;
        }

        private bool ValidateFile(FileInfo file)
        {
            return Platform.IsMobileExtension(file.Extension);
        }
    }
}
