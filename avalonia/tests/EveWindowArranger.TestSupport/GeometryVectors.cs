using System.Collections.Immutable;
using EveWindowArranger.Core.Contracts;

namespace EveWindowArranger.TestSupport;

// Deterministic R2-06/R2-07 geometry fixtures for Contract Revision 2 (Q54 and Q58).
// Every expected size, frame, anchor point and visibility result below is an explicit
// literal calculated by hand from contracts.md ("Slots and geometry") and the spec's
// pixel convention. This file contains no solver and no production API: the enums and
// records here are fixture-only types local to TestSupport, reusing only the existing
// contract types MonitorPreset, CoordinateSpace and DesktopRect where they fit.
//
// Conventions used to hand-calculate the vectors:
// - Axes: F is the per-axis request floor (640 width / 480 height), P the preferred
//   natural target (1040 / 739), E the usable (work-area) extent on that axis.
// - Adjustable (split/tile) axes clamp a positive request to [F, max(F, E-10)].
//   Natural request = round-half-up(max(P, E*ratio)), ratio 21/40 split, 4/5 tile,
//   then the same clamp. The 1040x739 preference applies only to natural sizing.
// - Fixed (unsplit) axes use E subject to the request floor: effective = max(E, F).
//   ASSUMPTION (flagged for the lead): contracts.md says "Fixed uses E subject to the
//   request floor"; read with Q58 ("the floor wins independently per axis") this is
//   taken as max(E, F). Vectors R2-07-full-tiny-fixed-floor and the fixed-axis sizing
//   vectors isolate this reading so it can be confirmed or corrected in one place.
// - Split axes place slot origins at 0 and E-size (far edge by subtraction, possibly
//   negative when size > E). Tile axes with count N>1 place slot i at the cumulative
//   offset round-half-up(i * max(E-size, 10*(N-1)) / (N-1)); N=1 always offsets 0.
//   Tile offsets are rounded per tile from the cumulative product, never by repeating
//   a rounded step. Offsets are local, then the signed work-area origin is added.
// - Anchor point of a slot is its frame corner named by the axis anchor sides:
//   Left = frame.X, Right = frame.X + frame.Width, Top = frame.Y,
//   Bottom = frame.Y + frame.Height. Q54: the anchor point passes iff it lies inside
//   the work-area rectangle including all four boundaries. Frame containment is a
//   separate explicit expectation; overlap and non-anchored overhang never fail Q54.
// - GeometrySlotVector.RequestedWidthPx/HeightPx semantics by SizingMode:
//   ExplicitRequest = the saved request fed to projection (before floor/max clamp);
//   NaturalRequest = the raw natural request (before clamp) on adjustable axes and the
//   retained saved value on fixed axes; FixedUsesUsableExtent = retained saved values,
//   ignored on both axes. Saved values are never rewritten by projection limits.
// - Non-tiled presets (Full/Halves/Corners) keep the stored count but ignore it for
//   capacity; tile presets use it (HalvesTiledLeftRight: 2 slots per count unit).

public enum GeometryAnchorHorizontal { Left, Right }
public enum GeometryAnchorVertical { Top, Bottom }
public enum GeometryAxis { Width, Height }
public enum GeometryAxisKind { Fixed, Split, Tile }
public enum GeometrySizingMode { ExplicitRequest, NaturalRequest, FixedUsesUsableExtent }
public enum GeometryClampEffect
{
    Unchanged,
    RaisedToFloor,
    ReducedToEffectiveMaximum,
    FixedUsesUsableExtent,
    FixedRaisedToFloor
}

public enum GeometryInvalidReason
{
    ZeroRequestWidth,
    ZeroRequestHeight,
    NegativeRequestWidth,
    NegativeRequestHeight,
    ZeroUsableWidth,
    ZeroUsableHeight,
    NegativeUsableWidth,
    NegativeUsableHeight,
    ZeroCount,
    CountAboveSixteen
}

public sealed record GeometryPresetOrder(MonitorPreset Preset, GeometryAxisKind WidthAxis, GeometryAxisKind HeightAxis,
    string OrderedAnchorPoints, string CapacityDescription);

public sealed record GeometrySizingVector(string Id, MonitorPreset Preset, GeometryAxis Axis, GeometryAxisKind AxisKind,
    GeometrySizingMode Mode, int UsableExtentPx, int AxisFloorPx, int? PreferredPx, int? RatioNumerator,
    int? RatioDenominator, int? RequestPx, int? ExpectedNaturalRequestPx, int ExpectedEffectivePx,
    int? ExpectedUpperLimitPx, GeometryClampEffect ExpectedEffect, string Calculation);

public sealed record ExpectedGeometrySlot(int SlotIndex, GeometryAnchorHorizontal HorizontalAnchor,
    GeometryAnchorVertical VerticalAnchor, DesktopRect Frame, int AnchorX, int AnchorY,
    bool AnchorVisibleInclusive, bool FrameFullyInsideWorkArea);

public sealed record GeometrySlotVector(string Id, MonitorPreset Preset, DesktopRect WorkArea, int Count,
    GeometrySizingMode Mode, int RequestedWidthPx, int RequestedHeightPx, int ExpectedWidthPx, int ExpectedHeightPx,
    ImmutableArray<ExpectedGeometrySlot> ExpectedSlots, bool ExpectedAllAnchorsVisible, string Notes);

public sealed record GeometryAnchorVector(string Id, DesktopRect WorkArea, DesktopRect Frame,
    GeometryAnchorHorizontal HorizontalAnchor, GeometryAnchorVertical VerticalAnchor, int ExpectedAnchorX,
    int ExpectedAnchorY, bool ExpectedVisibleInclusive, bool ExpectedFrameFullyInsideWorkArea, string Notes);

public sealed record GeometryInvalidInputVector(string Id, string Description, MonitorPreset Preset,
    GeometrySizingMode Mode, int UsableWidthPx, int UsableHeightPx, int RequestedWidthPx, int RequestedHeightPx,
    int Count, GeometryInvalidReason Reason, bool ExpectedAccepted, string Notes);

public static class GeometryVectors
{
    public const int WidthFloorPx = 640;
    public const int HeightFloorPx = 480;
    public const int PreferredWidthPx = 1040;
    public const int PreferredHeightPx = 739;
    public const int MinimumTileSpacingPx = 10;

    public static readonly ImmutableArray<GeometryPresetOrder> PresetOrders =
    [
        new(MonitorPreset.Full, GeometryAxisKind.Fixed, GeometryAxisKind.Fixed, "top left", "1; count retained, unused"),
        new(MonitorPreset.HalvesUpDown, GeometryAxisKind.Fixed, GeometryAxisKind.Split, "top left, bottom left", "2; count retained, unused"),
        new(MonitorPreset.HalvesLeftRight, GeometryAxisKind.Split, GeometryAxisKind.Fixed, "top left, top right", "2; count retained, unused"),
        new(MonitorPreset.Corners, GeometryAxisKind.Split, GeometryAxisKind.Split, "top left, top right, bottom left, bottom right", "4; count retained, unused"),
        new(MonitorPreset.HorizontalTiles, GeometryAxisKind.Tile, GeometryAxisKind.Fixed, "N top-left points left to right", "Count"),
        new(MonitorPreset.VerticalTiles, GeometryAxisKind.Fixed, GeometryAxisKind.Tile, "N top-left points top to bottom", "Count"),
        new(MonitorPreset.DiagonalTiles, GeometryAxisKind.Tile, GeometryAxisKind.Tile, "N top-left points increasing on both axes", "Count"),
        new(MonitorPreset.HalvesTiledLeftRight, GeometryAxisKind.Split, GeometryAxisKind.Tile, "N left-edge tops down, then N right-edge tops down", "2*Count (1->2, 4->8, 16->32)")
    ];

