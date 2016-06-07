//-----------------------------------------------------------------
//  Copyright © 2013 Schell Games, LLC. All Rights Reserved. 
//
//  Author: Eric S. Policaro
//  Date:   11/18/2013
//-----------------------------------------------------------------
using System;
using System.IO;
using Microsoft.Build.Framework;

namespace SG.MSBuild.Tasks
{
    public class CleanBuilds : Microsoft.Build.Utilities.Task
    {
        [Required]
        public int DaysToKeepBuilds { get; set; }

        [Required]
        public string DestinationDirectory { get; set; }

        public override bool Execute()
        {
            CleanOldBuilds();
            return true;
        }

        private void CleanOldBuilds()
        {
            if (IsTaskInvalid())
            {
                Log.LogMessage(
                    "[Clean Build] Skipped. DaysToKeepBuilds must be > 0 and DestinationDirectory must be declared and exist on the filesystem." +
                    "\nDaysToKeepBuilds: {0}" +
                    "\nDestinationDirectory: {1}", DaysToKeepBuilds, DestinationDirectory);
                return;
            }

            var destInfo = new DirectoryInfo(DestinationDirectory);
            int count = 0;
            foreach (var subDir in destInfo.GetDirectories())
            {
                try
                {
                    TimeSpan elapsedTime = DateTime.Now - subDir.CreationTime;
                    if (elapsedTime.TotalDays > DaysToKeepBuilds)
                    {
                        DirUtil.ClearReadonlyFlags(subDir);
                        subDir.Delete(true);
                        Log.LogMessage("[Clean Build] Cleaning: {0}", subDir.FullName);
                        count++;
                    }
                }
                catch (Exception ex)
                {
                    Log.LogWarning("[Clean Build] Exception: {0}", ex.Message);
                }
            }

            if (count == 0)
                Log.LogMessage("[Clean Build] No builds to clean.");
        }

        private bool IsTaskInvalid()
        {
            return DaysToKeepBuilds < 0
                || string.IsNullOrEmpty(DestinationDirectory)
                || !Directory.Exists(DestinationDirectory);
        }
    }
}

