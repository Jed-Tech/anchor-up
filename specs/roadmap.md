# Product roadmap

This is a high-level view of current work, intended next steps, and ideas saved
for later. See the [Avalonia migration roadmap](AVALONIA-ROADMAP.md) and active
specs for implementation details and release criteria.

## Now

- Complete the Avalonia Windows application, including monitor discovery,
  placement, adaptive layouts, and application workflows.
- Integrate and validate those capabilities for the first Windows release.

## Next

- Define and implement migration for legacy monitor assignments that lack the
  saved desktop position and resolution required for layout-based restoration.
  This is outside the first Windows release.

## Later

- Add percentage-based Window Size alongside per-monitor pixel sizing.
- Develop and release the macOS backend after the Windows release and access to
  Mac and EVE validation.
- Revisit deferred ideas such as capturing an arrangement, a freeform editor,
  character-specific assignments, named layouts, and layout sharing.
