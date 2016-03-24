// ------------------------------------------------------------------------------
//  Copyright © 2015 Schell Games, LLC. All Rights Reserved.
//
//  Contact: Eric Policaro
//
//  Created: October 16 2015
// ------------------------------------------------------------------------------

using System.Collections.Generic;

namespace SG.MSBuild
{
    /// <summary>
    /// Classes implementing this interface can provide versioning information
    /// from a version control system repository.
    /// </summary>
    public interface IRevisionProvider
    {
        /// <summary>
        /// Gets the most recent (HEAD) revision of the repository.
        /// </summary>
        /// <returns>Revision number</returns>
        int GetRevision();
        
        /// <summary>
        /// Gets any errors that ocurred while retrieving the revision number.
        /// </summary>
        IEnumerable<string> Errors { get; }
    }
}