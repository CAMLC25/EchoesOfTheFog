# Oddfolk Cursor

An optional native UI Toolkit layer that draws the pointer in the game window. It does not install a Windows cursor or change the host input backend, cursor lock, event propagation or keyboard focus.

- The main Oddfolk demo enables the pointer. Uncheck **Use Oddfolk Cursor** on **Oddfolk Demo Driver** to keep the stock cursor in that demo. A cursor component placed on the object manually takes precedence.
- For your own game or UIDocument, add **Oddfolk UI → Oddfolk Cursor** to the document GameObject. If you disable the demo driver and want to keep the pointer for your menus, add the component manually in the Editor before running your scene. With an OddfolkUIController, it follows Lantern, Mist, Dusk and High Contrast previews right away. Without a controller it uses the Lantern art.
- The pointer is a compass needle. It shows a quieter outline over neutral UI, and a stronger fill with an inlaid rune over enabled controls. The tip stays fixed when the state changes. In the bundled HUD, outside interactive controls the host remains in control of its own cursor. A game that already hides or locks its pointer keeps ownership. The component restores the previously visible stock cursor on exit, disable, document detach or window deactivation; disable it during any custom mouse-capture mode.
- Development capture tools can set RenderForCapture = true to show the pointer from UI Toolkit mouse events without changing native cursor visibility. This does not simulate a click. It is not a gameplay input setting.

## Art

The eight PNGs live under Resources/OddfolkUI/Cursors: Lantern, Mist, Dusk or HighContrast, followed by Arrow or Pointer. Use a 32×32 transparent PNG with the active tip at (3,3) from the upper-left for either shape. Textures have point filtering and mipmaps disabled; UI Toolkit scales the art alongside the panel. The stock cursor remains available when no usable texture can be loaded. To keep updates easy, preserve metadata and replace art in your own local copy.

The high contrast pair uses a white needle and dark outline in both states, with an inlaid contrasting rune on actionable controls. Other operating systems, DPI settings and canvas backends are not certified.
