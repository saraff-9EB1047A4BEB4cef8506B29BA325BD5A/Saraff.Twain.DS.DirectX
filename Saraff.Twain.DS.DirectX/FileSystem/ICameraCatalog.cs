/*  This file is part of the Saraff DirectX DS.
 *
 *  The Saraff DirectX DS is free software: you can redistribute it and/or modify
 *  it under the terms of the GNU General Public License as published by
 *  the Free Software Foundation, either version 3 of the License, or
 *  (at your option) any later version.
 */
using System.Collections.Generic;

namespace Saraff.Twain.DS.DirectX.FileSystem {

    public interface ICameraCatalog {

        IReadOnlyList<CameraDescriptor> Entries { get; }

        IReadOnlyList<CameraDescriptor> Cameras { get; }

        bool UseSnapshot { get; }

        int CurrentIndex { get; set; }

        CameraDescriptor Current { get; }

        void Select(CameraDescriptor entry);

        void ApplyDefaultMode();
    }
}
