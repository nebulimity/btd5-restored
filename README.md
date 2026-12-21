# btd5-restored <img src="godot/icon.svg" width="45" align="absbottom"/> 

The original **Flash** version of *Bloons TD 5* ported to Godot 4!

<img src="thumbnail.png" alt="thumbnail" style="width:800px;"/>

The main goal of this project is to bring back the old vector artwork that was sadly scrapped in favor of the new PNG art for the Steam/mobile version of BTD5. It also aims to have some extra quality-of-life features and much better performance than the original Flash version.

## Building

- Godot 4.8, **.NET edition**
- .NET SDK 10.0+

Open `godot/project.godot` in Godot .NET and press Build Project.

### Web export/limitations

Sadly, Godot doesn't officially support web export for C# projects yet. However, it *is* possible through the community forks, such as [godot-dotnet-web-export](https://github.com/ComplexRobot/godot-dotnet-web-export).

I use [godot-enhanced](https://github.com/joygram/godot-enhanced) for exports because it uses .NET 11.0 and uses less ram than [godot-dotnet-web-export](https://github.com/ComplexRobot/godot-dotnet-web-export).

## Disclaimer

This is an unofficial fan project. It is not endorsed by Ninja Kiwi.
This repository **contains Ninja Kiwi's original Flash assets** (graphics & audio). They have been ripped from the Flash release using [ffdec](https://github.com/jindrapetrik/jpexs-decompiler). I do not own the rights to these assets.
