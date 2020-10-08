// ------------------------------------------------------------------------------
// Copyright © 2018 Schell Games, LLC. All Rights Reserved.
// 
// Contact: Eric Policaro
// 
// Created: 10/16/2018 11:19 AM
// ------------------------------------------------------------------------------

using System;
using System.IO;
using Microsoft.Build.Framework;

using System.IO.Compression;

namespace SG.MSBuild.Tasks
{
    public class ZipFolder : Microsoft.Build.Utilities.Task
    {
        [Required]
        public string SourceDir { get; set; }

        [Required]
        public string OutputZip { get; set; }

        public bool IncludeBaseDirectory { get; set; }

        public override bool Execute()
        {
            if (Path.GetExtension(OutputZip) != ".zip")
            {
                Log.LogError("[ZipFolder] Property 'OutputZip' must be a zip file path (end in the .zip extension)");
                return false;
            }
            try
            {
                if (File.Exists(OutputZip))
                {
                    File.Delete(OutputZip);
                }

                Log.LogMessage($"[ZipFolder] {SourceDir} -> {OutputZip}");   
                ZipFile.CreateFromDirectory(SourceDir, OutputZip, CompressionLevel.Fastest, IncludeBaseDirectory);
                return true;
            }
            catch (IOException ioe)
            {
                Log.LogError("[ZipFolder] I/O Error");
                Log.LogErrorFromException(ioe);
                return false;
            }
            catch (Exception ex)
            {
                Log.LogErrorFromException(ex);
                return false;
            }
        }
    }
}