# PeonyBloom

Three peonies that bloom, sway in the wind and react to your mouse, drawn in real time with coloured ASCII characters. C# and OpenGL.

![Three peonies drawn in pink, white and green ASCII characters, one with a word on a petal](docs/preview.png)

## Run it

You need Windows, the [.NET 10 SDK](https://dotnet.microsoft.com/download) and a graphics card with OpenGL 4.3.

```
dotnet run --project src/PeonyBloom -c Release
```

In VS Code, press F5.

## Controls

| Input | Action |
|---|---|
| Move the mouse | Light and wind |
| Left click / hold | Knock petals loose / speed up the bloom |
| Right drag / wheel | Orbit / zoom |
| `Space` / `P` | Restart / pause the bloom |
| `[` `]` | Slower / faster |
| `+` `-` | Smaller / larger characters |
| `1` `2` `3` | Pink / blue / white |
| `N` | Choose the name shown on the petals |
| `E` `G` `T` `W` | Outlines, glow, text, wind on or off |
| `F` / `V` | Fullscreen / vertical 9:16 |
| `S` / `R` | Save a screenshot / record an MP4 (needs [ffmpeg](https://ffmpeg.org) on PATH), into `captures/` |
| `H` / `D` | Stats / debug views |
| `Esc` | Quit |

## Make it yours

Colours, flower shapes, wind and the words that sometimes appear on petals are all in `src/PeonyBloom/settings.json`. With a Debug build (F5), changes apply when you save. A file with a mistake in it is ignored, and the reason is printed.

## Tests

```
dotnet test
```

## License

[MIT](LICENSE)

## Credits

Glyphs are picked by shape, using the method from Alex Harri's [ASCII characters are not pixels](https://alexharri.com/blog/ascii-rendering).
