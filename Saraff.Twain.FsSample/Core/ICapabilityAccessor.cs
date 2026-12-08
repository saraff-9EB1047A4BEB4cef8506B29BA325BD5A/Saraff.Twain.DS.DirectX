/*  This file is part of the Saraff DirectX DS.
 *
 *  The Saraff DirectX DS is free software: you can redistribute it and/or modify
 *  it under the terms of the GNU General Public License as published by
 *  the Free Software Foundation, either version 3 of the License, or
 *  (at your option) any later version.
 */
using System.Collections.Generic;
using Saraff.Twain;

namespace Saraff.Twain.FsSample.Core {

    internal interface ICapabilityAccessor {

        IReadOnlyList<int> GetEnum(TwCap capability);

        int GetCurrent(TwCap capability);

        void Set(TwCap capability, int value);
    }
}
