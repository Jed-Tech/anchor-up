# EVE minimum window size across display scales

2026-12-11 (Mountain time). Two windowed EVE clients on the same 150% display
had different enforced outer minimums: **1560 x 1109** and **1046 x 756**.
The first window reported 96 DPI and the second reported 144 DPI. Both reported
system DPI awareness. Moving the second window to the 100% display reduced its
enforced outer minimum to **697 x 504** without changing its reported DPI.

## Setup and measurements

Both displays were 1920 x 1080. The left display changed from 100% to 175%,
then 125%, then 150%. The right display stayed at 100%. Client A (PID 31560)
was running before the scaling changes. Client B (PID 18552) launched while
the left display was at 150%. Both were `exefile.exe` windows of class
`trinityWindow`. The PIDs identify only this session.

The inspection thread used per-monitor DPI awareness v2. Outer, visible and
client sizes below are physical pixels, width x height. The outer rectangle
includes invisible resize borders. The visible frame came from DWM extended
frame bounds. The client area excludes window decorations. `minTrack` is the
raw `WM_GETMINMAXINFO` response, not a measurement of the visible frame.

## Measured minimums

| Client | Window DPI | Display scale | Reported minTrack | Outer | Visible frame | Client area |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| A | 96 | 100% | 1040 x 739 | 1040 x 739 | 1026 x 732 | 1024 x 700 |
| A | 96 | 175% | 1040 x 739 | 1820 x 1293 | 1794 x 1280 | 1792 x 1225 |
| A | 96 | 125% | 1040 x 739 | 1300 x 924 | 1282 x 915 | 1280 x 875 |
| A | 96 | 150% | 1040 x 739 | 1560 x 1109 | 1538 x 1098 | 1536 x 1050 |
| B | 144 | 150% | 1046 x 756 | 1046 x 756 | 1026 x 746 | 1024 x 700 |
| B | 144 | 100% | 1046 x 756 | 697 x 504 | 683 x 497 | 682 x 466 |

## Experiment log

`SetWindowPos` requests used outer dimensions without activation or Z-order
changes. Every resize returned success, including requests that were clamped.
For each forced resize, the first reading after the call, the reading around
250 ms and the reading around two seconds agreed on geometry. These samples
do not measure rendering latency or rule out changes between observations.

1. **Manual minimum, A at 100%.** The smallest manually achieved outer size
   matched minTrack. The visible width was 1026, distinct from the 1040 visible
   pixels in the earlier [Windows Snap measurements](windows-placement.md).
2. **Forced minimum, A at 100%.** A 520 x 370 request at minimum left the
   window unchanged. Starting again from 1635 x 936, requests for 520 x 370
   and 300 x 200 both produced 1040 x 739. A separate 1400 x 900 request
   succeeded exactly. The original 1635 x 936 bounds were restored.
3. **Manual minimum, A at 175%.** The smallest manually achieved outer size
   was 1820 x 1293. The visible frame was 200 pixels taller than the display.
4. **Forced minimum, A at 175%.** A larger 1900 x 1350 request produced
   1901 x 1349. Requests for 1040 x 739, 520 x 370 and 300 x 200 each returned
   the window to the same minimum measured manually in experiment 3.
5. **A at 125%.** Before any resize request, the window measured 1300 x 924.
   It accepted 1500 x 1000 exactly. The three smaller requests from experiment 4
   all produced 1300 x 924. The first minTrack query after requesting 1040 x 739
   failed; later queries returned 1040 x 739. Geometry was unchanged across samples.
6. **A at 150%.** Before any resize request, the window measured 1560 x 1109.
   It accepted 1700 x 1200 exactly. The same three smaller requests all produced
   1560 x 1109. Its visible minimum exceeded the display height by 18 pixels.
7. **Fresh client B at 150%.** B started the test at 1060 x 1104 and accepted
   1100 x 900 exactly. The same three smaller requests all produced 1046 x 756.
   B returned to 1060 x 1104 at (800, 221). A measured 1560 x 1109 at (63, 0)
   before and after the test.
8. **B moved from 150% to 100%.** A move without an explicit resize produced
   707 x 736 at (2150, 100). B accepted 900 x 700 exactly. Both 520 x 370 and
   300 x 200 produced 697 x 504. After returning to the left display, B measured
   1060 x 1104 at (800, 221). A's bounds again matched its pre-test bounds.

## Relationship observed in these measurements

Across all six rows, multiplying each reported minTrack dimension by
`(96 x display scale factor) / window DPI` and rounding to the nearest pixel
with positive ties rounded up reproduced all 12 measured outer dimensions.
For B at 100%, the factor was 96/144, not 1: 1046 x 96/144 rounded to 697,
and 756 x 96/144 was 504.

The same rounding did not exactly reproduce every client or visible dimension.
For B at 100%, scaling 1024 x 700 by 96/144 predicted 683 x 467; the measured
client area was 682 x 466. For A at 175%, scaling the original 1026 x 732
visible frame gave 1795.5 x 1281 before rounding, versus 1794 x 1280 observed.

The two processes differed in launch conditions as well as identity. These
observations do not isolate launch scaling as the sole cause of the difference,
establish a universal rounding rule, or cover other EVE builds, window modes,
DPI-awareness modes or Windows installations.
