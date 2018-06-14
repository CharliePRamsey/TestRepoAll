// ------------------------------------------------------------------------------
// Copyright © 2018 Schell Games, LLC. All Rights Reserved.
// 
// Contact: Eric Policaro
// 
// Created: 01/19/2018 3:26 PM
// ------------------------------------------------------------------------------

using System.Diagnostics;
using System.IO;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;

namespace SG.MSBuild.Tasks
{
    public abstract class EngineTask : Task
    {
        [Required] public string RequiredVersion { get; set; }

        [Required] public string Platform { get; set; }

        [Required] public string OutputPath { get; set; }

        public string Config { get; set; }

        public bool UseVersionStrict { get; set; }

        public string EngineOverride { get; set; }

        protected void OnProcessOutput(object sender, DataReceivedEventArgs a)
        {
            if (!string.IsNullOrEmpty(a.Data))
                Log.LogMessage(MessageImportance.High, "{0}", a.Data);
        }

        protected void OnProcessError(object sender, DataReceivedEventArgs a)
        {
            if (!string.IsNullOrEmpty(a.Data))
                Log.LogWarning(a.Data);
        }

        protected virtual bool HasValidOverride()
        {
            return !string.IsNullOrEmpty(EngineOverride) && File.Exists(EngineOverride);
        }
    }
}