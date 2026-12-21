// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;

namespace WispDesktop
{
    // Windows can refuse a removal. Close our gate *before* asking the OS, so even
    // re-entrant and already queued notifications do no work after pause.
    internal sealed class InputRegistration
    {
        readonly Func<bool, bool> change;
        bool attached;
        internal bool Active { get; private set; }
        internal bool RemovalPending
        {
            get {
                return attached && !Active;
            }
        }

        internal InputRegistration(Func<bool, bool> request)
        {
            change = request;
        }

        internal bool Set(bool enable)
        {
            if (!enable)
                Active = false;
            if (attached != enable)
            {
                if (!change(enable))
                    return false;
                attached = enable;
            }
            Active = attached;
            return true;
        }

        internal void Retry()
        {
            if (RemovalPending)
                Set(false);
        }
    }
}
