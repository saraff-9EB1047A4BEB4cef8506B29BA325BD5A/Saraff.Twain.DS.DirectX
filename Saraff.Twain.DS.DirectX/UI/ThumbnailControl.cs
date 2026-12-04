/*  This file is part of the Saraff DirectX DS.
 *
 *  The Saraff DirectX DS is free software: you can redistribute it and/or modify
 *  it under the terms of the GNU General Public License as published by
 *  the Free Software Foundation, either version 3 of the License, or
 *  (at your option) any later version.
 */
using System;
using System.Drawing;
using System.Windows.Forms;
using Saraff.Twain.DS.DirectX.ComponentModel;

namespace Saraff.Twain.DS.DirectX.UI {

    internal sealed partial class ThumbnailControl : UserControl {
        private readonly Guid _guid;
        private bool _removed;

        public ThumbnailControl() {
            this.InitializeComponent();
        }

        [IoC.ServiceRequired]
        public ThumbnailControl(Guid guid, IAcquiredImages images) : this() {
            this._guid=guid;
            this.AcquiredImages=images;

            try {
                var _image=images.Get(guid);
                if(_image==null) {
                    return;
                }
                var _thumbnail=new Bitmap(Math.Max(1, _image.Width>>2), Math.Max(1, _image.Height>>2));
                using(var _graphics=Graphics.FromImage(_thumbnail)) {
                    _graphics.DrawImage(
                        _image,
                        new Rectangle(0, 0, _thumbnail.Width, _thumbnail.Height),
                        new Rectangle(0, 0, _image.Width, _image.Height),
                        GraphicsUnit.Pixel);
                }
                this.pictureBox1.Image=_thumbnail;
            } catch(Exception ex) {
                this.Log?.Write(ex);
            }
        }

        public Image Image => this.pictureBox1.Image;

        public ImageTagInfo ImageTag => this.AcquiredImages?.GetTagInfo(this._guid) ?? new ImageTagInfo { Flags=ImageFlags.None };

        private IAcquiredImages AcquiredImages { get; set; }

        [IoC.ServiceRequired]
        public Extensions.ILog Log { get; set; }

        public void Remove() {
            if(this._removed) {
                return;
            }
            this._removed=true;
            try {
                this.AcquiredImages?.Remove(this._guid);
                this.Parent?.Controls.Remove(this);
                this.Dispose();
            } catch(Exception ex) {
                this.Log?.Write(ex);
            }
        }

        private void _CheckedChanged(object sender, EventArgs e) {
            try {
                if(!this._removed) {
                    this.AcquiredImages?.SetHidden(this._guid, !this.checkBox1.Checked);
                }
            } catch(Exception ex) {
                this.Log?.Write(ex);
            }
        }

        private void _RemoveClick(object sender, EventArgs e) => this.Remove();
    }
}