    // R2-07 natural/clamp sizing. ExpectedUpperLimitPx is max(F, E-10) on adjustable axes, null on fixed axes.
    public static readonly ImmutableArray<GeometrySizingVector> SizingVectors =
    [
        new("R2-07-natural-split-width-630", MonitorPreset.HalvesLeftRight, GeometryAxis.Width, GeometryAxisKind.Split, GeometrySizingMode.NaturalRequest, 630, 640, 1040, 21, 40, null, 1040, 640, 640, GeometryClampEffect.ReducedToEffectiveMaximum, "round(max(1040,630*21/40=330.75))=1040; clamp [640,max(640,620)=640] -> 640; floor is the effective maximum."),
        new("R2-07-natural-split-width-640", MonitorPreset.HalvesLeftRight, GeometryAxis.Width, GeometryAxisKind.Split, GeometrySizingMode.NaturalRequest, 640, 640, 1040, 21, 40, null, 1040, 640, 640, GeometryClampEffect.ReducedToEffectiveMaximum, "round(max(1040,640*21/40=336))=1040; clamp [640,max(640,630)=640] -> 640."),
        new("R2-07-natural-split-width-650", MonitorPreset.HalvesLeftRight, GeometryAxis.Width, GeometryAxisKind.Split, GeometrySizingMode.NaturalRequest, 650, 640, 1040, 21, 40, null, 1040, 640, 640, GeometryClampEffect.ReducedToEffectiveMaximum, "round(max(1040,650*21/40=341.25))=1040; clamp [640,max(640,640)=640] -> 640."),
        new("R2-07-natural-split-width-651", MonitorPreset.HalvesLeftRight, GeometryAxis.Width, GeometryAxisKind.Split, GeometrySizingMode.NaturalRequest, 651, 640, 1040, 21, 40, null, 1040, 641, 641, GeometryClampEffect.ReducedToEffectiveMaximum, "round(max(1040,651*21/40=342.025))=1040; clamp [640,max(640,641)=641] -> 641."),
        new("R2-07-natural-split-width-2020", MonitorPreset.HalvesLeftRight, GeometryAxis.Width, GeometryAxisKind.Split, GeometrySizingMode.NaturalRequest, 2020, 640, 1040, 21, 40, null, 1061, 1061, 2010, GeometryClampEffect.Unchanged, "2020*21/40=1060.5; round(max(1040,1060.5))=1061 (half up); clamp [640,2010] -> 1061."),
        new("R2-07-natural-split-width-1920", MonitorPreset.HalvesLeftRight, GeometryAxis.Width, GeometryAxisKind.Split, GeometrySizingMode.NaturalRequest, 1920, 640, 1040, 21, 40, null, 1040, 1040, 1910, GeometryClampEffect.Unchanged, "1920*21/40=1008; round(max(1040,1008))=1040; clamp [640,1910] -> 1040."),
        new("R2-07-natural-split-width-3000", MonitorPreset.HalvesLeftRight, GeometryAxis.Width, GeometryAxisKind.Split, GeometrySizingMode.NaturalRequest, 3000, 640, 1040, 21, 40, null, 1575, 1575, 2990, GeometryClampEffect.Unchanged, "3000*21/40=1575; round(max(1040,1575))=1575; clamp [640,2990] -> 1575."),
        new("R2-07-natural-split-width-100-tiny", MonitorPreset.HalvesLeftRight, GeometryAxis.Width, GeometryAxisKind.Split, GeometrySizingMode.NaturalRequest, 100, 640, 1040, 21, 40, null, 1040, 640, 640, GeometryClampEffect.ReducedToEffectiveMaximum, "round(max(1040,100*21/40=52.5))=1040; clamp [640,max(640,90)=640] -> 640; floor wins on a tiny surface."),
        new("R2-07-natural-split-height-480", MonitorPreset.HalvesUpDown, GeometryAxis.Height, GeometryAxisKind.Split, GeometrySizingMode.NaturalRequest, 480, 480, 739, 21, 40, null, 739, 480, 480, GeometryClampEffect.ReducedToEffectiveMaximum, "round(max(739,480*21/40=252))=739; clamp [480,max(480,470)=480] -> 480. Spec example: 480px usable height requests 480px."),
        new("R2-07-natural-split-height-1080", MonitorPreset.HalvesUpDown, GeometryAxis.Height, GeometryAxisKind.Split, GeometrySizingMode.NaturalRequest, 1080, 480, 739, 21, 40, null, 739, 739, 1070, GeometryClampEffect.Unchanged, "round(max(739,1080*21/40=567))=739; clamp [480,1070] -> 739."),
        new("R2-07-natural-split-height-2000", MonitorPreset.HalvesUpDown, GeometryAxis.Height, GeometryAxisKind.Split, GeometrySizingMode.NaturalRequest, 2000, 480, 739, 21, 40, null, 1050, 1050, 1990, GeometryClampEffect.Unchanged, "2000*21/40=1050; round(max(739,1050))=1050; clamp [480,1990] -> 1050."),
        new("R2-07-natural-split-height-479-below-floor", MonitorPreset.HalvesUpDown, GeometryAxis.Height, GeometryAxisKind.Split, GeometrySizingMode.NaturalRequest, 479, 480, 739, 21, 40, null, 739, 480, 480, GeometryClampEffect.ReducedToEffectiveMaximum, "round(max(739,479*21/40=251.475))=739; clamp [480,max(480,469)=480] -> 480; floor wins below the floor extent."),
        new("R2-07-natural-tile-width-1920", MonitorPreset.HorizontalTiles, GeometryAxis.Width, GeometryAxisKind.Tile, GeometrySizingMode.NaturalRequest, 1920, 640, 1040, 4, 5, null, 1536, 1536, 1910, GeometryClampEffect.Unchanged, "1920*4/5=1536; round(max(1040,1536))=1536; clamp [640,1910] -> 1536 (spec diagonal-width example)."),
        new("R2-07-natural-tile-width-1600", MonitorPreset.HorizontalTiles, GeometryAxis.Width, GeometryAxisKind.Tile, GeometrySizingMode.NaturalRequest, 1600, 640, 1040, 4, 5, null, 1280, 1280, 1590, GeometryClampEffect.Unchanged, "1600*4/5=1280; round(max(1040,1280))=1280; clamp [640,1590] -> 1280."),
        new("R2-07-natural-tile-width-1300-preferred-tie", MonitorPreset.HorizontalTiles, GeometryAxis.Width, GeometryAxisKind.Tile, GeometrySizingMode.NaturalRequest, 1300, 640, 1040, 4, 5, null, 1040, 1040, 1290, GeometryClampEffect.Unchanged, "1300*4/5=1040; max(1040,1040)=1040; clamp [640,1290] -> 1040."),
        new("R2-07-natural-tile-width-1299-preferred-wins", MonitorPreset.HorizontalTiles, GeometryAxis.Width, GeometryAxisKind.Tile, GeometrySizingMode.NaturalRequest, 1299, 640, 1040, 4, 5, null, 1040, 1040, 1289, GeometryClampEffect.Unchanged, "1299*4/5=1039.2 -> round 1039; max(1040,1039)=1040; clamp [640,1289] -> 1040."),
        new("R2-07-natural-tile-width-1000-reduced-to-max", MonitorPreset.HorizontalTiles, GeometryAxis.Width, GeometryAxisKind.Tile, GeometrySizingMode.NaturalRequest, 1000, 640, 1040, 4, 5, null, 1040, 990, 990, GeometryClampEffect.ReducedToEffectiveMaximum, "round(max(1040,1000*4/5=800))=1040; clamp [640,max(640,990)=990] -> 990."),
        new("R2-07-natural-tile-width-700-reduced-to-max", MonitorPreset.HorizontalTiles, GeometryAxis.Width, GeometryAxisKind.Tile, GeometrySizingMode.NaturalRequest, 700, 640, 1040, 4, 5, null, 1040, 690, 690, GeometryClampEffect.ReducedToEffectiveMaximum, "round(max(1040,700*4/5=560))=1040; clamp [640,max(640,690)=690] -> 690."),
        new("R2-07-natural-tile-height-1080", MonitorPreset.VerticalTiles, GeometryAxis.Height, GeometryAxisKind.Tile, GeometrySizingMode.NaturalRequest, 1080, 480, 739, 4, 5, null, 864, 864, 1070, GeometryClampEffect.Unchanged, "1080*4/5=864; round(max(739,864))=864; clamp [480,1070] -> 864 (spec diagonal-height example)."),
        new("R2-07-natural-tile-height-900-preferred-wins", MonitorPreset.VerticalTiles, GeometryAxis.Height, GeometryAxisKind.Tile, GeometrySizingMode.NaturalRequest, 900, 480, 739, 4, 5, null, 739, 739, 890, GeometryClampEffect.Unchanged, "900*4/5=720; max(739,720)=739; clamp [480,890] -> 739."),
        new("R2-07-natural-tile-height-925", MonitorPreset.VerticalTiles, GeometryAxis.Height, GeometryAxisKind.Tile, GeometrySizingMode.NaturalRequest, 925, 480, 739, 4, 5, null, 740, 740, 915, GeometryClampEffect.Unchanged, "925*4/5=740; round(max(739,740))=740; clamp [480,915] -> 740."),
        new("R2-07-natural-tile-height-500-reduced-to-max", MonitorPreset.VerticalTiles, GeometryAxis.Height, GeometryAxisKind.Tile, GeometrySizingMode.NaturalRequest, 500, 480, 739, 4, 5, null, 739, 490, 490, GeometryClampEffect.ReducedToEffectiveMaximum, "round(max(739,500*4/5=400))=739; clamp [480,max(480,490)=490] -> 490."),
        new("R2-07-natural-tile-height-470-below-floor", MonitorPreset.VerticalTiles, GeometryAxis.Height, GeometryAxisKind.Tile, GeometrySizingMode.NaturalRequest, 470, 480, 739, 4, 5, null, 739, 480, 480, GeometryClampEffect.ReducedToEffectiveMaximum, "round(max(739,470*4/5=376))=739; clamp [480,max(480,460)=480] -> 480; floor wins."),
        new("R2-07-fixed-width-1920-uses-usable", MonitorPreset.HalvesUpDown, GeometryAxis.Width, GeometryAxisKind.Fixed, GeometrySizingMode.FixedUsesUsableExtent, 1920, 640, null, 1, 1, 1040, null, 1920, null, GeometryClampEffect.FixedUsesUsableExtent, "Fixed axis: max(E=1920,F=640)=1920; retained request 1040 is ignored on this axis."),
        new("R2-07-fixed-width-640-equals-floor", MonitorPreset.Full, GeometryAxis.Width, GeometryAxisKind.Fixed, GeometrySizingMode.FixedUsesUsableExtent, 640, 640, null, 1, 1, 1040, null, 640, null, GeometryClampEffect.FixedUsesUsableExtent, "Fixed axis: max(E=640,F=640)=640."),
        new("R2-07-fixed-width-630-raised-to-floor", MonitorPreset.HalvesUpDown, GeometryAxis.Width, GeometryAxisKind.Fixed, GeometrySizingMode.FixedUsesUsableExtent, 630, 640, null, 1, 1, 1040, null, 640, null, GeometryClampEffect.FixedRaisedToFloor, "Fixed axis: max(E=630,F=640)=640; floor wins, frame overhangs by 10px. See header assumption."),
        new("R2-07-fixed-height-1080-uses-usable", MonitorPreset.HalvesLeftRight, GeometryAxis.Height, GeometryAxisKind.Fixed, GeometrySizingMode.FixedUsesUsableExtent, 1080, 480, null, 1, 1, 739, null, 1080, null, GeometryClampEffect.FixedUsesUsableExtent, "Fixed axis: max(E=1080,F=480)=1080; retained request 739 is ignored on this axis."),
        new("R2-07-fixed-height-400-raised-to-floor", MonitorPreset.HalvesLeftRight, GeometryAxis.Height, GeometryAxisKind.Fixed, GeometrySizingMode.FixedUsesUsableExtent, 400, 480, null, 1, 1, 739, null, 480, null, GeometryClampEffect.FixedRaisedToFloor, "Fixed axis: max(E=400,F=480)=480; floor wins. See header assumption."),
        new("R2-07-explicit-split-width-800-unchanged", MonitorPreset.HalvesLeftRight, GeometryAxis.Width, GeometryAxisKind.Split, GeometrySizingMode.ExplicitRequest, 1920, 640, null, null, null, 800, null, 800, 1910, GeometryClampEffect.Unchanged, "Clamp explicit 800 to [640,max(640,1910)=1910] -> 800; preferred 1040 does not constrain manual input."),
        new("R2-07-explicit-split-width-100-raised-to-floor", MonitorPreset.HalvesLeftRight, GeometryAxis.Width, GeometryAxisKind.Split, GeometrySizingMode.ExplicitRequest, 1920, 640, null, null, null, 100, null, 640, 1910, GeometryClampEffect.RaisedToFloor, "Clamp explicit 100 to [640,1910] -> 640. Positive but below floor; contrast zero/negative rejection in InvalidInputVectors."),
        new("R2-07-explicit-split-width-1910-at-maximum", MonitorPreset.HalvesLeftRight, GeometryAxis.Width, GeometryAxisKind.Split, GeometrySizingMode.ExplicitRequest, 1920, 640, null, null, null, 1910, null, 1910, 1910, GeometryClampEffect.Unchanged, "Clamp explicit 1910 (=E-10) to [640,1910] -> 1910 unchanged at the effective maximum."),
        new("R2-07-explicit-split-width-1911-above-maximum", MonitorPreset.HalvesLeftRight, GeometryAxis.Width, GeometryAxisKind.Split, GeometrySizingMode.ExplicitRequest, 1920, 640, null, null, null, 1911, null, 1910, 1910, GeometryClampEffect.ReducedToEffectiveMaximum, "Clamp explicit 1911 to [640,1910] -> 1910; saved 1911 is not rewritten by projection."),
        new("R2-07-explicit-split-height-100-raised-to-floor", MonitorPreset.HalvesUpDown, GeometryAxis.Height, GeometryAxisKind.Split, GeometrySizingMode.ExplicitRequest, 1080, 480, null, null, null, 100, null, 480, 1070, GeometryClampEffect.RaisedToFloor, "Clamp explicit height 100 to [480,1070] -> 480; floors are independent per axis."),
        new("R2-07-explicit-tile-height-2000-reduced-to-max", MonitorPreset.VerticalTiles, GeometryAxis.Height, GeometryAxisKind.Tile, GeometrySizingMode.ExplicitRequest, 1080, 480, null, null, null, 2000, null, 1070, 1070, GeometryClampEffect.ReducedToEffectiveMaximum, "Clamp explicit 2000 to [480,max(480,1070)=1070] -> 1070."),
        new("R2-07-explicit-tile-width-2000-reduced-to-max", MonitorPreset.HorizontalTiles, GeometryAxis.Width, GeometryAxisKind.Tile, GeometrySizingMode.ExplicitRequest, 1000, 640, null, null, null, 2000, null, 990, 990, GeometryClampEffect.ReducedToEffectiveMaximum, "Clamp explicit 2000 to [640,max(640,990)=990] -> 990.")
    ];

