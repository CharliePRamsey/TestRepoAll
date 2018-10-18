// ------------------------------------------------------------------------------
// Copyright © 2018 Schell Games, LLC. All Rights Reserved.
// 
// Contact: Eric Policaro
// 
// Created: 06/21/2018 10:22 AM
// ------------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace SG.MSBuild.Unreal
{
	public class UnrealConfig
	{
        /// <summary>
        /// Translate the provided config string into the corresponding Unreal
        /// name for that type of build configuration. This function will also
        /// return the config in the proper naming format (capitalized).
        /// 
        /// If the provided config is null or empty, Development is returned
        /// 
        /// If "release" is provided, this function treats that as "Shipping"
        /// </summary>
        /// <param name="config">String to translate</param>
        /// <exception cref="ArgumentException">If the provided configuration is not a known Unreal build configuration (see https://docs.unrealengine.com/en-us/Programming/Development/BuildConfigurations), empty, or "release"</exception>
        /// <returns>Appropriate Unreal configuration name</returns>
		public static string TranslateConfigForUnreal(string config)
		{
			if (string.IsNullOrEmpty(config))
				return "Development";

			if (config.Equals("release", StringComparison.CurrentCultureIgnoreCase))
				return "Shipping";
            
			string result = FixName(config);   
		    if (_knownConfigs.Contains(result))
		    {
		        return result;
		    }

		    throw new ArgumentException($"'{config}' is not a valid known or substitute Unreal build configuration", config);
		}

	    /// <summary>
	    /// Is this the Shipping configuration?
	    /// </summary>
	    /// <param name="config">Config to check</param>
	    /// <returns>True if the config is Shipping (not case sensitive)</returns>
		public static bool IsShippingConfig(string config)
		{
			return config.Equals("shipping", StringComparison.CurrentCultureIgnoreCase);
		}

	    /// <summary>
	    /// Is this the Development configuration?
	    /// </summary>
	    /// <param name="config">Config to check</param>
	    /// <returns>True if the config is Development (not case sensitive)</returns>
		public static bool IsDevelopmentConfig(string config)
		{
			return config.Equals("development", StringComparison.CurrentCultureIgnoreCase);
		}

        /// <summary>
        /// Is this the Test configuration?
        /// </summary>
        /// <param name="config">Config to check</param>
        /// <returns>True if the config is Test (not case sensitive)</returns>
	    public static bool IsTestConfig(string config)
	    {
	        return config.Equals("test", StringComparison.CurrentCultureIgnoreCase);
	    }

	    /// <summary>
	    /// Is this the DebugGame configuration?
	    /// </summary>
	    /// <param name="config">Config to check</param>
	    /// <returns>True if the config is Test (not case sensitive)</returns>
	    public static bool IsDebugGame(string config)
	    {
	        return config.Equals("debuggame", StringComparison.CurrentCultureIgnoreCase);
	    }

        /// <summary>
        /// Format the given config string into the typical Unreal format (capitalized name)
        /// </summary>
        /// <param name="config">Config string to fix</param>
        /// <returns>A new string with the correct naming style (i.e. devlopment returns Development)</returns>
	    public static string FixName(string config)
	    {
	        if (string.IsNullOrEmpty(config))
	        {
	            return config;
	        }

	        if (IsDebugGame(config))
	        {
	            return "DebugGame";
	        }
            
	        char[] chars = config.Trim().ToLower().ToCharArray();
	        chars[0] = Char.ToUpper(chars[0]);
	        return new string(chars);
	    }

        /// <summary>
        /// List taken from Unreal documentation
        /// https://docs.unrealengine.com/en-us/Programming/Development/BuildConfigurations
        /// </summary>
	    private static HashSet<string> _knownConfigs = new HashSet<string>
	    {
	        "Debug", "DebugGame", "Development", "Shipping", "Test"
	    };
	}
}