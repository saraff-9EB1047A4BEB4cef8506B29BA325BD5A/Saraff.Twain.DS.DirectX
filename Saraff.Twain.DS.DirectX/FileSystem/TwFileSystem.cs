/*  This file is part of the Saraff DirectX DS.
 *
 *  The Saraff DirectX DS is free software: you can redistribute it and/or modify
 *  it under the terms of the GNU General Public License as published by
 *  the Free Software Foundation, either version 3 of the License, or
 *  (at your option) any later version.
 */
using System;
using System.Runtime.InteropServices;

namespace Saraff.Twain.DS.DirectX.FileSystem {

    [StructLayout(LayoutKind.Sequential, Pack=2, CharSet=CharSet.Ansi)]
    public sealed class TwFileSystem {

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst=256)]
        public string InputName;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst=256)]
        public string OutputName;

        public IntPtr Context;

        public int Recursive;

        public int FileType;

        public uint Size;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst=34)]
        public string CreateTimeDate;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst=34)]
        public string ModifiedTimeDate;

        public uint FreeSpace;

        public int NewImageSize;

        public uint NumberOfFiles;

        public uint NumberOfSnippets;

        public uint DeviceGroupMask;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst=508)]
        public byte[] Reserved = new byte[508];
    }
}