    public static readonly ImmutableArray<GeometrySlotVector> SlotVectors =
    [
        // All eight preset orders on the canonical 1920x1080 work area (R2-06).
        new("R2-06-full-count16", MonitorPreset.Full, Rect(0, 0, 1920, 1080), 16, GeometrySizingMode.FixedUsesUsableExtent, 1040, 739, 1920, 1080,
            [Slot(0, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 0, 1920, 1080, 0, 0, true, true)],
            true, "Full: one whole-work-area frame; stored count 16 retained but capacity stays 1. Retained 1040x739 ignored on fixed axes."),
        new("R2-06-halves-up-down-count1", MonitorPreset.HalvesUpDown, Rect(0, 0, 1920, 1080), 1, GeometrySizingMode.ExplicitRequest, 1040, 739, 1920, 739,
            [
                Slot(0, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 0, 1920, 739, 0, 0, true, true),
                Slot(1, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Bottom, 0, 341, 1920, 739, 0, 1080, true, true)
            ],
            true, "HalvesUpDown order top then bottom. Bottom origin 1080-739=341; bottom anchor on the inclusive bottom boundary. Count 1 retained, capacity 2."),
        new("R2-06-halves-left-right-count16", MonitorPreset.HalvesLeftRight, Rect(0, 0, 1920, 1080), 16, GeometrySizingMode.ExplicitRequest, 1040, 739, 1040, 1080,
            [
                Slot(0, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 0, 1040, 1080, 0, 0, true, true),
                Slot(1, GeometryAnchorHorizontal.Right, GeometryAnchorVertical.Top, 880, 0, 1040, 1080, 1920, 0, true, true)
            ],
            true, "HalvesLeftRight order left then right. Right origin 1920-1040=880; right anchor on the inclusive right boundary. Count 16 retained, capacity 2."),
        new("R2-06-corners-natural-count1", MonitorPreset.Corners, Rect(0, 0, 1920, 1080), 1, GeometrySizingMode.NaturalRequest, 1040, 739, 1040, 739,
            [
                Slot(0, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 0, 1040, 739, 0, 0, true, true),
                Slot(1, GeometryAnchorHorizontal.Right, GeometryAnchorVertical.Top, 880, 0, 1040, 739, 1920, 0, true, true),
                Slot(2, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Bottom, 0, 341, 1040, 739, 0, 1080, true, true),
                Slot(3, GeometryAnchorHorizontal.Right, GeometryAnchorVertical.Bottom, 880, 341, 1040, 739, 1920, 1080, true, true)
            ],
            true, "Corners order TL,TR,BL,BR. Natural split at 1920x1080: width raw round(max(1040,1008))=1040, height raw round(max(739,567))=739. Count 1 retained, capacity 4."),
        new("R2-06-horizontal-tiles-n4", MonitorPreset.HorizontalTiles, Rect(0, 0, 1920, 1080), 4, GeometrySizingMode.ExplicitRequest, 1200, 739, 1200, 1080,
            [
                Slot(0, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 0, 1200, 1080, 0, 0, true, true),
                Slot(1, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 240, 0, 1200, 1080, 240, 0, true, true),
                Slot(2, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 480, 0, 1200, 1080, 480, 0, true, true),
                Slot(3, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 720, 0, 1200, 1080, 720, 0, true, true)
            ],
            true, "HorizontalTiles N=4 left to right, all top-left anchors. Travel max(1920-1200,30)=720; offsets round(i*720/3)=0,240,480,720. Height fixed at 1080; last frame ends exactly at 1920."),
        new("R2-06-vertical-tiles-n4", MonitorPreset.VerticalTiles, Rect(0, 0, 1920, 1080), 4, GeometrySizingMode.ExplicitRequest, 1040, 800, 1920, 800,
            [
                Slot(0, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 0, 1920, 800, 0, 0, true, true),
                Slot(1, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 93, 1920, 800, 0, 93, true, true),
                Slot(2, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 187, 1920, 800, 0, 187, true, true),
                Slot(3, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 280, 1920, 800, 0, 280, true, true)
            ],
            true, "VerticalTiles N=4 top to bottom, all top-left anchors. Travel max(1080-800,30)=280; cumulative offsets round(i*280/3)=0,93,187,280 (93.33->93, 186.67->187)."),
        new("R2-06-diagonal-tiles-n4", MonitorPreset.DiagonalTiles, Rect(0, 0, 1920, 1080), 4, GeometrySizingMode.ExplicitRequest, 1200, 800, 1200, 800,
            [
                Slot(0, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 0, 1200, 800, 0, 0, true, true),
                Slot(1, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 240, 93, 1200, 800, 240, 93, true, true),
                Slot(2, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 480, 187, 1200, 800, 480, 187, true, true),
                Slot(3, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 720, 280, 1200, 800, 720, 280, true, true)
            ],
            true, "DiagonalTiles N=4 TL to BR with independent axes: X travel 720 -> 0,240,480,720; Y travel 280 -> 0,93,187,280. Last frame far edges exactly 1920x1080."),
        new("R2-06-halves-tiled-left-right-n4", MonitorPreset.HalvesTiledLeftRight, Rect(0, 0, 1920, 1080), 4, GeometrySizingMode.ExplicitRequest, 1040, 739, 1040, 739,
            [
                Slot(0, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 0, 1040, 739, 0, 0, true, true),
                Slot(1, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 114, 1040, 739, 0, 114, true, true),
                Slot(2, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 227, 1040, 739, 0, 227, true, true),
                Slot(3, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 341, 1040, 739, 0, 341, true, true),
                Slot(4, GeometryAnchorHorizontal.Right, GeometryAnchorVertical.Top, 880, 0, 1040, 739, 1920, 0, true, true),
                Slot(5, GeometryAnchorHorizontal.Right, GeometryAnchorVertical.Top, 880, 114, 1040, 739, 1920, 114, true, true),
                Slot(6, GeometryAnchorHorizontal.Right, GeometryAnchorVertical.Top, 880, 227, 1040, 739, 1920, 227, true, true),
                Slot(7, GeometryAnchorHorizontal.Right, GeometryAnchorVertical.Top, 880, 341, 1040, 739, 1920, 341, true, true)
            ],
            true, "HalvesTiledLeftRight N=4 capacity 8: left column top-to-bottom (slots 0-3) then right column (4-7). Y travel max(1080-739,30)=341; offsets round(i*341/3)=0,114,227,341. Right column pinned to right edge, anchor X=1920 inclusive."),

        // Count 1 for every tiled preset (R2-06). N=1 offsets are always zero; no division.
        new("R2-06-horizontal-tiles-n1", MonitorPreset.HorizontalTiles, Rect(0, 0, 1920, 1080), 1, GeometrySizingMode.ExplicitRequest, 1200, 739, 1200, 1080,
            [Slot(0, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 0, 1200, 1080, 0, 0, true, true)],
            true, "HorizontalTiles N=1: single slot at offset 0."),
        new("R2-06-vertical-tiles-n1", MonitorPreset.VerticalTiles, Rect(0, 0, 1920, 1080), 1, GeometrySizingMode.ExplicitRequest, 1040, 800, 1920, 800,
            [Slot(0, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 0, 1920, 800, 0, 0, true, true)],
            true, "VerticalTiles N=1: single slot at offset 0."),
        new("R2-06-diagonal-tiles-n1", MonitorPreset.DiagonalTiles, Rect(0, 0, 1920, 1080), 1, GeometrySizingMode.ExplicitRequest, 1200, 800, 1200, 800,
            [Slot(0, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 0, 1200, 800, 0, 0, true, true)],
            true, "DiagonalTiles N=1: single slot at offset (0,0) on both distributed axes."),
        new("R2-06-halves-tiled-left-right-n1", MonitorPreset.HalvesTiledLeftRight, Rect(0, 0, 1920, 1080), 1, GeometrySizingMode.ExplicitRequest, 1040, 739, 1040, 739,
            [
                Slot(0, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 0, 1040, 739, 0, 0, true, true),
                Slot(1, GeometryAnchorHorizontal.Right, GeometryAnchorVertical.Top, 880, 0, 1040, 739, 1920, 0, true, true)
            ],
            true, "HalvesTiledLeftRight N=1 capacity 2: vertical offset 0 in both columns; left slot first, then right slot at the same top."),

        // Count 16 for every tiled preset (R2-06).
        new("R2-06-horizontal-tiles-n16", MonitorPreset.HorizontalTiles, Rect(0, 0, 1920, 1080), 16, GeometrySizingMode.ExplicitRequest, 1200, 739, 1200, 1080,
            [
                Slot(0, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 0, 1200, 1080, 0, 0, true, true),
                Slot(1, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 48, 0, 1200, 1080, 48, 0, true, true),
                Slot(2, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 96, 0, 1200, 1080, 96, 0, true, true),
                Slot(3, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 144, 0, 1200, 1080, 144, 0, true, true),
                Slot(4, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 192, 0, 1200, 1080, 192, 0, true, true),
                Slot(5, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 240, 0, 1200, 1080, 240, 0, true, true),
                Slot(6, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 288, 0, 1200, 1080, 288, 0, true, true),
                Slot(7, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 336, 0, 1200, 1080, 336, 0, true, true),
                Slot(8, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 384, 0, 1200, 1080, 384, 0, true, true),
                Slot(9, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 432, 0, 1200, 1080, 432, 0, true, true),
                Slot(10, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 480, 0, 1200, 1080, 480, 0, true, true),
                Slot(11, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 528, 0, 1200, 1080, 528, 0, true, true),
                Slot(12, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 576, 0, 1200, 1080, 576, 0, true, true),
                Slot(13, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 624, 0, 1200, 1080, 624, 0, true, true),
                Slot(14, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 672, 0, 1200, 1080, 672, 0, true, true),
                Slot(15, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 720, 0, 1200, 1080, 720, 0, true, true)
            ],
            true, "HorizontalTiles N=16: travel 720 over 15 intervals = +48 per slot, offsets 0,48,...,720. Count changes spacing only, size stays 1200x1080."),
        new("R2-06-vertical-tiles-n16", MonitorPreset.VerticalTiles, Rect(0, 0, 1920, 1080), 16, GeometrySizingMode.ExplicitRequest, 1040, 800, 1920, 800,
            [
                Slot(0, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 0, 1920, 800, 0, 0, true, true),
                Slot(1, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 19, 1920, 800, 0, 19, true, true),
                Slot(2, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 37, 1920, 800, 0, 37, true, true),
                Slot(3, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 56, 1920, 800, 0, 56, true, true),
                Slot(4, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 75, 1920, 800, 0, 75, true, true),
                Slot(5, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 93, 1920, 800, 0, 93, true, true),
                Slot(6, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 112, 1920, 800, 0, 112, true, true),
                Slot(7, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 131, 1920, 800, 0, 131, true, true),
                Slot(8, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 149, 1920, 800, 0, 149, true, true),
                Slot(9, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 168, 1920, 800, 0, 168, true, true),
                Slot(10, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 187, 1920, 800, 0, 187, true, true),
                Slot(11, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 205, 1920, 800, 0, 205, true, true),
                Slot(12, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 224, 1920, 800, 0, 224, true, true),
                Slot(13, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 243, 1920, 800, 0, 243, true, true),
                Slot(14, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 261, 1920, 800, 0, 261, true, true),
                Slot(15, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 280, 1920, 800, 0, 280, true, true)
            ],
            true, "VerticalTiles N=16: travel 280 over 15 intervals; cumulative round(i*280/15)=0,19,37,56,75,93,112,131,149,168,187,205,224,243,261,280. Repeating a rounded 19px step would wrongly end at 285."),
        new("R2-06-diagonal-tiles-n16", MonitorPreset.DiagonalTiles, Rect(0, 0, 1920, 1080), 16, GeometrySizingMode.ExplicitRequest, 1200, 800, 1200, 800,
            [
                Slot(0, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 0, 1200, 800, 0, 0, true, true),
                Slot(1, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 48, 19, 1200, 800, 48, 19, true, true),
                Slot(2, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 96, 37, 1200, 800, 96, 37, true, true),
                Slot(3, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 144, 56, 1200, 800, 144, 56, true, true),
                Slot(4, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 192, 75, 1200, 800, 192, 75, true, true),
                Slot(5, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 240, 93, 1200, 800, 240, 93, true, true),
                Slot(6, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 288, 112, 1200, 800, 288, 112, true, true),
                Slot(7, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 336, 131, 1200, 800, 336, 131, true, true),
                Slot(8, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 384, 149, 1200, 800, 384, 149, true, true),
                Slot(9, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 432, 168, 1200, 800, 432, 168, true, true),
                Slot(10, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 480, 187, 1200, 800, 480, 187, true, true),
                Slot(11, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 528, 205, 1200, 800, 528, 205, true, true),
                Slot(12, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 576, 224, 1200, 800, 576, 224, true, true),
                Slot(13, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 624, 243, 1200, 800, 624, 243, true, true),
                Slot(14, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 672, 261, 1200, 800, 672, 261, true, true),
                Slot(15, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 720, 280, 1200, 800, 720, 280, true, true)
            ],
            true, "DiagonalTiles N=16: X offsets +48 steps to 720 and Y offsets per R2-06-vertical-tiles-n16 applied per slot index; axes distribute independently."),
        new("R2-06-halves-tiled-left-right-n16", MonitorPreset.HalvesTiledLeftRight, Rect(0, 0, 1920, 1080), 16, GeometrySizingMode.ExplicitRequest, 1040, 800, 1040, 800,
            [
                Slot(0, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 0, 1040, 800, 0, 0, true, true),
                Slot(1, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 19, 1040, 800, 0, 19, true, true),
                Slot(2, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 37, 1040, 800, 0, 37, true, true),
                Slot(3, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 56, 1040, 800, 0, 56, true, true),
                Slot(4, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 75, 1040, 800, 0, 75, true, true),
                Slot(5, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 93, 1040, 800, 0, 93, true, true),
                Slot(6, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 112, 1040, 800, 0, 112, true, true),
                Slot(7, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 131, 1040, 800, 0, 131, true, true),
                Slot(8, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 149, 1040, 800, 0, 149, true, true),
                Slot(9, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 168, 1040, 800, 0, 168, true, true),
                Slot(10, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 187, 1040, 800, 0, 187, true, true),
                Slot(11, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 205, 1040, 800, 0, 205, true, true),
                Slot(12, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 224, 1040, 800, 0, 224, true, true),
                Slot(13, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 243, 1040, 800, 0, 243, true, true),
                Slot(14, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 261, 1040, 800, 0, 261, true, true),
                Slot(15, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 280, 1040, 800, 0, 280, true, true),
                Slot(16, GeometryAnchorHorizontal.Right, GeometryAnchorVertical.Top, 880, 0, 1040, 800, 1920, 0, true, true),
                Slot(17, GeometryAnchorHorizontal.Right, GeometryAnchorVertical.Top, 880, 19, 1040, 800, 1920, 19, true, true),
                Slot(18, GeometryAnchorHorizontal.Right, GeometryAnchorVertical.Top, 880, 37, 1040, 800, 1920, 37, true, true),
                Slot(19, GeometryAnchorHorizontal.Right, GeometryAnchorVertical.Top, 880, 56, 1040, 800, 1920, 56, true, true),
                Slot(20, GeometryAnchorHorizontal.Right, GeometryAnchorVertical.Top, 880, 75, 1040, 800, 1920, 75, true, true),
                Slot(21, GeometryAnchorHorizontal.Right, GeometryAnchorVertical.Top, 880, 93, 1040, 800, 1920, 93, true, true),
                Slot(22, GeometryAnchorHorizontal.Right, GeometryAnchorVertical.Top, 880, 112, 1040, 800, 1920, 112, true, true),
                Slot(23, GeometryAnchorHorizontal.Right, GeometryAnchorVertical.Top, 880, 131, 1040, 800, 1920, 131, true, true),
                Slot(24, GeometryAnchorHorizontal.Right, GeometryAnchorVertical.Top, 880, 149, 1040, 800, 1920, 149, true, true),
                Slot(25, GeometryAnchorHorizontal.Right, GeometryAnchorVertical.Top, 880, 168, 1040, 800, 1920, 168, true, true),
                Slot(26, GeometryAnchorHorizontal.Right, GeometryAnchorVertical.Top, 880, 187, 1040, 800, 1920, 187, true, true),
                Slot(27, GeometryAnchorHorizontal.Right, GeometryAnchorVertical.Top, 880, 205, 1040, 800, 1920, 205, true, true),
                Slot(28, GeometryAnchorHorizontal.Right, GeometryAnchorVertical.Top, 880, 224, 1040, 800, 1920, 224, true, true),
                Slot(29, GeometryAnchorHorizontal.Right, GeometryAnchorVertical.Top, 880, 243, 1040, 800, 1920, 243, true, true),
                Slot(30, GeometryAnchorHorizontal.Right, GeometryAnchorVertical.Top, 880, 261, 1040, 800, 1920, 261, true, true),
                Slot(31, GeometryAnchorHorizontal.Right, GeometryAnchorVertical.Top, 880, 280, 1040, 800, 1920, 280, true, true)
            ],
            true, "HalvesTiledLeftRight N=16 capacity 32: slots 0-15 left column then 16-31 right column, identical Y offsets round(i*280/15) in both columns."),

        // Contract spacing examples, cumulative rounding, negative origins and floors.
        new("R2-06-horizontal-tiles-n5-minimum-spacing-1590", MonitorPreset.HorizontalTiles, Rect(0, 0, 1600, 900), 5, GeometrySizingMode.ExplicitRequest, 1590, 739, 1590, 900,
            [
                Slot(0, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 0, 1590, 900, 0, 0, true, true),
                Slot(1, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 10, 0, 1590, 900, 10, 0, true, true),
                Slot(2, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 20, 0, 1590, 900, 20, 0, true, false),
                Slot(3, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 30, 0, 1590, 900, 30, 0, true, false),
                Slot(4, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 40, 0, 1590, 900, 40, 0, true, false)
            ],
            true, "Contract example: width 1600, five slots of 1590. Travel max(1600-1590,40)=40 -> offsets 0,10,20,30,40. Slot 1 ends exactly at 1600 (inside); slots 2-4 overhang (last by 30px) yet every top-left anchor is visible. Adjacent frames overlap by 1580px."),
        new("R2-06-horizontal-tiles-n7-1200", MonitorPreset.HorizontalTiles, Rect(0, 0, 1920, 1080), 7, GeometrySizingMode.ExplicitRequest, 1200, 739, 1200, 1080,
            [
                Slot(0, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 0, 1200, 1080, 0, 0, true, true),
                Slot(1, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 120, 0, 1200, 1080, 120, 0, true, true),
                Slot(2, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 240, 0, 1200, 1080, 240, 0, true, true),
                Slot(3, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 360, 0, 1200, 1080, 360, 0, true, true),
                Slot(4, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 480, 0, 1200, 1080, 480, 0, true, true),
                Slot(5, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 600, 0, 1200, 1080, 600, 0, true, true),
                Slot(6, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 720, 0, 1200, 1080, 720, 0, true, true)
            ],
            true, "Contract example: width 1920, seven slots of 1200. Travel 720 over 6 intervals -> 0,120,240,360,480,600,720."),
        new("R2-07-horizontal-tiles-negative-origin-half-up", MonitorPreset.HorizontalTiles, Rect(-1920, 0, 1601, 900), 3, GeometrySizingMode.ExplicitRequest, 1200, 739, 1200, 900,
            [
                Slot(0, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, -1920, 0, 1200, 900, -1920, 0, true, true),
                Slot(1, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, -1719, 0, 1200, 900, -1719, 0, true, true),
                Slot(2, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, -1519, 0, 1200, 900, -1519, 0, true, true)
            ],
            true, "Contract example: origin -1920, extent 1601, three tiles of 1200. Local offsets round(i*401/2)=0,201 (200.5 half up),401 -> desktop -1920,-1719,-1519. Last right edge -319 equals work right edge -1920+1601."),
        new("R2-07-horizontal-tiles-cumulative-rounding-100", MonitorPreset.HorizontalTiles, Rect(0, 0, 1600, 900), 4, GeometrySizingMode.ExplicitRequest, 1500, 739, 1500, 900,
            [
                Slot(0, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 0, 1500, 900, 0, 0, true, true),
                Slot(1, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 33, 0, 1500, 900, 33, 0, true, true),
                Slot(2, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 67, 0, 1500, 900, 67, 0, true, true),
                Slot(3, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 100, 0, 1500, 900, 100, 0, true, true)
            ],
            true, "Travel max(1600-1500,30)=100 over 3 intervals; cumulative round(i*100/3)=0,33,67,100. Repeating rounded step 33 would wrongly give 0,33,66,99."),
        new("R2-06-vertical-tiles-n5-minimum-spacing-1070", MonitorPreset.VerticalTiles, Rect(0, 0, 1920, 1080), 5, GeometrySizingMode.ExplicitRequest, 1040, 1070, 1920, 1070,
            [
                Slot(0, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 0, 1920, 1070, 0, 0, true, true),
                Slot(1, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 10, 1920, 1070, 0, 10, true, true),
                Slot(2, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 20, 1920, 1070, 0, 20, true, false),
                Slot(3, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 30, 1920, 1070, 0, 30, true, false),
                Slot(4, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 40, 1920, 1070, 0, 40, true, false)
            ],
            true, "Vertical analogue of the 1590 contract case: travel max(1080-1070,40)=40 -> 0,10,20,30,40. Slot 1 bottom is exactly 1080 (inside); slots 2-4 overhang below (last by 30px) with visible top-left anchors."),
        new("R2-06-horizontal-tiles-n5-negative-minimum-spacing", MonitorPreset.HorizontalTiles, Rect(-1600, -900, 1600, 900), 5, GeometrySizingMode.ExplicitRequest, 1590, 739, 1590, 900,
            [
                Slot(0, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, -1600, -900, 1590, 900, -1600, -900, true, true),
                Slot(1, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, -1590, -900, 1590, 900, -1590, -900, true, true),
                Slot(2, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, -1580, -900, 1590, 900, -1580, -900, true, false),
                Slot(3, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, -1570, -900, 1590, 900, -1570, -900, true, false),
                Slot(4, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, -1560, -900, 1590, 900, -1560, -900, true, false)
            ],
            true, "Negative-origin form of the 1600/1590/N=5 case: local offsets 0,10,20,30,40 added to origin -1600. Work right edge is 0; slot 1 ends at 0 (inside), slots 2-4 overhang."),
        new("R2-06-halves-tiled-left-right-n4-negative-origin", MonitorPreset.HalvesTiledLeftRight, Rect(-1920, -160, 1920, 1080), 4, GeometrySizingMode.ExplicitRequest, 1040, 739, 1040, 739,
            [
                Slot(0, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, -1920, -160, 1040, 739, -1920, -160, true, true),
                Slot(1, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, -1920, -46, 1040, 739, -1920, -46, true, true),
                Slot(2, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, -1920, 67, 1040, 739, -1920, 67, true, true),
                Slot(3, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, -1920, 181, 1040, 739, -1920, 181, true, true),
                Slot(4, GeometryAnchorHorizontal.Right, GeometryAnchorVertical.Top, -1040, -160, 1040, 739, 0, -160, true, true),
                Slot(5, GeometryAnchorHorizontal.Right, GeometryAnchorVertical.Top, -1040, -46, 1040, 739, 0, -46, true, true),
                Slot(6, GeometryAnchorHorizontal.Right, GeometryAnchorVertical.Top, -1040, 67, 1040, 739, 0, 67, true, true),
                Slot(7, GeometryAnchorHorizontal.Right, GeometryAnchorVertical.Top, -1040, 181, 1040, 739, 0, 181, true, true)
            ],
            true, "Split-tiling on a negative-origin work area (right edge 0, bottom 920). Right column local offset 1920-1040=880, so X=-1920+880=-1040 with right anchors at X=0, the inclusive right boundary. Y offsets 0,114,227,341 shifted by origin Y=-160."),
        new("R2-07-halves-left-right-natural-2020-negative", MonitorPreset.HalvesLeftRight, Rect(-1920, -160, 2020, 1080), 4, GeometrySizingMode.NaturalRequest, 1061, 739, 1061, 1080,
            [
                Slot(0, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, -1920, -160, 1061, 1080, -1920, -160, true, true),
                Slot(1, GeometryAnchorHorizontal.Right, GeometryAnchorVertical.Top, -961, -160, 1061, 1080, 100, -160, true, true)
            ],
            true, "Natural split width at E=2020 is 1061 (1060.5 half up). Work right edge -1920+2020=100; right slot X=100-1061=-961 and its right anchor is X=100 inclusive."),
        new("R2-07-halves-left-right-floor-630", MonitorPreset.HalvesLeftRight, Rect(0, 0, 630, 1080), 4, GeometrySizingMode.NaturalRequest, 1040, 739, 640, 1080,
            [
                Slot(0, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 0, 640, 1080, 0, 0, true, false),
                Slot(1, GeometryAnchorHorizontal.Right, GeometryAnchorVertical.Top, -10, 0, 640, 1080, 630, 0, true, false)
            ],
            true, "Floor conflict: E=630 natural width clamps to floor 640. Left frame overhangs right by 10; right frame origin 630-640=-10 overhangs left by 10. Both anchors (630 left edge corner and 630 right boundary) pass Q54 despite neither frame being contained."),
        new("R2-07-halves-up-down-floor-height-480", MonitorPreset.HalvesUpDown, Rect(0, 0, 1920, 480), 4, GeometrySizingMode.NaturalRequest, 1040, 739, 1920, 480,
            [
                Slot(0, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 0, 1920, 480, 0, 0, true, true),
                Slot(1, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Bottom, 0, 0, 1920, 480, 0, 480, true, true)
            ],
            true, "Floor conflict: E=480 natural split height clamps to 480. Bottom origin 480-480=0, so both frames coincide exactly (complete overlap); top anchor Y=0 and bottom anchor Y=480 both pass inclusively."),
        new("R2-07-corners-tiny-floors-630x470", MonitorPreset.Corners, Rect(0, 0, 630, 470), 4, GeometrySizingMode.NaturalRequest, 1040, 739, 640, 480,
            [
                Slot(0, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 0, 640, 480, 0, 0, true, false),
                Slot(1, GeometryAnchorHorizontal.Right, GeometryAnchorVertical.Top, -10, 0, 640, 480, 630, 0, true, false),
                Slot(2, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Bottom, 0, -10, 640, 480, 0, 470, true, false),
                Slot(3, GeometryAnchorHorizontal.Right, GeometryAnchorVertical.Bottom, -10, -10, 640, 480, 630, 470, true, false)
            ],
            true, "Both floors win on a 630x470 work area: effective 640x480. All four corner anchors sit exactly on the inclusive boundaries and pass; every frame overhangs. Contrast with tile spacing, which can push a top-left anchor off-surface (R2-06-horizontal-tiles-n16-tiny-anchor-outside)."),
        new("R2-07-full-tiny-fixed-floor-630x470", MonitorPreset.Full, Rect(0, 0, 630, 470), 4, GeometrySizingMode.FixedUsesUsableExtent, 1040, 739, 640, 480,
            [Slot(0, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 0, 640, 480, 0, 0, true, false)],
            true, "Fixed axes subject to the floor: effective max(630,640) x max(470,480) = 640x480, overhanging the 630x470 work area while the top-left anchor passes. See header assumption."),
        new("R2-07-horizontal-tiles-n1-floor-630", MonitorPreset.HorizontalTiles, Rect(0, 0, 630, 1080), 1, GeometrySizingMode.NaturalRequest, 1040, 739, 640, 1080,
            [Slot(0, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 0, 640, 1080, 0, 0, true, false)],
            true, "Tile floor conflict at N=1: natural tile width round(max(1040,504))=1040 clamps to 640 at E=630. Single tile offset is 0 (no travel formula) and its top-left anchor passes; the frame overhangs right by 10."),
        new("R2-07-halves-left-right-explicit-3000-above-max", MonitorPreset.HalvesLeftRight, Rect(0, 0, 1920, 1080), 4, GeometrySizingMode.ExplicitRequest, 3000, 739, 1910, 1080,
            [
                Slot(0, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 0, 1910, 1080, 0, 0, true, true),
                Slot(1, GeometryAnchorHorizontal.Right, GeometryAnchorVertical.Top, 10, 0, 1910, 1080, 1920, 0, true, true)
            ],
            true, "Explicit 3000 clamps to the effective maximum max(640,1920-10)=1910 without rewriting the saved value. Right origin 1920-1910=10; frames overlap by 1900px and both are contained."),
        new("R2-06-horizontal-tiles-n16-tiny-anchor-outside", MonitorPreset.HorizontalTiles, Rect(0, 0, 149, 1080), 16, GeometrySizingMode.ExplicitRequest, 640, 739, 640, 1080,
            [
                Slot(0, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 0, 0, 640, 1080, 0, 0, true, false),
                Slot(1, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 10, 0, 640, 1080, 10, 0, true, false),
                Slot(2, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 20, 0, 640, 1080, 20, 0, true, false),
                Slot(3, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 30, 0, 640, 1080, 30, 0, true, false),
                Slot(4, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 40, 0, 640, 1080, 40, 0, true, false),
                Slot(5, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 50, 0, 640, 1080, 50, 0, true, false),
                Slot(6, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 60, 0, 640, 1080, 60, 0, true, false),
                Slot(7, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 70, 0, 640, 1080, 70, 0, true, false),
                Slot(8, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 80, 0, 640, 1080, 80, 0, true, false),
                Slot(9, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 90, 0, 640, 1080, 90, 0, true, false),
                Slot(10, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 100, 0, 640, 1080, 100, 0, true, false),
                Slot(11, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 110, 0, 640, 1080, 110, 0, true, false),
                Slot(12, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 120, 0, 640, 1080, 120, 0, true, false),
                Slot(13, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 130, 0, 640, 1080, 130, 0, true, false),
                Slot(14, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 140, 0, 640, 1080, 140, 0, true, false),
                Slot(15, GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 150, 0, 640, 1080, 150, 0, false, false)
            ],
            false, "Generated invisible anchor: E=149, effective width 640 (floor/effective maximum), N=16 travel max(149-640,150)=150 -> offsets 0,10,...,150. Slot 14 anchor X=140 is inside; slot 15 anchor X=150 is one pixel beyond the inclusive right boundary 149 and fails Q54. All frames overhang because 640 > 149.")
    ];

