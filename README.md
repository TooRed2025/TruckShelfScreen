# Truck_Shelf&Screen

Puts a shelf and a screen in the back of the truck.
![Truck shelf and screen](https://raw.githubusercontent.com/TooRed2025/TruckShelfScreen/master/p1.png)

## Features

- **Cargo shelf** — everything you buy for the run spawns on the shelf first.
- **The screen** — three buttons underneath it. Press interact, the screen switches to that page. Press the same button again and it goes back to the default page. Four pages in total.Everyone switches together.
- **Not just decoration** — any of the four pages can be filled with text from another mod.

## Other

- This is a cut-down piece of my other mod. If something here behaves worse than it does there, that's me trimming too much.
- The default page is a bad joke. You can change it.
- Found a bug? Tell me and I'll fix it. GitHub or Discord works.

Other mods can print on the screen:

```csharp
using TruckShelfScreen;

Api.SetPageText(0, "Hello");                              // fixed text
Api.SetPageProvider(1, () => $"Value: {GetValue():N0}");  // live, re-read every 0.25s
Api.ShowPage(1);                                          // jump to a page, this client only
string text = Api.GetPageText(1);                         // last cached text
Api.ClearPage(1);                                         // wipe a page
```

Pages are `-1` (the default one) and `0` / `1` / `2` for the three buttons. Text written before the screen exists is kept and shows up when it spawns.

You don't have to leave page switching to the buttons.Push different text to a page every few seconds,it looks like the screen turns its own pages.

！You should add a config toggle for your display feature.

A working example: [TruckPlus](https://thunderstore.io/c/repo/p/toored/TruckPlus/).

Add `sync: true` and the host pushes that page's text to everyone:

```csharp
Api.SetPageText(0, "Hello", sync: true);
Api.SetPageProvider(1, () => $"Value: {GetValue():N0}", sync: true);
Api.ShowPage(1, sync: true);    // everyone turns to page 1
Api.ReleasePage(1);             // host: hand the page back to its owner
```

- Only the page currently on screen gets sent. A page nobody is looking at just updates locally, and goes out the moment it is shown.
- Only the host's `sync: true` counts. On a client the flag does nothing.
- A client that receives a page locks it, so two mods can't fight over the same page. The host gets it back with `Api.ReleasePage(1)`.

Keep `sync` for the rare cases: text built from data only the host has and a client can't read, or something you actually want to say to the other players. Anything a client can work out on its own is better left local.

