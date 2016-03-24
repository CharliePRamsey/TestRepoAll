// ------------------------------------------------------------------------------
//  Copyright © 2015 Schell Games, LLC. All Rights Reserved.
//
//  Contact: Eric Policaro
//
//  Created: October 16 2015
// ------------------------------------------------------------------------------

using Microsoft.Build.Framework;

namespace SG.MSBuild.Tasks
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
        
        public string P4Path { get; set;}

        [Output]
        public int Revision { get; set; }

        public override bool Execute()
        {
            var perforce = new PerforceRevisionProvider(new PerforceInfo
            {
                Username = Username,
                Project = Project,
                Host = Host,
                Workspace = Workspace,
                P4Path = P4Path
            });

            Revision = perforce.GetRevision();
            foreach(string err in perforce.Errors)
            {
                Log.LogError(err);
            }
            
            return true;
        }
    }
}