    // Q54 inclusive-boundary checks on candidate frames. Work area (100,50,1920,1080):
    // inclusive X range [100,2020], inclusive Y range [50,1130].
    public static readonly ImmutableArray<GeometryAnchorVector> AnchorVectors =
    [
        new("R2-07-anchor-top-left-corner-pass", Rect(100, 50, 1920, 1080), Rect(100, 50, 800, 600), GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 100, 50, true, true, "Top-left boundary corner passes inclusively."),
        new("R2-07-anchor-top-right-corner-pass", Rect(100, 50, 1920, 1080), Rect(1220, 50, 800, 600), GeometryAnchorHorizontal.Right, GeometryAnchorVertical.Top, 2020, 50, true, true, "Right anchor X=1220+800=2020 on the inclusive right boundary passes."),
        new("R2-07-anchor-bottom-left-corner-pass", Rect(100, 50, 1920, 1080), Rect(100, 530, 800, 600), GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Bottom, 100, 1130, true, true, "Bottom anchor Y=530+600=1130 on the inclusive bottom boundary passes."),
        new("R2-07-anchor-bottom-right-corner-pass", Rect(100, 50, 1920, 1080), Rect(1220, 530, 800, 600), GeometryAnchorHorizontal.Right, GeometryAnchorVertical.Bottom, 2020, 1130, true, true, "Bottom-right corner on both inclusive boundaries passes; frame contained exactly."),
        new("R2-07-anchor-right-one-pixel-beyond-fails", Rect(100, 50, 1920, 1080), Rect(1221, 530, 800, 600), GeometryAnchorHorizontal.Right, GeometryAnchorVertical.Bottom, 2021, 1130, false, false, "Right anchor X=2021 is one pixel beyond 2020 and fails even though the bottom anchor is on its boundary and almost all of the frame is on screen."),
        new("R2-07-anchor-bottom-one-pixel-beyond-fails", Rect(100, 50, 1920, 1080), Rect(1220, 531, 800, 600), GeometryAnchorHorizontal.Right, GeometryAnchorVertical.Bottom, 2020, 1131, false, false, "Bottom anchor Y=1131 is one pixel beyond 1130 and fails even though the right anchor is on its boundary."),
        new("R2-07-anchor-left-one-pixel-beyond-fails", Rect(100, 50, 1920, 1080), Rect(99, 50, 800, 600), GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 99, 50, false, false, "Left anchor X=99 is one pixel before the left boundary 100 and fails."),
        new("R2-07-anchor-top-one-pixel-beyond-fails", Rect(100, 50, 1920, 1080), Rect(100, 49, 800, 600), GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 100, 49, false, false, "Top anchor Y=49 is one pixel above the top boundary 50 and fails."),
        new("R2-07-anchor-right-one-pixel-inside-pass", Rect(100, 50, 1920, 1080), Rect(1219, 50, 800, 600), GeometryAnchorHorizontal.Right, GeometryAnchorVertical.Top, 2019, 50, true, true, "Right anchor X=2019 is one pixel inside the right boundary and passes."),
        new("R2-07-anchor-top-left-pass-frame-extends-beyond", Rect(100, 50, 1920, 1080), Rect(100, 50, 4000, 3000), GeometryAnchorHorizontal.Left, GeometryAnchorVertical.Top, 100, 50, true, false, "Top-left anchor on the corner passes while the non-anchored right/bottom edges extend far beyond the work area."),
        new("R2-07-anchor-bottom-right-pass-frame-extends-beyond", Rect(100, 50, 1920, 1080), Rect(-1980, -1870, 4000, 3000), GeometryAnchorHorizontal.Right, GeometryAnchorVertical.Bottom, 2020, 1130, true, false, "Bottom-right anchor (-1980+4000, -1870+3000)=(2020,1130) passes inclusively while the frame extends far beyond the left/top edges; no containment or minimum-visible-area test."),
        new("R2-07-anchor-tiny-work-bottom-right-boundary-pass", Rect(0, 0, 1, 1), Rect(-639, -479, 640, 480), GeometryAnchorHorizontal.Right, GeometryAnchorVertical.Bottom, 1, 1, true, false, "Tiny 1x1 work area: bottom-right anchor (1,1) on both inclusive boundaries passes even though the 640x480 frame massively overhangs. Anchor visibility is validated separately on tiny surfaces."),
        new("R2-07-anchor-tiny-work-right-one-beyond-fails", Rect(0, 0, 1, 1), Rect(-638, -479, 640, 480), GeometryAnchorHorizontal.Right, GeometryAnchorVertical.Bottom, 2, 1, false, false, "Tiny 1x1 work area: right anchor X=2 is one pixel beyond the boundary 1 and fails.")
    ];

