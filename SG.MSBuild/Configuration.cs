// ------------------------------------------------------------------------------
//  Copyright © 2015 Schell Games, LLC. All Rights Reserved.
//
//  Contact: Eric Policaro
//
//  Created: 12/3/2015 1:29:41 PM
// ------------------------------------------------------------------------------

using System;

namespace SG.MSBuild
{
    /// <summary>
    /// Utilities for working with software configuration types and strings.
    /// </summary>
    public static class Configuration
    {
        /// <summary>
        /// Gets the string used to indicate a debug build
        /// </summary>
        public static string Debug { get { return "debug"; } }

        /// <summary>
        /// Gets the string used to indicate a release build
        /// </summary>
        public static string Release { get { return "release"; } }

        /// <summary>
        /// Determines whether the specified configuration is valid.
        /// Valid confugrations are "release" and "debug". This check
        /// is not case sensitive.
        /// </summary>
        /// <param name="config">The configuration.</param>
        /// <returns>True if config is <b>debug</b> o r<b>release</b> (not case sensitive); False otherise</returns>
        public static bool IsValid(string config)
        {
            return IsDebug(config) || IsRelease(config);
        }

        /// <summary>
        /// Determines whether the specified configuration is debug.
        /// </summary>
        /// <param name="config">The configuration.</param>
        /// <returns>True if config is <b>debug</b>; False otherwise</returns>
        public static bool IsDebug(string config)
        {
            return ConfigMatchesStringIgnoreCase(config, Debug);
        }

        /// <summary>
        /// Determines whether the specified configuration is release.
        /// </summary>
        /// <param name="config">The configuration.</param>
        /// <returns>True if config is <b>release</b>; False otherwise</returns>
        public static bool IsRelease(string config)
        {
            return ConfigMatchesStringIgnoreCase(config, Release);
        }

        private static bool ConfigMatchesStringIgnoreCase(string config, string match)
        {
            return string.Compare(config, match, StringComparison.OrdinalIgnoreCase) == 0;
        }
    }
}
