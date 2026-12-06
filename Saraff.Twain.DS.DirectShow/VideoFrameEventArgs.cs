using System;
using System.Drawing;

namespace Saraff.Twain.DS.DirectShow {

    public sealed class VideoFrameEventArgs : EventArgs {

        public VideoFrameEventArgs(Bitmap frame) {
            this.Frame=frame;
        }

        public Bitmap Frame { get; }
    }

    public sealed class VideoSourceErrorEventArgs : EventArgs {

        public VideoSourceErrorEventArgs(string description) {
            this.Description=description;
        }

        public string Description { get; }
    }
}
