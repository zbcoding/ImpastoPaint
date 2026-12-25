#!/usr/bin/env bash
# Looks for thin lines and other leftovers that painting leaves on the canvas at fractional display
# scales. Paints in the real app with a simulated pointer, capturing the screen all the while, then
# forces a full repaint and reports every line that matches neither the picture before the stroke
# nor the one after it.
#
# Everything runs offscreen in two nested KWin sessions with throwaway settings, so the desktop and
# the user's own Impasto settings are untouched. Two, because a compositor's own screenshot redraws
# the whole scene and so hides leftovers: the outer one captures what the inner one really put out.
#
# Whether a stroke leaves a line depends on where the repaints happen to fall, so one clean run
# proves little: try several SEEDs, ZOOMs and SCALEs. For the drawing code alone, the
# CanvasRepaintTest unit test is faster and repeatable.
#
# Usage: scripts/canvas-repaint/run.sh [VAR=VALUE ...]
#   SCALE=1.5          display scale
#   ZOOM=1             canvas zoom; 0 fits the image to the window
#   SCROLL=300         scroll position, in canvas view pixels, on both axes
#   TOOL=EraserTool    tool type name
#   ROUNDS=3           strokes to paint
#   SEED=1             picks different strokes
#   IMAGE=file.png     image to open instead of the generated one
#   OUT=dir            keep the captures here instead of deleting them when nothing is found
#   Anything else is passed to the app, e.g. GSK_RENDERER=vulkan.
# Exits with 0 when clean, 1 when it found lines, 2 when the capture itself failed.
#
# Needs KWin 6, kscreen-doctor, dbus-run-session, gcc, wayland-scanner, libwayland-client, and
# Python with PyGObject, NumPy and Pillow. Fetches KWin's fake-input protocol if it isn't installed.
set -eu

here=$(cd "$(dirname "$0")" && pwd)

case ${1:-} in
--outer) # inside the outer session: start the inner one as a window filling the outer screen
	kscreen-doctor "output.1.scale.$SCALE" > "$OUT/kscreen.log" 2>&1 # the inner session follows this
	sleep 1
	export CAPTURE_BUS=$DBUS_SESSION_BUS_ADDRESS XDG_CONFIG_HOME=$WORK/inner-config
	exec env -u DBUS_SESSION_BUS_ADDRESS dbus-run-session -- kwin_wayland --no-lockscreen \
		--width "$LOGICAL_WIDTH" --height "$LOGICAL_HEIGHT" --socket "repaint-inner-$$" \
		--exit-with-session "$here/run.sh --inner" > "$OUT/kwin-inner.log" 2>&1
	;;
--inner) # inside the inner session: run the app and the strokes
	export XDG_CONFIG_HOME=$WORK/app-config
	python3 "$here/probe.py" paint > "$OUT/paint.log" 2>&1 &
	# A machine with only a newer .NET runtime than the app targets can still run it.
	DOTNET_ROLL_FORWARD=${DOTNET_ROLL_FORWARD:-Major} \
		dotnet "$here/../../build/bin/Impasto.dll" "$IMAGE" > "$OUT/app.log" 2>&1
	exit
	;;
esac

SCALE=1.5 ZOOM=1 SCROLL=300 TOOL=EraserTool ROUNDS=3 SEED=1 IMAGE= OUT=
for setting in "$@"; do
	[[ $setting == *=* ]] || { sed -n '2,/^set -eu/{/^#/s/^# \{0,1\}//p}' "$0"; exit 2; }
	export "${setting?}"
done

keep_captures=${OUT:+yes}
WORK=$(mktemp -d)
trap 'rm -rf "$WORK"' EXIT
OUT=${OUT:-$(mktemp -d)}
mkdir -p "$OUT" "$WORK"/{inner-config,outer-config,app-config/Impasto,data,cache,state}
rm -f "$OUT"/{ready,quit,full-repaint,*.png}
OUT=$(cd "$OUT" && pwd)

protocol=/usr/share/plasma-wayland-protocols/fake-input.xml
if [[ ! -f $protocol ]]; then
	protocol=$WORK/fake-input.xml
	curl -fsSL -o "$protocol" https://invent.kde.org/libraries/plasma-wayland-protocols/-/raw/master/src/protocols/fake-input.xml
fi
wayland-scanner client-header "$protocol" "$WORK/fake-input.h"
wayland-scanner private-code "$protocol" "$WORK/fake-input.c"
gcc -O1 -I"$WORK" "$here/pointer.c" "$WORK/fake-input.c" -o "$WORK/pointer" -lwayland-client -lm

dotnet build "$here/../../Impasto" -v quiet -nologo > "$OUT/build.log" || { cat "$OUT/build.log"; exit 2; }
if [[ -z $IMAGE ]]; then
	IMAGE=$WORK/image.png
	python3 "$here/probe.py" image "$IMAGE"
fi
IMAGE=$(realpath "$IMAGE")

# Wide strokes, so they cross several of the canvas's texture tiles and uncover the checkerboard.
cat > "$WORK/app-config/Impasto/settings.xml" <<-XML
	<settings>
	  <setting name="erasertool-brush-width" type="System.Int32">60</setting>
	  <setting name="paintbrushtool-brush-width" type="System.Int32">30</setting>
	</settings>
XML
# Every window sits borderless in the corner, so captured pixels line up with window coordinates.
for config in inner outer; do
	cat > "$WORK/$config-config/kwinrulesrc" <<-RULES
		[General]
		count=1
		rules=1
		[1]
		Description=corner
		noborder=true
		noborderrule=2
		position=0,0
		positionrule=2
	RULES
done

LOGICAL_WIDTH=1920 LOGICAL_HEIGHT=1080
export WORK OUT SCALE IMAGE ROUNDS SEED LOGICAL_WIDTH LOGICAL_HEIGHT
export IMPASTO_REPAINT_PROBE=$OUT IMPASTO_REPAINT_TOOL=$TOOL IMPASTO_REPAINT_ZOOM=$ZOOM IMPASTO_REPAINT_SCROLL=$SCROLL
export XDG_CONFIG_HOME=$WORK/outer-config XDG_DATA_HOME=$WORK/data XDG_CACHE_HOME=$WORK/cache XDG_STATE_HOME=$WORK/state
export KWIN_SCREENSHOT_NO_PERMISSION_CHECKS=1 KWIN_WAYLAND_NO_PERMISSION_CHECKS=1 GTK_A11Y=none
size() { python3 -c "import math, sys; print(math.ceil(float(sys.argv[1]) * float(sys.argv[2])))" "$1" "$SCALE"; }

env -u DISPLAY -u WAYLAND_DISPLAY timeout $((60 + 30 * ROUNDS)) dbus-run-session -- \
	kwin_wayland --virtual --no-lockscreen --width "$(size $LOGICAL_WIDTH)" --height "$(size $LOGICAL_HEIGHT)" \
	--socket "repaint-outer-$$" --exit-with-session "$here/run.sh --outer" > "$OUT/kwin-outer.log" 2>&1 || true

status=0
python3 "$here/probe.py" compare || status=$?
if [[ $status == 0 && -z $keep_captures ]]; then
	rm -rf "$OUT"
else
	echo "Captures and logs: $OUT"
fi
exit $status
