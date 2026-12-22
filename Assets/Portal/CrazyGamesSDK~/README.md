# CrazyGames SDK (5.33.0, copied from Cannons 2026-12-22)
Unity ignores folders ending in `~`, so this SDK is NOT in the normal builds (GitHub Pages, Android, PC).
Only `build_crazygames.sh` copies it into `Assets/` (CrazySDK + Plugins/crazySDK.jslib), builds the web
version with `-defines CRAZYGAMES_SDK` and removes the copies again.
Why: the SDK's SiteLock freezes the game on domains it does not know, and Pages must stay ad-free.
