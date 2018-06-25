// ------------------------------------------------------------------------------
// Copyright © 2018 Schell Games, LLC. All Rights Reserved.
// 
// Contact: Eric Policaro
// 
// Created: 03/07/2018 4:43 PM
// ------------------------------------------------------------------------------

using System;
using System.IO;
using System.Linq;
using Microsoft.Build.Framework;

namespace SG.MSBuild.Unreal
{
    public class MLBatchUpdate : Microsoft.Build.Utilities.Task
    {
        [Required]
        public string SourceDir { get; set; }

        [Required]
        public string ProductName { get; set; }

	    public string Config { get; set; } = "Development";
        
        public string LabeledName { get; set; }

        public string SDKPath { get; set; }

        private string DefaultSDK => @"C:\MagicLeap\mlsdk";

        private string SDK => SDKPath ?? DefaultSDK;

        public override bool Execute()
        {
	        Config = UnrealConfig.TranslateConfigForUnreal(Config);
	        if (UnrealConfig.IsShippingConfig(Config))
	        {
		        ProductName = $"{ProductName}-Lumin-Shipping";
	        }
			
            string file = $"{ProductName}.mpk";
            if (string.IsNullOrEmpty(LabeledName))
            {
                if (!File.Exists(Path.Combine(SourceDir, file)))
                {
                    string first = Directory.EnumerateFiles(SourceDir, "*.mpk").FirstOrDefault();
                    if (!string.IsNullOrEmpty(first))
                    {
                        file = Path.GetFileName(first);
                    }
                    else
                    {
                        Log.LogError("No mpk in this folder!");
                        return false;
                    }
                }
            }
            else
            {
                if (File.Exists(Path.Combine(SourceDir, LabeledName)))
                {
                    file = Path.GetFileName(LabeledName);
                }
                else
                {
                    Log.LogError("Provided mpk '{0}' does not exist", LabeledName);
                }
            }

	        string batchPath = Path.Combine(SourceDir, $"Install_{ProductName}.bat");
            if (File.Exists(batchPath))
            {
                string bat = $@"@echo off
setlocal
set MLSDK=%MLSDK%
if ""%MLSDK%""=="""" set MLSDK={SDK}
set MLDB=%MLSDK%\tools\mldb\mldb.exe
@echo.
@echo Installing existing application. Failures here indicate a problem with the device (connection or storage permissions) and are fatal.
%MLDB% %DEVICE% install -u %~dp0\{file}
@if ""%ERRORLEVEL%"" NEQ ""0"" goto Error
@echo.
@echo Installation successful
goto:eof
:Error
@echo.
@echo There was an error installing the game. Look above for more info.
@echo.
@echo Things to try:
@echo Check that the device (and only the device) is listed with ""%MLDB% devices"" from a command prompt.
@pause";
                File.WriteAllText(batchPath, bat);
                Log.LogMessage(MessageImportance.High, 
                    $"[Batch File] Updated Install_{ProductName}.bat for labeled mpk ({file})");
                return true;
            }

	        Log.LogError("No ML install batch file at path: {0}", batchPath);
            return false;
        }
    }
}