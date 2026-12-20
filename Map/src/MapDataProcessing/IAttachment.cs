// SPDX-FileCopyrightText: 2016-2018, 2026 Christophe LEFEBVRE <https://github.com/ChrL73>
// SPDX-License-Identifier: AGPL-3.0-only

namespace MapDataProcessing
{
    internal interface IAttachment
    {
        internal List<GeoPoint> AttachmentLine { get; }
        internal MultipointItem SmoothedAttachmentLine { get; }
    }
}
