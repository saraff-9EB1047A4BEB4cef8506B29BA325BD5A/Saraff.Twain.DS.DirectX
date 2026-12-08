/*  This file is part of the Saraff DirectX DS.
 *
 *  The Saraff DirectX DS is free software: you can redistribute it and/or modify
 *  it under the terms of the GNU General Public License as published by
 *  the Free Software Foundation, either version 3 of the License, or
 *  (at your option) any later version.
 */
namespace Saraff.Twain.DS.DirectX.Core {

    internal static class PreviewFramePolicy {

        public static bool ForwardToSnapshot(bool newFrameRequired, bool provideSnapshots) =>
            newFrameRequired || !provideSnapshots;

        public static bool AcceptPreviewFrame(bool previewMode, bool xferPending, int available) =>
            !previewMode || (!xferPending && available<=0);

        public static int GetTarget(int xferCount, bool feederEnabled, bool previewMode) {
            if(xferCount<0) {
                if(previewMode) {
                    return 1;
                }
                return feederEnabled ? 2 : 1;
            }
            return xferCount;
        }
    }
}
