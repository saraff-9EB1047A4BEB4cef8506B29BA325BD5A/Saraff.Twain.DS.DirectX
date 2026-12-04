/*  This file is part of the Saraff DirectX DS.
 *
 *  The Saraff DirectX DS is free software: you can redistribute it and/or modify
 *  it under the terms of the GNU General Public License as published by
 *  the Free Software Foundation, either version 3 of the License, or
 *  (at your option) any later version.
 */
using System;
using System.Collections.Generic;
using System.Drawing;

namespace Saraff.Twain.DS.DirectX.ComponentModel {

    public interface IAcquiredImages {

        Guid Add(Bitmap image);

        void Remove(Guid guid);

        ImageTagInfo GetTagInfo(Guid guid);

        void SetTagInfo(Guid guid, ImageTagInfo tag);

        void SetHidden(Guid guid, bool hidden);

        IEnumerable<Bitmap> Get();

        Bitmap Get(Guid guid);

        void Clear();

        void ClearAll();

        void RemoveHidden();

        int AvailableCount { get; }

        bool TryTake(out Bitmap image);

        bool TryTake(int timeoutMs, out Bitmap image);

        event EventHandler<AcquiredImageEventArgs> ImageAdded;

        event EventHandler Cleared;
    }

    public sealed class AcquiredImageEventArgs : EventArgs {

        public AcquiredImageEventArgs(Guid id) {
            this.Id=id;
        }

        public Guid Id { get; }
    }
}
