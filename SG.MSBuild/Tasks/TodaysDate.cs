// ------------------------------------------------------------------------------
// Copyright © 2018 Schell Games, LLC. All Rights Reserved.
// 
// Contact: Eric Policaro
// 
// Created: 03/19/2018 11:52 AM
// ------------------------------------------------------------------------------

using System;
using Microsoft.Build.Framework;

namespace SG.MSBuild.Tasks
{
    public class TodaysDate : Microsoft.Build.Utilities.Task
    {
        public const string StandardFormat = "yyyy-MM-dd";

        public string Format { get; set; } 
    
        [Output]
        public string Today { get; set; }

        public override bool Execute()
        {
            string f = string.IsNullOrEmpty(Format) ? StandardFormat : Format;
            Today = DateTime.Now.ToString(f);
            return true;
        }
    }
}