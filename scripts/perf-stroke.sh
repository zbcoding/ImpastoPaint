#!/usr/bin/env bash
# Measures canvas lag: opens an image in Impasto, draws one synthetic brush stroke (one point per
# frame) and prints frame interval, tool, canvas-update and GTK layout+paint timings, then exits.
# Opens a real window on the desktop for a few seconds; it takes no pointer input from the user.
#
# Usage: scripts/perf-stroke.sh [IMAGE] [VAR=VALUE ...]
#   IMAGE defaults to a generated 4000x3000 noise image (needs ImageMagick).
#   Variables are passed to Impasto, e.g.
#     GSK_RENDERER=ngl|vulkan|cairo   GTK renderer to compare
#     IMPASTO_PERF_ZOOM=2             canvas zoom
#     IMPASTO_PERF_FRAMES=300         stroke length in frames
#     IMPASTO_PERF_TOOL=EraserTool    tool type name
#     IMPASTO_PERF_EXPORT=1           time the autosave (.ora) export instead of a stroke
# A frame interval p50 near one refresh period (16.7 ms at 60 Hz) means the stroke keeps up.
set -eu

cd "$(dirname "$0")/.."

image=${1:-}
if [[ -z $image || $image == *=* ]]; then
	image=${TMPDIR:-/tmp}/impasto-perf-4000x3000.png
	[[ -f $image ]] || magick -size 4000x3000 plasma:fractal -blur 0x2 "$image"
else
	shift
fi

dotnet build Impasto -v quiet -nologo >/dev/null
env IMPASTO_PERF_STROKE=1 "$@" timeout 120 dotnet build/bin/Impasto.dll "$image" 2>&1 | grep -F '[perf]'
