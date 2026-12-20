# old-gdscript

> [!CAUTION]
> **This branch is deprecated and no longer maintained.** The current version is the C# rewrite on [`main`](https://github.com/nebulimity/btd5-restored/tree/main).

This was the original GDScript version of BTD5 Restored.

Why it was replaced:

- **It was made with some AI assistance.** A lot of the code was AI-generated and then edited by me. The C# rewrite on `main` is written entirely by me.
- **It wasn't accurate.** The AI models I used tended to just rewrite the code instead of actually porting Flash's logic directly, so a lot of things don't match the original game.
- **It was slow.** The simulation (collision grid, targeting, sorting) ran way too slow in GDScript during bloon rushes, like round 63. It actually ran worse than the flash version in those scenarios, which almost beats the whole point of this project.

## Disclaimer

This is an unofficial fan project. It is not endorsed by Ninja Kiwi.
This repository **contains Ninja Kiwi's original Flash assets** (graphics & audio). They have been ripped from the Flash release using [ffdec](https://github.com/jindrapetrik/jpexs-decompiler). I do not own the rights to these assets.
