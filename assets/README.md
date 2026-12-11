# App icon

The selected design is option 2 with option 3's lower-left deep red imported
into the upper-right corner. The weighted gradient and transparent gaps are
preserved.

- `eve-window-arranger.svg`: square app master, preserving the rectangular panels.
- `eve-window-arranger.ico`: Windows icon with 16, 20, 24, 32, 40, 48, 64, 96,
  128, and 256 pixel frames. The 16–32 pixel frames align panel edges to pixels
  and use two-pixel transparent gaps for clarity at tray sizes.
- `eve-window-arranger.png`: 256 pixel transparent export.

Corner colors: gunmetal `#514443`, deep red `#2F0D06`, bronze `#633D1F`, and
olive gold `#635919`. The original rectangular design remains in
`eve-window-arranger-option-2.svg`; the other options are design references.

The script loads the ICO before creating its windows. Ahk2Exe embeds the same
file using the entry point's `SetMainIcon` directive.
