// ------------------------------------------------------------------------------
// Copyright © 2018 Schell Games, LLC. All Rights Reserved.
// 
// Contact: Eric Policaro
// 
// Created: 03/19/2018 11:09 AM
// ------------------------------------------------------------------------------

using System.IO;
using Microsoft.Build.Framework;

namespace SG.MSBuild.Tasks
{
    public class StrReplace : Microsoft.Build.Utilities.Task
    {
        [Required]
        public string SourceFile { get; set; }
        
        [Required]
        public string Old { get; set; }

        [Required]
        public string New { get; set; }

        public bool IgnoreEmptyValue { get; set; }

        public const string IniExt = ".ini";

        public override bool Execute()
        {
            if (string.IsNullOrEmpty(Old))
            {
                Log.LogError("[StrReplace] Key field may not be empty");
                return false;
            }

            if (!IgnoreEmptyValue && string.IsNullOrEmpty(New))
            {
                Log.LogWarning("[StrReplace] New provided was null/empty. This is valid, but may be ane error (set IgnoreEmptyValue if not)");
            }

            if (File.Exists(SourceFile))
            {
                return UpdateDLL();
            }

            Log.LogError($"[StrReplace] Path provided does not exist! '{SourceFile}'");
            return false;
        }

        private bool UpdateDLL()
        {
            var file = new FileInfo(SourceFile);
            var lines = File.ReadAllText(file.FullName);
            var newText = lines.Replace(Old, New);

            if (newText.Contains(New))
            {
                File.WriteAllText(file.FullName, newText);
                Log.LogMessage(MessageImportance.High, $"[StrReplace] String Replaced updated: {Old} -> {New}");
                return true;
            }

            Log.LogError($"[StrReplace] Text '{Old}' not found in '{SourceFile}'");
            return false;
        }
    }
}