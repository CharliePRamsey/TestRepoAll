// ------------------------------------------------------------------------------
//  Copyright © 2015 Schell Games, LLC. All Rights Reserved.
//
//  Contact: Eric Policaro
//
//  Created: 10/15/2015 2:57:41 PM
// ------------------------------------------------------------------------------

using System;

namespace SG.MSBuild
{
    public static class Platform
    {
        public static bool IsApple()
        {
            return Environment.OSVersion.Platform == PlatformID.MacOSX ||
                   Environment.OSVersion.Platform == PlatformID.Unix;
        }

        public static bool IsMobileExtension(string ext)
        {
            return (ext == ".apk" || ext == ".ipa");
        }
    }
    
}
