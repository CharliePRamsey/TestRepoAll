// ------------------------------------------------------------------------------
//  Copyright © 2015 Schell Games, LLC. All Rights Reserved.
//
//  Contact: Eric Policaro
//
//  Created: October 16 2015
// ------------------------------------------------------------------------------

namespace SG.MSBuild
{
    /// <summary>
    /// Information required to open a perforce connection.
    /// </summary>
    public class PerforceInfo
    {
        /// <summary>
        /// Gets or sets the username.
        /// </summary>
        public string Username { get; set; }

        /// <summary>
        /// Gets or sets the workspace. Workspace(client) must be owned by <see cref="Username"/>.
        /// </summary>
        public string Workspace { get; set; }

        /// <summary>
        /// Gets or sets the Perforce host URL.
        /// </summary>
        public string Host { get; set; }

        /// <summary>
        /// Gets or sets the project name (perforce depot folder //depot/{{Project}}).
        /// </summary>
        public string Project { get; set; }

        /// <summary>
        /// Determines whether the information is completely filled out.
        /// Empty/null entries are not allowed in any field when connecting to perforce.
        /// </summary>
        /// <returns><b>true</b> if all fields have values (not null or empty), <b>false</b> otherwise</returns>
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

