//-----------------------------------------------------------------
//  Copyright © 2020 Schell Games, LLC. All Rights Reserved. 
//
//  Author: Rob Gordon
//  Date:   10/05/2020
//-----------------------------------------------------------------

using System;
using System.IO;
using System.Linq;
using Microsoft.Build.Framework;

namespace SG.MSBuild.Tasks
{
    /// <summary>
    /// Clean up a folder by removing all the the most recent folders or files. Assumes that
    /// the destination folder contains just folders or just files. A mix will prevent any 
    /// changes.
    /// </summary>
    public class KeepLatest : Microsoft.Build.Utilities.Task
    {
        /// <summary>
        /// The directory to clean up.
        /// </summary>
        [Required]
        public string DestinationFolder { get; set; }

        /// <summary>
        /// Either "files" or "folders", which specifies what to clean up.
        /// </summary>
        [Required]
        public string Mode { get; set; } = "files";

        /// <summary>
        /// Keep this many of the most recent folders or files. For example, if set to 2,
        /// keep the 2 most recent folders or files.
        /// </summary>
        public int KeepCount { get; set; } = 1;

        /// <summary>
        /// If true, don't actually delete anything, but still generate log messages for what would be cleaned up.
        /// </summary>
        public bool Preview { get; set; } = false;

        private enum CleanMode
        {
            files,
            folders
        }
        private CleanMode _mode;

        public override bool Execute()
        {
            if (IsTaskValid())
                return CleanFolder();
            else
                return false;
        }

        private bool IsTaskValid()
        {
            if (KeepCount < 0)
            {
                Log.LogError("[KeepLatest] KeepCount must be 0 or greater.");
                return false;
            }
            if (Mode.Equals("files", StringComparison.OrdinalIgnoreCase))
            {
                _mode = CleanMode.files;
            }
            else if  (Mode.Equals("folders", StringComparison.OrdinalIgnoreCase))
            {
                _mode = CleanMode.folders;
            }
            else
            {
                Log.LogError("[KeepLatest] Mode was '{0}'. Must be 'files' or 'folders'", Mode);
                return false;
            }
            return true;
        }

        /// <summary>
        /// Returns true if clean was successful and false if an error ocurred.
        /// </summary>
        private bool CleanFolder()
        {
            Log.LogMessage("[KeepLatest] {0} Keeping {1} most recent {2} in {3} and deleting the rest.",
                Preview ? "--Preview--" : "",
                KeepCount,
                Mode,
                DestinationFolder);

            DirectoryInfo destInfo = new DirectoryInfo(DestinationFolder);
            int keptCount = 0;

            if (_mode == CleanMode.files)
            {    
                foreach (FileInfo fileInfo in destInfo.GetFiles().OrderByDescending(f => f.CreationTime))
                {
                    try
                    { 
                        if (keptCount < KeepCount)
                        {
                            keptCount++;
                            Log.LogMessage("[KeepLatest] {0}  Keeping file '{1}' created at {2} ({3} of {4})",
                                Preview ? "--Preview--" : "",
                                fileInfo.Name,
                                fileInfo.CreationTime.ToString("s"),
                                keptCount,
                                KeepCount);
                        }
                        else
                        {
                            Log.LogMessage("[KeepLatest] {0} Deleting file '{1}' created at {2}",
                                Preview ? "--Preview--" : "",
                                fileInfo.Name,
                                fileInfo.CreationTime.ToString("s"));
                            if (!Preview)
                            {
                                fileInfo.IsReadOnly = false;
                                fileInfo.Delete();
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Log.LogWarning("[KeepLatest] Exception: {0}\n{1}", ex.Message, ex.StackTrace);
                    }
                }
            }
            else // folders mode
            {
                // get folders, working with most-recently created first
                foreach (DirectoryInfo subDir in destInfo.GetDirectories().OrderByDescending(d => d.CreationTime))
                {
                    //Log.LogMessage("Folder '{0}' created at '{1}'", subDir.Name, subDir.CreationTime.ToString("s"));
                    try
                    {
                        if (keptCount < KeepCount)
                        {
                            keptCount++;
                            Log.LogMessage("[KeepLatest] {0}  Keeping folder '{1}' created at {2} ({3} of {4})",
                                Preview ? "--Preview--" : "",
                                subDir.Name,
                                subDir.CreationTime.ToString("s"),
                                keptCount,
                                KeepCount);
                        }
                        else
                        {
                            Log.LogMessage("[KeepLatest] {0} Deleting folder '{1}' created at {2}",
                                Preview ? "--Preview--" : "",
                                subDir.Name,
                                subDir.CreationTime.ToString("s"));
                            if (!Preview)
                            {
                                DirUtil.ClearReadonlyFlags(subDir);
                                subDir.Delete(true);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Log.LogWarning("[KeepLatest] Exception: {0}\n{1}", ex.Message, ex.StackTrace);
                    }
                }
            }
            return true;
        }
    }
}
