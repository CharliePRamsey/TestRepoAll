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
    public class IniEdit : Microsoft.Build.Utilities.Task
    {
        [Required]
        public string SourceFile { get; set; }
        
        [Required]
        public string Key { get; set; }

        [Required]
        public string Value { get; set; }

        public bool IgnoreEmptyValue { get; set; }

        public const string IniExt = ".ini";

        public override bool Execute()
        {
            if (string.IsNullOrEmpty(Key))
            {
                Log.LogError("[IniEdit] Key field may not be empty");
                return false;
            }

            if (!IgnoreEmptyValue && string.IsNullOrEmpty(Value))
            {
                Log.LogWarning("[IniEdit] Value provided was null/empty. This is valid, but may be ane error (set IgnoreEmptyValue if not)");
            }

            if (File.Exists(SourceFile))
            {
                if (Path.GetExtension(SourceFile) == IniExt)
                {
                    return UpdateDLL();
                }

                Log.LogError($"[IniEdit] {SourceFile} is not a ini!");
                return false;
            }

            Log.LogError($"[IniEdit] Path provided does not exist! '{SourceFile}'");
            return false;
        }

        private bool UpdateDLL()
        {
            var file = new FileInfo(SourceFile);
            if (IniUtil.ReplaceValue(file, Key, Value))
            {
                Log.LogMessage(MessageImportance.High, $"[IniEdit] Prop updated: {Key} -> {Value}");
                return true;
            }

            Log.LogError($"[IniEdit] Key '{Key}' not found in '{SourceFile}'");
            return false;
        }
    }
}