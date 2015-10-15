//-----------------------------------------------------------------
//  Copyright © 2012 Schell Games, LLC. All Rights Reserved. 
//
//  Author: William Roberts
//  Date:   04/15/2012
//-----------------------------------------------------------------

using System;

namespace SG.MSBuild.Unity
{
    public static class SystemDirectory
    {
        /// <summary>
        /// This method provides a way to ensure the x86 version of the "Program Files"
        /// directory is returned no matter if you are running a 32 or 64 bit version
        /// of Windows.
        /// </summary>
        /// <returns>
        /// A file path.
        /// </returns>
        public static string GetProgramFilesX86Directory()
        {
            if (Environment.Is64BitOperatingSystem)
            {
                // Get the location of the systems "Program Files(x86)" directory.
                return Environment.GetEnvironmentVariable("ProgramFiles(x86)");
            }

            // Get the normal "Program Files" directory.
            return Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        }

        public static string[] GetProgramDirectories()
        {
            string[] dirs;
            if (Environment.OSVersion.Platform == PlatformID.MacOSX ||
                Environment.OSVersion.Platform == PlatformID.Unix)
            {
                dirs = new[] {
                    Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)
                };
            }
            else
            {
                dirs = new [] {
                    "C:\\Program Files",
                    "C:\\Program Files (x86)"
                };
            }

            return dirs;
        }
    }
}
