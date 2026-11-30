# KGUI

A small retained-mode GUI toolkit for .NET inspired by Valve's VGUI.

> **Beta:** the API is not stable yet and may change between releases.

## Packages

| Project | What it is |
|---|---|
| `KGUI` | Core: windows, controls, layout loading, styles. No rendering dependency. |
| `KGUI.SDL` | Backend using SDL3 (via `ppy.SDL3-CS`). Supports multiple desktop windows or a single host window. |

Requires **.NET 10**.

## Quick start (SDL3 backend)

1. Create a window class. Its name selects the layout file.

```csharp
using KGUI;
using KGUI.Controls;

public class MainWindow(string uuid) : BaseWindow(uuid)
{
    public override void PostInitialize()
    {
        var label = panel.GetControlByID<Label>("Greeting");
    }

    // Referenced from the layout's onClick attribute
    public void SayHello() => Console.WriteLine("Hello!");
}
```

2. Add `resource/windows/MainWindow.xml` next to your executable. Set it to copy to the output directory.

```xml
<MainWindow title="Hello KGUI" width="320" height="120" resizable="true">
    <Label id="Greeting" x="8" y="8" width="200" height="24" text="Hello, world" />
    <Button x="8" y="40" width="80" height="24" text="Click" onClick="SayHello" />
</MainWindow>
```

3. Register an environment, add the window, and run the loop.

```csharp
using KGUI;
using KGUI.SDL;

var env = new DesktopWindowEnvironment { UUID = "desktop" };
WindowManager.Instance.AddWindowEnvironment(env);
env.AddWindow(new MainWindow("main"));

var clock = System.Diagnostics.Stopwatch.StartNew();
double last = 0;
while (env.GetWindows().Count > 0)
{
    double now = clock.Elapsed.TotalSeconds;
    WindowManager.Instance.Update((float)(now - last));
    WindowManager.Instance.Draw();
    WindowManager.Instance.WaitForNextFrame();
    last = now;
}
```

See [`samples/KGUI.Samples`](samples/KGUI.Samples) for a fuller example covering list views, tab views, images and switching styles at runtime.

## Styling

A default style is embedded in the library (`src/KGUI/assets/default_styles.json`). You can load a different one at runtime:

```csharp
StylesManager.Instance.LoadStylesFile(Assets.GetAssetPath("resource/my_styles.json"));
StylesManager.Instance.LoadDefaultStyles(); // switch back
```

A styles file has these sections: `settings`, `colors`, `fonts`, `window` (frame, title bar, drag and resize areas, buttons) and `appearances`. Each appearance maps a control class to a list of drawing steps for each state, such as `line(...)`, `fill(...)` and `point(...)`. Use the default styles file as a reference.

## Building

```bash
dotnet build KGUI.sln
```

To run the sample:

```bash
dotnet run --project samples/KGUI.Samples
```

## License

[MIT](LICENSE). The bundled Noto Sans font is licensed under the [SIL Open Font License 1.1](src/KGUI/assets/fonts/noto-sans/LICENSE).
