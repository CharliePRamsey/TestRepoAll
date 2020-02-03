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
        public int KeepAllBuilds { get; set; } = 2;

        public int KeepOneBuildPerDay { get; set; } = 7;

        public int KeepOneBuildPerWeek { get; set; } = 30;

        [Required]
        public string DestinationDirectory { get; set; }

        public string WhitelistTag { get; set; }

        public bool AggressiveClean { get; set; } = false;

        private int _count = 0;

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
                Log.LogError("KeepAllBuilds filter must be an int larger than 0");
                return false;
            }

            if (AggressiveClean)
            {
                return true;
            }

            if (KeepOneBuildPerDay <= KeepAllBuilds)
            {
                Log.LogError($"KeepOneBuildPerDay filter must be an int larger than KeepAllBuilds ({KeepAllBuilds})");
                return false;
            }

            if (KeepOneBuildPerWeek <= KeepOneBuildPerDay)
            {
                Log.LogError($"KeepOneBuildPerWeek filter must be an int larger than KeepOneBuildPerDay ({KeepOneBuildPerDay})");
                return false;
            }

            return true;
        }

        private void CleanOldBuilds()
        {
            var destInfo = new DirectoryInfo(DestinationDirectory);
            int lastDayChecked = -1;
            int lastMonthChecked = -1;
            bool foundDaily = false;

            if (string.IsNullOrEmpty(WhitelistTag))
            {
                Log.LogWarning($"[Clean Build] Whitelist tag is null/empty");
            }

            foreach (DirectoryInfo subDir in destInfo.GetDirectories().OrderBy(d => d.CreationTime))
            {
                try
                {
                    if (!string.IsNullOrEmpty(WhitelistTag) && subDir.Name.Contains(WhitelistTag.Trim()))
                    {
                        Log.LogMessage($"[Clean Build] Whitelist, clean skipped: {subDir.Name}");
                        continue;
                    }
                    
                    DateTime createdOn = subDir.CreationTime;
                    int currentDay = createdOn.DayOfYear;
                    if (lastDayChecked < 0)
                        lastDayChecked = currentDay;

                    int currentMonth = createdOn.Month;

                    TimeSpan elapsedTime = DateTime.Now - createdOn;
                    double elapsedDays = elapsedTime.TotalDays;
                    Log.LogMessage(MessageImportance.Low, $"[Clean Build] Elapsed Days for '{subDir.Name}': {elapsedDays}");
                    if (elapsedDays <= KeepAllBuilds)
                    {
                        Log.LogMessage(MessageImportance.Low, "\t Keep: All days filter");
                        continue;
                    }

                    if(AggressiveClean)
                    {
                        DeleteSubdir(subDir, $"Aggressive clean, removing build older than ${KeepAllBuilds} day(s)");
                        continue;
                    }

                    if (elapsedDays <= KeepOneBuildPerDay)
                    {
                        if (lastDayChecked == currentDay)
                        {
                            if (foundDaily)
                            {
                                DeleteSubdir(subDir, "One per day");
                            }
                            else
                            {
                                Log.LogMessage(MessageImportance.Low, "\t Keep: One per day");
                                foundDaily = true;
                            }
                        }
                        else
                        {
                            foundDaily = false;
                        }

                        lastDayChecked = currentDay;
                    }
                    else if (elapsedDays <= KeepOneBuildPerWeek)
                    {
                        int sinceLast = Math.Abs(currentDay - lastDayChecked);
                        if (sinceLast < 7)
                        {
                            DeleteSubdir(subDir, "One per week");
                        }
                        else
                        {
                            Log.LogMessage(MessageImportance.Low, "\t Keep: One per week");
                            lastDayChecked = currentDay;
                        }
                    }
                    else if (elapsedDays > KeepOneBuildPerWeek)
                    {
                        if (lastMonthChecked < 0)
                        {
                            Log.LogMessage(MessageImportance.Low, "\t Keep: One per month");
                            lastMonthChecked = currentMonth;
                        }
                        else
                        {
                            if (currentMonth == lastMonthChecked)
                            {
                                DeleteSubdir(subDir, "One per month");
                            }
                        }
                    }
                    
                    lastMonthChecked = currentMonth;
                }
                catch (Exception ex)
                {
                    Log.LogWarning("[Clean Build] Exception: {0}\n{1}", ex.Message, ex.StackTrace);
                }
            }

            if (_count == 0)
                Log.LogMessage("[Clean Build] No builds to clean.");
        }

        private void DeleteSubdir(DirectoryInfo subDir, string msg="")
        {
            DirUtil.ClearReadonlyFlags(subDir);
            subDir.Delete(true);
            if (string.IsNullOrEmpty(msg))
            {
                Log.LogMessage("[Clean Build] Cleaning: {0}", subDir.FullName);
            }
            else
            {
                Log.LogMessage("[Clean Build] Cleaning: {0}, Reason: {1}", subDir.FullName, msg);
            }
            
            _count++;
        }
    }
}

