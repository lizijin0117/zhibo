#!/usr/bin/env bash
# Publish both WPF apps for Windows and open them under Wine virtual desktops.
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT"

export WINEPREFIX="${WINEPREFIX:-$HOME/.wine-mpt}"
export WINEARCH="${WINEARCH:-win64}"
export WINEDEBUG="${WINEDEBUG:--all}"
export DISPLAY="${DISPLAY:-:1}"

if ! command -v dotnet >/dev/null 2>&1; then
  echo "dotnet SDK is not installed" >&2
  exit 1
fi
if ! command -v wine >/dev/null 2>&1; then
  echo "wine is not installed" >&2
  exit 1
fi

if [ ! -f "$WINEPREFIX/system.reg" ]; then
  wineboot --init
fi

dotnet publish MessagePopupTool.sln -c Debug -r win-x64 --self-contained true

SENDER="$ROOT/MessageSender/bin/Debug/net10.0-windows/win-x64/publish/MessageSender.exe"
RECEIVER="$ROOT/MessageReceiver/bin/Debug/net10.0-windows/win-x64/publish/MessageReceiver.exe"

wine explorer /desktop=mpt-receiver,940x1000 "$RECEIVER" >/tmp/mpt-receiver.log 2>&1 &
wine explorer /desktop=mpt-sender,940x1000 "$SENDER" >/tmp/mpt-sender.log 2>&1 &

sleep 3
if command -v wmctrl >/dev/null 2>&1 && command -v xwininfo >/dev/null 2>&1; then
  recv_desk="$(xwininfo -root -tree | awk '/"mpt-receiver - Wine desktop"/{print $1; exit}')"
  send_desk="$(xwininfo -root -tree | awk '/"mpt-sender - Wine desktop"/{print $1; exit}')"
  recv_app="$(xwininfo -root -tree | awk '/"消息接收端"/{print $1; exit}')"
  send_app="$(xwininfo -root -tree | awk '/"消息发射端"/{print $1; exit}')"
  if [ -n "${recv_desk:-}" ]; then
    wmctrl -i -r "$recv_desk" -b remove,fullscreen,maximized_vert,maximized_horz || true
    wmctrl -i -r "$recv_desk" -e 0,0,36,950,1040 || true
  fi
  if [ -n "${send_desk:-}" ]; then
    wmctrl -i -r "$send_desk" -b remove,fullscreen,maximized_vert,maximized_horz || true
    wmctrl -i -r "$send_desk" -e 0,960,36,950,1040 || true
  fi
  if [ -n "${recv_app:-}" ] && command -v xdotool >/dev/null 2>&1; then
    xdotool windowmove "$recv_app" 30 40 || true
  fi
  if [ -n "${send_app:-}" ] && command -v xdotool >/dev/null 2>&1; then
    xdotool windowmove "$send_app" 30 40 || true
  fi
fi

echo "Receiver log: /tmp/mpt-receiver.log"
echo "Sender log: /tmp/mpt-sender.log"
