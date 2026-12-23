# btd5-restored <img src="godot/icon.svg" width="45" align="absbottom"/>

The original **Flash** version of _Bloons TD 5_ ported to Godot 4!

<img src="thumbnail.png" alt="thumbnail" style="width:800px;"/>

The main goal of this project is to bring back the old vector artwork that was sadly scrapped in favor of the new PNG art for the Steam/mobile version of BTD5. It also aims to have some extra quality-of-life features and much better performance than the original Flash version.

## Building

### Desktop

- Godot 4.8, **.NET edition**
- .NET SDK 10.0+

Open `godot/project.godot` in Godot .NET and press Build Project.

### Web

The web version is built with [2dog](https://2dog.dev), which runs the project in the browser through WebAssembly. Godot doesn't officially support C# exports to web.

#### Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (even if you also have a newer SDK installed)
- `wasm-tools`, installed from inside the launcher folder so it's installed for the .NET 10 SDK:

  ```
  cd godot/BTD5Restored.web
  dotnet workload install wasm-tools
  ```

#### Building

```
cd godot/BTD5Restored.web
dotnet publish
```

The build should end up in `exports/web/`.

#### Running locally

The build has to be served over HTTP (you can't just open `index.html`). You can use [dotnet-serve](https://github.com/natemcmaster/dotnet-serve), from the repo root:

```
dotnet tool install -g dotnet-serve
dotnet serve -d exports/web -o
```

#### Hosting

`dotnet publish` also makes `.br` and `.gz` versions of the game's files. If your host supports precompressed files, it can serve those instead of the originals.

If your host doesn't compress anything, set `TWODOG_PCK_GZ` to `true` in `godot/BTD5Restored.web/wwwroot/index.html` and publish again. The page will download the `.gz` files and decompress them itself. Leave this off if your host already compresses files. See [2dog's docs](https://2dog.dev/configuration/web#compression-in-the-page) for more info.

## Disclaimer

This is an unofficial fan project. It is not endorsed by Ninja Kiwi.
This repository **contains Ninja Kiwi's original Flash assets** (graphics & audio). They have been ripped from the Flash release using [ffdec](https://github.com/jindrapetrik/jpexs-decompiler). I do not own the rights to these assets.
