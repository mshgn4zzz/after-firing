#!/usr/bin/env bash
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
editor="${UNITY_EDITOR:-$HOME/Unity/Hub/Editor/6000.6.9f1/Editor/Unity}"
output="${1:-$root/TestResults/Workshop}"
mkdir -p "$output"
output="$(cd "$output" && pwd)"

export PATH="$PATH:${XDG_CACHE_HOME:-$HOME/.cache}/after-firing/x11/bin"

for binary in xvfb-run Xvfb xauth "$editor"; do
    command -v "$binary" >/dev/null || { echo "Missing executable: $binary" >&2; exit 1; }
done

unset WAYLAND_DISPLAY WAYLAND_SOCKET DISPLAY
export XDG_SESSION_TYPE=x11 GDK_BACKEND=x11 SDL_VIDEODRIVER=x11 QT_QPA_PLATFORM=xcb
export LP_NUM_THREADS="${LP_NUM_THREADS:-4}"

audio=(-noaudio)
isolation=()
if [[ "${AF_CHECK_PCM:-}" == 1 ]]; then
    command -v bwrap >/dev/null || { echo "Offline sound capture requires bubblewrap." >&2; exit 1; }
    export AF_SOUND_ONLY=1
    export PIPEWIRE_RUNTIME_DIR="$output/audio"
    mkdir -p -m 700 "$PIPEWIRE_RUNTIME_DIR"
    export PULSE_SERVER="unix:$PIPEWIRE_RUNTIME_DIR/silent"
    export ALSA_CONFIG_PATH="$PIPEWIRE_RUNTIME_DIR/null.conf"
    export SDL_AUDIODRIVER=dummy
    printf '%s\n' 'pcm.!default { type null }' 'pcm.null { type null }' > "$ALSA_CONFIG_PATH"
    isolation=(bwrap --dev-bind / / --tmpfs /dev/snd --die-with-parent)
    audio=()
fi

target=()
if [[ -n "${AF_TARGET:-}" ]]; then
    target=(-buildTarget "$AF_TARGET")
fi

exec "${isolation[@]}" xvfb-run -a -s '-screen 0 1600x2400x24 -nolisten tcp -noreset' \
    "$editor" -batchmode -nocrashreport "${audio[@]}" -force-vulkan -job-worker-count 4 \
    "${target[@]}" \
    -projectPath "$root" -screen-width 720 -screen-height 1280 \
    -executeMethod AfterFiring.Editor.QA.AfterFiringSmoke.Run \
    -afterFiringMobileProfile -afterFiringCaptures "$output" -logFile "$output/Workshop.log"
