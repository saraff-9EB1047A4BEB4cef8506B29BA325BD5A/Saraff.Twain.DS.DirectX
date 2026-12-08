/*  This file is part of the Saraff DirectX DS.
 *
 *  The Saraff DirectX DS is free software: you can redistribute it and/or modify
 *  it under the terms of the GNU General Public License as published by
 *  the Free Software Foundation, either version 3 of the License, or
 *  (at your option) any later version.
 */
namespace Saraff.Twain.DS.DirectX.FileSystem {

    public sealed class CameraDescriptor {

        public CameraDescriptor(int index, string name, string sourceMoniker, string path, uint groupMask, bool useSnapshot = true) {
            this.Index=index;
            this.Name=name;
            this.SourceMoniker=sourceMoniker;
            this.Path=path;
            this.GroupMask=groupMask;
            this.UseSnapshot=useSnapshot;
        }

        public int Index { get; }

        public string Name { get; }

        public string SourceMoniker { get; }

        public string Path { get; }

        public uint GroupMask { get; }

        public bool UseSnapshot { get; }
    }
}
