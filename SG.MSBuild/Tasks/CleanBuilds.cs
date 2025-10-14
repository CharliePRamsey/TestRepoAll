//-----------------------------------------------------------------
//  Copyright © 2013 Schell Games, LLC. All Rights Reserved. 
//
//  Author: Eric S. Policaro
//  Date:   11/18/2013
//-----------------------------------------------------------------
using System;
using System.IO;
using System.Linq;
using Microsoft.Build.Framework;

namespace SG.MSBuild.Tasks
{
    public class CleanBuilds : Microsoft.Build.Utilities.Task
    {
        /// <summary>
        /// Do not clean up builds created within this many days of today.
        /// </summary>
        public int KeepAllBuilds { get; set; } = 2;

        /// <summary>
        /// Do not clean up one build per day for builds created within this many days of today.
        /// Defers to the KeepAllBuilds rule.
        /// </summary>
        public int KeepOneBuildPerDay { get; set; } = 7;

        /// <summary>
        /// Do not clean up one build per week for builds created within this many days of today.
        /// Defers to KeepOneBuildPerDay and KeepAllBuilds rules. 
        /// </summary>
        public int KeepOneBuildPerWeek { get; set; } = 30;

        [Required]
        public string DestinationDirectory { get; set; }

        /// <summary>
        /// Either "files", "folders", or "both", which specifies what to clean up.
        /// </summary>
        public string Mode { get; set; } = "folders";

        /// <summary>
        /// Include this tag in the name to skip deleting that build file or folder
        /// </summary>
        public string KeepTag { get; set; }

        /// <summary>
        /// If true, only builds meeting the KeepTag or KeepAllBuilds requirements will be kept.
        /// </summary>
        public bool AggressiveClean { get; set; } = false;

        /// <summary>
        /// If true, don't actually delete anything, but still generate log messages for what would be cleaned up.
        /// </summary>
        public bool Preview { get; set; } = false;

        private int _count = 0;

        private enum CleanMode
        {
            filesAndFolders,
            files,
            folders
        }
        private CleanMode _mode;

        public override bool Execute()
        {
            if (IsTaskValid())
            {
                _count = 0;
                CleanOldBuilds();
                return true;
            }

            return false;
        }

        private bool IsTaskValid()
        {
            if (KeepAllBuilds <= 0)
            {
                Log.LogError("[CleanBuilds] KeepAllBuilds filter must be an int larger than 0");
                return false;
            }

            if (AggressiveClean)
            {
                return true;
            }

            if (KeepOneBuildPerDay <= KeepAllBuilds)
            {
                Log.LogError($"[CleanBuilds] KeepOneBuildPerDay filter must be an int larger than KeepAllBuilds ({KeepAllBuilds})");
                return false;
            }

            if (KeepOneBuildPerWeek <= KeepOneBuildPerDay)
            {
                Log.LogError($"[CleanBuilds] KeepOneBuildPerWeek filter must be an int larger than KeepOneBuildPerDay ({KeepOneBuildPerDay})");
                return false;
            }

            if (Mode.Equals("files", StringComparison.OrdinalIgnoreCase))
            {
                _mode = CleanMode.files;
            }
            else if (Mode.Equals("folders", StringComparison.OrdinalIgnoreCase))
            {
                _mode = CleanMode.folders;
            }
            else if (Mode.Equals("both", StringComparison.OrdinalIgnoreCase))
            {
                _mode = CleanMode.filesAndFolders;
            }
            else
            {
                Log.LogError("[CleanBuilds] Mode was '{0}'. Must be 'files', 'folders', or 'both'", Mode);
                return false;
            }

            return true;
        }

