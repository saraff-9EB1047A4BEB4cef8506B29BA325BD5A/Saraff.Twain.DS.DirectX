/*  This file is part of the Saraff DirectX DS.
 *
 *  The Saraff DirectX DS is free software: you can redistribute it and/or modify
 *  it under the terms of the GNU General Public License as published by
 *  the Free Software Foundation, either version 3 of the License, or
 *  (at your option) any later version.
 */
using System;
using Saraff.Twain;

namespace Saraff.Twain.FsSample.Capabilities {

    internal static class CustomCapabilities {

        public const TwCap FrameWidth = (TwCap)0x9002;
        public const TwCap FrameHeight = (TwCap)0x9003;
        public const TwCap FrameBpp = (TwCap)0x9004;

        public const string DataSourceGuid = "e44c2dc8-363d-4dcb-8ef1-0ffd72b54673";

        public static string NormalizeGuid(string value) {
            if(string.IsNullOrWhiteSpace(value)) {
                return string.Empty;
            }
            return value.Trim().Trim('{', '}').ToLowerInvariant();
        }
    }
}
