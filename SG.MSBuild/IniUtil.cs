// ------------------------------------------------------------------------------
// Copyright © 2018 Schell Games, LLC. All Rights Reserved.
// 
// Contact: Eric Policaro
// 
// Created: 03/19/2018 10:58 AM
// ------------------------------------------------------------------------------

using System.IO;
using System.Linq;

namespace SG.MSBuild
{
    public static class IniUtil
    {
        public static bool ReplaceValue(FileInfo file, string key, string value)
        {
            var lines = File.ReadAllLines(file.FullName).ToList();
            int result = lines.FindIndex(s => s.StartsWith(key));
            if (result >= 0)
            {
                lines[result] = $"{key}={value}{System.Environment.NewLine}";
                File.WriteAllLines(file.FullName, lines);
                return true;
            }

            return false;
        }
    }
}