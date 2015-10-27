// ------------------------------------------------------------------------------
//  Copyright © 2015 Schell Games, LLC. All Rights Reserved.
//
//  Contact: Eric Policaro
//
//  Created: 10/15/2015 2:57:41 PM
// ------------------------------------------------------------------------------

using System;
using System.Diagnostics;

namespace SG.MSBuild
{
    /// <summary>
    /// Methods that should be used when dealing with cross platform code.
    /// </summary>
    public static class Platform
    {
        /// <summary>
        /// Determines whether the current platform is Apple/OSX.
        /// </summary>
        /// <returns><b>true</b> if using Apple/OSX, <b>false</b> otherwise</returns>
        public static bool IsApple()
        {
            return Environment.OSVersion.Platform == PlatformID.MacOSX ||
                   Environment.OSVersion.Platform == PlatformID.Unix;
        }

        /// <summary>
        /// Determines whether the given extension is a valid mobile app file extension.
        /// The valid options are ".apk" and ".ipa" (dot character must be included).
        /// </summary>
        /// <remarks>
        /// This function assumes the leading dot is included in the file extension 
        /// to match the functionality provided by <see cref="System.IO.FileInfo.Extension"/>.
        /// </remarks>
        /// <param name="ext">Extension to check (include leading dot)</param>
        /// <returns><b>true</b> if the file is an Android or iOS app, <b>false</b> otherwise</returns>
        public static bool IsMobileExtension(string ext)
        {
            return (ext == ".apk" || ext == ".ipa");
        }

        /// <summary>
        /// Gets the version of SchellBuild currently in use.
        /// </summary>
        /// <returns>Assembly version</returns>
        /// <param name="path">Path to the assembly</param>
        public static Version GetBuildVersion(string path)
        {
            var versionString = FileVersionInfo.GetVersionInfo(path).ProductVersion;
            return new Version(versionString);
        }
    }    
}
