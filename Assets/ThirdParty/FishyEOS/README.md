# FishyEOS (vendored)

A FishNet transport over Epic Online Services P2P. It is taken from
[FirstGearGames/FishyEOS](https://github.com/FirstGearGames/FishyEOS) at commit `main` from 2024-08-29 (MIT, see
`license.txt`). Upstream has had no commits since then, so it lives here and is changed in place.

Only the transport core is kept. The samples and the built-in login (`AuthData` and its coroutines) are left out: the
game signs in to EOS Connect itself before it starts the transport.

Changes from upstream:

- Fits FishNet 4.7 and EOS SDK 1.20 (EOS Plugin for Unity 6.3).
- Uses the platform of the `EOSManager` the game created, and never creates one of its own.
- Enforces the maximum number of clients.
- Lets the game approve each peer through `FishyEOS.AcceptPeer`; a peer it turns down waits, unaccepted, until
  `RetryPendingPeers` approves it or its request lapses.
- Ignores packets from unknown peers instead of dropping the rest of the frame's packets.
- No LINQ or per-packet allocations when sending and receiving: connections are kept in dictionaries, packets are read
  into one reused buffer, and the host's own packets use FishNet's `ByteArrayPool`.
- `GetConnectionAddress` returns an empty string for an unknown connection instead of throwing.
