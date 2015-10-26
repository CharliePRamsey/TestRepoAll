// ------------------------------------------------------------------------------
//  Copyright © 2015 Schell Games, LLC. All Rights Reserved.
//
//  Contact: Eric Policaro
//
//  Created: October 16 2015
// ------------------------------------------------------------------------------
//
using System;
using Microsoft.Build.Framework;
using System.Diagnostics;

namespace SG.MSBuild
{
    public class PerforceRevision : Microsoft.Build.Utilities.Task
    {
        [Required]
        public string Username { get; set; }

        [Required]
        public string Project { get; set; }

        [Required]
        public string Host { get; set; }

        [Required]
        public string Workspace { get; set; }

        [Output]
        public int Revision { get; set; }

        public override bool Execute()
        {
            var info = new PerforceInfo
            {
                Username = Username,
                Project = Project,
                Host = Host,
                Workspace = Workspace
            };

            var perforce = new PerforceRevisionProvider(info);

            Revision = perforce.GetRevision();
            return true;
        }
    }
}

