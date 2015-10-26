// ------------------------------------------------------------------------------
//  Copyright © 2015 Schell Games, LLC. All Rights Reserved.
//
//  Contact: Eric Policaro
//
//  Created: October 16 2015
// ------------------------------------------------------------------------------
//
using System;

namespace SG.MSBuild
{
    public class PerforceInfo
    {
        public string Username { get; set; }
        public string Workspace { get; set; }
        public string Host { get; set; }
        public string Project { get; set; }

        public bool IsValid()
        {
            if(string.IsNullOrEmpty(Username)
                || string.IsNullOrEmpty(Workspace)
                || string.IsNullOrEmpty(Host)
                || string.IsNullOrEmpty(Project))
            {
                return false;
            }

            return true;
        }
    }
}

