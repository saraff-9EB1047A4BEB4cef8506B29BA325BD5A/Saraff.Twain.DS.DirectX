/*  This file is part of the Saraff DirectX DS.
 *
 *  The Saraff DirectX DS is free software: you can redistribute it and/or modify
 *  it under the terms of the GNU General Public License as published by
 *  the Free Software Foundation, either version 3 of the License, or
 *  (at your option) any later version.
 */
using System;

namespace Saraff.Twain.FsSample.Core {

    internal sealed class CameraDevice {

        public CameraDevice(CameraItem camera, CameraItem preview) {
            this.Camera = camera ?? throw new ArgumentNullException(nameof(camera));
            this.Preview = preview;
        }

        public CameraItem Camera { get; }

        public CameraItem Preview { get; }

        public bool HasPreview => this.Preview != null;

        public override string ToString() => this.Camera.Path;
    }
}