        private void CleanOldBuilds()
        {
            var destInfo = new DirectoryInfo(DestinationDirectory);
            

            // the day of the year (1-366) from the last build that was kept
            // as a daily build. When -1, that means no daily builds have
            // been saved yet.
            int lastDailyKeepDay = -1;

            // the day of the year (1-366) from the last build that was kept
            // as a weekly build. When -1, that means no weekly builds have
            // been saved yet.
            int lastWeeklyKeepDay = -1;

            // the month of the year (1-12) from the last build that was kept
            // as a monthly build. When -1, that means no monthly builds have
            // been saved yet.
            int lastMonthlyKeepMonth = -1;

            Log.LogMessage("[CleanBuilds] {0} Cleaning old build {1} in {2}",
                Preview ? "--Preview--" : "",
                _mode == CleanMode.filesAndFolders ? "files and folders" : Mode,
                DestinationDirectory);

            Log.LogMessage("[CleanBuilds] {0} Keeping all builds created in the last {1} day{2}.",
                Preview ? "--Preview--" : "",
                KeepAllBuilds,
                KeepAllBuilds > 1 ? "s" : "");

            if (AggressiveClean)
            {
                Log.LogMessage("[CleanBuilds] {0} All additional builds will be removed due to aggressive clean.",
                    Preview ? "--Preview--" : "");
            }
            else
            {
                Log.LogMessage("[CleanBuilds] {0} Keeping one build per day for builds created in the last {1}-{2} days.",
                    Preview ? "--Preview--" : "",
                    KeepAllBuilds + 1,
                    KeepOneBuildPerDay);

                Log.LogMessage("[CleanBuilds] {0} Keeping one build per week for builds created in the last {1}-{2} days.",
                    Preview ? "--Preview--" : "",
                    KeepOneBuildPerDay + 1,
                    KeepOneBuildPerWeek);

                Log.LogMessage("[CleanBuilds] {0} Keeping one build per month for builds created more than {1} days ago.",
                    Preview ? "--Preview--" : "",
                    KeepOneBuildPerWeek);

                if (string.IsNullOrEmpty(KeepTag))
                {
                    Log.LogMessage("[CleanBuilds] {0} KeepTag tag is null/empty",
                        Preview ? "--Preview--" : "");
                }
            }
            
            // loop over file and folders, oldest first
            foreach (FileSystemInfo fsInfo in destInfo.GetFileSystemInfos().OrderBy(f => f.CreationTime))
            {
                // skip items that don't match mode
                if (fsInfo.Attributes.HasFlag(FileAttributes.Directory))
                {
                    if (_mode == CleanMode.files)
                    {
                        Log.LogMessage("[CleanBuilds] {0} skipping folder '{1}' as in files mode",
                            Preview ? "--Preview--" : "",
                            fsInfo.Name);
                        continue;
                    }
                }
                else
                {
                    // it is a file
                    if (_mode == CleanMode.folders)
                    {
                        Log.LogMessage("[CleanBuilds] {0} skipping file '{1}' as in folders mode",
                            Preview ? "--Preview--" : "",
                            fsInfo.Name);
                        continue;
                    }
                }

                try
                {
                    // skip items with the whitelist tag in their names
                    if (!string.IsNullOrEmpty(KeepTag) && fsInfo.Name.Contains(KeepTag.Trim()))
                    {
                        Log.LogMessage("[CleanBuilds] {0} Keeping {1} as it contains keep tag '{2}'",
                            Preview ? "--Preview--" : "",
                            fsInfo.Name,
                            KeepTag);
                        continue;
                    }

                    DateTime createdOn = fsInfo.CreationTime;
                    int createdDay = createdOn.DayOfYear;
                    int createdMonth = createdOn.Month;

                    TimeSpan elapsedTime = DateTime.Now - createdOn;
                    double elapsedDays = elapsedTime.TotalDays;
                    Log.LogMessage("[CleanBuilds] {0} '{1}' created {2:0.##} days ago on {3}",
                        Preview ? "--Preview--" : "",
                        fsInfo.Name,
                        elapsedDays,
                        createdOn.ToString("s"));

                    if (elapsedDays <= KeepAllBuilds)
                    {
                        Log.LogMessage("\t KEEP: Less than {0} day{1} old (KeepAllBuilds threshold)",
                            KeepAllBuilds,
                            KeepAllBuilds != 1 ? "s" : "");
                        continue;
                    }

                    if (AggressiveClean)
                    {
                        Log.LogMessage("\t CLEAN: Removing build older than {0} day(s) as part of AGGRESSIVE CLEAN.", KeepAllBuilds);
                        Delete(fsInfo);
                        continue;
                    }

                    // if within the threshold for keeping a build per day
                    if (elapsedDays <= KeepOneBuildPerDay)
                    {   
                        if (lastDailyKeepDay < 0)
                        {
                            // always save the first build found in the daily range, then
                            // compare the following builds' creation dates to determine
                            // when we've hit a new day
                            Log.LogMessage("\t KEEP: One per day (first hit)");
                            lastDailyKeepDay = createdDay;
                        }
                        else
                        {
                            if (createdDay == lastDailyKeepDay)
                            {
                                Log.LogMessage("\t CLEAN: Build has same creation day ({0}) as last kept daily build ({1})",
                                    createdDay,
                                    lastDailyKeepDay);
                                Delete(fsInfo);
                            }
                            else
                            {
                                Log.LogMessage("\t KEEP: Daily build found for new day {0} vs last daily kept build ({1})",
                                    createdDay,
                                    lastDailyKeepDay);
                                lastDailyKeepDay = createdDay;
                            }
                        }
                    }
                    // if within threshold for keeping a build per week
                    else if (elapsedDays <= KeepOneBuildPerWeek)
                    {
                        if (lastWeeklyKeepDay < 0)
                        {
                            // always save the first build found in the weekly range, then
                            // compare the following builds' creation dates to determine when we've
                            // crossed the threshold into a new week. Note that we are not
                            // respecting Sunday-Saturday weeks, just spans of 7 days.
                            Log.LogMessage("\t KEEP: One per week (first hit)");
                            lastWeeklyKeepDay = createdDay;
                        }
                        else
                        {
                            int sinceLast = Math.Abs(createdDay - lastWeeklyKeepDay);
                            if (sinceLast < 7)
                            {
                                Log.LogMessage("\t CLEAN: One per week and it has been only {0} day{1} (require 7+) since last kept build's day ({2}) and this build's day ({3})",
                                    sinceLast,
                                    sinceLast != 1 ? "s" : "",
                                    lastWeeklyKeepDay,
                                    createdDay);
                                Delete(fsInfo);
                            }
                            else
                            {
                                Log.LogMessage("\t KEEP: One per week and it has been {0} day{1} since last kept build's day ({2}) and this build's day ({3})",
                                    sinceLast,
                                    sinceLast != 1 ? "s" : "",
                                    lastWeeklyKeepDay,
                                    createdDay);
                                lastWeeklyKeepDay = createdDay;
                            }
                        }
                    }
                    else if (elapsedDays > KeepOneBuildPerWeek)
                    {
                        // always keep one build per month
                        if (lastMonthlyKeepMonth < 0)
                        {
                            // keep the first build found beyond the KeepOneBuildPerWeek threshold
                            Log.LogMessage("\t KEEP: One per month for month {0} of 12 (first hit)", createdMonth);

                            // remember which month so we can clean extra builds for this month
                            lastMonthlyKeepMonth = createdMonth;
                        }
                        else
                        {
                            if (createdMonth == lastMonthlyKeepMonth)
                            {
                                Log.LogMessage("\t CLEAN: Only one per month and monthly build already found for month {0} of 12.", createdMonth);
                                Delete(fsInfo);
                            }
                            else
                            {
                                Log.LogMessage("\t KEEP: One per month for month {0} of 12", createdMonth);
                                lastMonthlyKeepMonth = createdMonth;
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Log.LogWarning("[CleanBuilds] Exception: {0}\n{1}", ex.Message, ex.StackTrace);
                }
            }

            if (_count == 0)
                Log.LogMessage("[CleanBuilds] No builds to clean.");
        }

        private void Delete(FileSystemInfo fsInfo, string msg="")
        {
            if (fsInfo.Attributes.HasFlag(FileAttributes.Directory))
            {
                DirectoryInfo dirInfo = new DirectoryInfo(fsInfo.FullName);
                if (!Preview)
                {
                    DirUtil.ClearReadonlyFlags(dirInfo);
                    dirInfo.Delete(true);
                }
                if (string.IsNullOrEmpty(msg))
                    Log.LogMessage("\t\t Cleaning {0}", dirInfo.FullName);
                else
                    Log.LogMessage("\t\t Cleaning {0}, Reason: {1}", dirInfo.FullName, msg);
            }
            else // its a file
            {
                FileInfo fileInfo = new FileInfo(fsInfo.FullName);
                if (!Preview)
                {
                    fileInfo.IsReadOnly = false;
                    fileInfo.Delete();
                }

                if (string.IsNullOrEmpty(msg))
                {
                    Log.LogMessage("\t\t Cleaning {0}", fileInfo.FullName);
                }
                else
                {
                    Log.LogMessage("\t\t Cleaning {0}, Reason: {1}",
                        fileInfo.FullName,
                        msg);
                }
            }
            _count++;
        }
    }
}

