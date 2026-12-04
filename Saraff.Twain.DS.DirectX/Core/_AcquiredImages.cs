/*  This file is part of the Saraff DirectX DS.
 *
 *  The Saraff DirectX DS is free software: you can redistribute it and/or modify
 *  it under the terms of the GNU General Public License as published by
 *  the Free Software Foundation, either version 3 of the License, or
 *  (at your option) any later version.
 */
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Threading;
using Saraff.Twain.DS.DirectX.ComponentModel;

namespace Saraff.Twain.DS.DirectX.Core {

    internal sealed class _AcquiredImages : Component, IAcquiredImages {
        private readonly object _sync = new object();
        private readonly Dictionary<Guid, Entry> _images = new Dictionary<Guid, Entry>();
        private readonly List<Guid> _order = new List<Guid>();

        private sealed class Entry {
            public Bitmap Image;
            public ImageTagInfo Tag;
        }

        #region IAcquiredImages

        public event EventHandler<AcquiredImageEventArgs> ImageAdded;

        public event EventHandler Cleared;

        public Guid Add(Bitmap image) {
            if(image==null) {
                throw new ArgumentNullException(nameof(image));
            }
            var _id=Guid.NewGuid();
            lock(this._sync) {
                this._images.Add(_id, new Entry { Image=image, Tag=new ImageTagInfo { Flags=ImageFlags.None } });
                this._order.Add(_id);
                Monitor.PulseAll(this._sync);
            }
            this.RaiseImageAdded(_id);
            return _id;
        }

        public void Remove(Guid guid) {
            Bitmap _image;
            lock(this._sync) {
                _image=this.RemoveCore(guid);
            }
            _image?.Dispose();
        }

        public ImageTagInfo GetTagInfo(Guid guid) {
            lock(this._sync) {
                return this._images.TryGetValue(guid, out var _entry)
                    ? new ImageTagInfo { Flags=_entry.Tag.Flags }
                    : new ImageTagInfo { Flags=ImageFlags.None };
            }
        }

        public void SetTagInfo(Guid guid, ImageTagInfo tag) {
            lock(this._sync) {
                if(this._images.TryGetValue(guid, out var _entry)) {
                    _entry.Tag=new ImageTagInfo { Flags=tag?.Flags ?? ImageFlags.None };
                }
            }
        }

        public void SetHidden(Guid guid, bool hidden) {
            lock(this._sync) {
                if(this._images.TryGetValue(guid, out var _entry)) {
                    if(hidden) {
                        _entry.Tag.Flags|=ImageFlags.Hidden;
                    } else {
                        _entry.Tag.Flags&=~ImageFlags.Hidden;
                    }
                    Monitor.PulseAll(this._sync);
                }
            }
        }

        public IEnumerable<Bitmap> Get() {
            lock(this._sync) {
                return this._order
                    .Where(this.IsAvailable)
                    .Select(x => this._images[x].Image)
                    .ToList();
            }
        }

        public Bitmap Get(Guid guid) {
            lock(this._sync) {
                return this._images.TryGetValue(guid, out var _entry) ? _entry.Image : null;
            }
        }

        public void Clear() {
            this.RemoveWhere(x => !this.IsHidden(x), raiseCleared: false);
        }

        public void ClearAll() {
            this.RemoveWhere(x => true, raiseCleared: true);
        }

        public void RemoveHidden() {
            this.RemoveWhere(this.IsHidden, raiseCleared: false);
        }

        public int AvailableCount {
            get {
                lock(this._sync) {
                    return this._order.Count(this.IsAvailable);
                }
            }
        }

        public bool TryTake(out Bitmap image) => this.TryTake(0, out image);

        public bool TryTake(int timeoutMs, out Bitmap image) {
            lock(this._sync) {
                var _deadline=Environment.TickCount+(timeoutMs<0 ? 0 : timeoutMs);
                while(true) {
                    var _index=this._order.FindIndex(this.IsAvailable);
                    if(_index>=0) {
                        var _id=this._order[_index];
                        this._order.RemoveAt(_index);
                        image=this._images[_id].Image;
                        this._images.Remove(_id);
                        return true;
                    }
                    if(timeoutMs<=0) {
                        image=null;
                        return false;
                    }
                    var _remaining=_deadline-Environment.TickCount;
                    if(_remaining<=0) {
                        image=null;
                        return false;
                    }
                    Monitor.Wait(this._sync, _remaining);
                }
            }
        }

        #endregion

        [IoC.ServiceRequired]
        public Extensions.ILog Log { get; set; }

        protected override void Dispose(bool disposing) {
            if(disposing) {
                this.ClearAll();
            }
            base.Dispose(disposing);
        }

        private void RemoveWhere(Func<Guid, bool> predicate, bool raiseCleared) {
            List<Bitmap> _removed;
            lock(this._sync) {
                var _ids=this._order.Where(predicate).ToList();
                _removed=_ids
                    .Select(x => this.RemoveCore(x))
                    .Where(x => x!=null)
                    .ToList();
            }
            foreach(var _image in _removed) {
                try {
                    _image.Dispose();
                } catch(Exception ex) {
                    this.Log?.Write(ex);
                }
            }
            if(raiseCleared) {
                this.RaiseCleared();
            }
        }

        private Bitmap RemoveCore(Guid guid) {
            if(!this._images.TryGetValue(guid, out var _entry)) {
                return null;
            }
            this._images.Remove(guid);
            this._order.Remove(guid);
            return _entry.Image;
        }

        private bool IsAvailable(Guid guid) => !this.IsHidden(guid);

        private bool IsHidden(Guid guid) => this._images.TryGetValue(guid, out var _entry) && _entry.Tag.Flags.HasFlag(ImageFlags.Hidden);

        private void RaiseImageAdded(Guid id) {
            try {
                this.ImageAdded?.Invoke(this, new AcquiredImageEventArgs(id));
            } catch(Exception ex) {
                this.Log?.Write(ex);
            }
        }

        private void RaiseCleared() {
            try {
                this.Cleared?.Invoke(this, EventArgs.Empty);
            } catch(Exception ex) {
                this.Log?.Write(ex);
            }
        }
    }
}
