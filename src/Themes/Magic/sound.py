# Wisp by @Matt-D333
# SPDX-License-Identifier: GPL-3.0-only
# Preserve the attribution in NOTICE under GPLv3 section 7(b).
"""The original bank has three profiles and a shared tail of gesture cues."""

from sound import encode, render, verify


def bank():
    data = encode(render())
    verify(data)
    return data
