// ------------------------------------------------------------------------------
// Copyright © 2018 Schell Games, LLC. All Rights Reserved.
// 
// Contact: Eric Policaro
// 
// Created: 06/14/2018 11:12 AM
// ------------------------------------------------------------------------------

namespace SG.MSBuild
{
    /// <summary>
    /// Exceptions thrown that are specific to SG build tasks and practices
    /// </summary>
    public class BuildException : System.Exception
    {
        public BuildException(string message) : base(message)
        {
        }

        public BuildException()
        {
        }
    }
}