    // Invalid inputs are rejected BEFORE floors/limits: a zero or negative request must
    // not be silently raised to 640/480, and a zero/negative usable extent must not be
    // silently replaced by the floor. ExpectedAccepted is false for every vector here.
    public static readonly ImmutableArray<GeometryInvalidInputVector> InvalidInputVectors =
    [
        new("R2-07-invalid-zero-request-width", "Explicit split width request of zero on a valid 1920x1080 work area.", MonitorPreset.HalvesLeftRight, GeometrySizingMode.ExplicitRequest, 1920, 1080, 0, 739, 4, GeometryInvalidReason.ZeroRequestWidth, false, "Zero size rejected before the request floor; clamping 0 up to 640 would be wrong."),
        new("R2-07-invalid-zero-request-height", "Explicit split height request of zero on a valid 1920x1080 work area.", MonitorPreset.HalvesUpDown, GeometrySizingMode.ExplicitRequest, 1920, 1080, 1040, 0, 4, GeometryInvalidReason.ZeroRequestHeight, false, "Zero height rejected before the 480 floor."),
        new("R2-07-invalid-negative-request-width", "Explicit split width request of -800 on a valid work area.", MonitorPreset.HalvesLeftRight, GeometrySizingMode.ExplicitRequest, 1920, 1080, -800, 739, 4, GeometryInvalidReason.NegativeRequestWidth, false, "Negative width rejected before limits; floors apply only to valid positive requests."),
        new("R2-07-invalid-negative-request-height", "Explicit tile height request of -1 on a valid work area.", MonitorPreset.VerticalTiles, GeometrySizingMode.ExplicitRequest, 1920, 1080, 1040, -1, 4, GeometryInvalidReason.NegativeRequestHeight, false, "Negative height rejected before limits."),
        new("R2-07-invalid-zero-usable-width-natural", "Zero usable width with a natural split request.", MonitorPreset.HalvesLeftRight, GeometrySizingMode.NaturalRequest, 0, 1080, 1040, 739, 4, GeometryInvalidReason.ZeroUsableWidth, false, "Zero usable extent rejected before natural sizing and the floor; the floor must not invent a 640px work width."),
        new("R2-07-invalid-zero-usable-height-natural", "Zero usable height with a natural split request.", MonitorPreset.HalvesUpDown, GeometrySizingMode.NaturalRequest, 1920, 0, 1040, 739, 4, GeometryInvalidReason.ZeroUsableHeight, false, "Zero usable height rejected before natural sizing and the floor."),
        new("R2-07-invalid-negative-usable-width", "Negative usable width extent (a negative origin is legal; a negative extent is not).", MonitorPreset.Corners, GeometrySizingMode.NaturalRequest, -1920, 1080, 1040, 739, 4, GeometryInvalidReason.NegativeUsableWidth, false, "UsableExtentPx=-1920 is an extent, not an origin. Rejected before limits."),
        new("R2-07-invalid-negative-usable-height", "Negative usable height extent with otherwise valid inputs.", MonitorPreset.DiagonalTiles, GeometrySizingMode.NaturalRequest, 1920, -1080, 1200, 800, 4, GeometryInvalidReason.NegativeUsableHeight, false, "Negative usable height rejected before limits."),
        new("R2-06-invalid-zero-count", "Horizontal tile count of zero with otherwise valid dimensions.", MonitorPreset.HorizontalTiles, GeometrySizingMode.ExplicitRequest, 1920, 1080, 1200, 739, 0, GeometryInvalidReason.ZeroCount, false, "Count must be 1-16; zero is rejected before any distribution (which would divide by N-1)."),
        new("R2-06-invalid-count-17", "Split-tile count of 17 with otherwise valid dimensions.", MonitorPreset.HalvesTiledLeftRight, GeometrySizingMode.ExplicitRequest, 1920, 1080, 1040, 739, 17, GeometryInvalidReason.CountAboveSixteen, false, "Count must be 1-16 (capacity 32 max for split tiling); 17 is rejected before projection.")
    ];

    private static DesktopRect Rect(int x, int y, int width, int height) =>
        new(x, y, width, height, CoordinateSpace.WindowsPhysicalPixels);

    private static ExpectedGeometrySlot Slot(int slotIndex, GeometryAnchorHorizontal horizontalAnchor,
        GeometryAnchorVertical verticalAnchor, int x, int y, int width, int height, int anchorX, int anchorY,
        bool anchorVisibleInclusive, bool frameFullyInsideWorkArea) =>
        new(slotIndex, horizontalAnchor, verticalAnchor, Rect(x, y, width, height), anchorX, anchorY,
            anchorVisibleInclusive, frameFullyInsideWorkArea);
}
