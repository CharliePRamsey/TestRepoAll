// ------------------------------------------------------------------------------
// Copyright © 2018 Schell Games, LLC. All Rights Reserved.
// 
// Contact: Eric Policaro
// 
// Created: 06/21/2018 10:22 AM
// ------------------------------------------------------------------------------

using System;

namespace SG.MSBuild.Unreal
{
	public class UnrealConfig
	{
		public static string TranslateConfigForUnreal(string config)
		{
			if (string.IsNullOrEmpty(config) || config.Equals("debug", StringComparison.CurrentCultureIgnoreCase))
				return "Development";

			if (config.Equals("release", StringComparison.CurrentCultureIgnoreCase))
				return "Shipping";

			return config;
		}

		public static bool IsShippingConfig(string config)
		{
			return config.Equals("shipping", StringComparison.CurrentCultureIgnoreCase);
		}

		public static bool IsDevelopmentConfig(string config)
		{
			return config.Equals("development", StringComparison.CurrentCultureIgnoreCase);
		}
	}
}