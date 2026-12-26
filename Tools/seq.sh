#!/bin/bash
# usage: Tools/seq.sh "ui" "ui@1440::2560x1440" "tour:300:-tf_from 1 -tf_to 3" ...
# Runs tests strictly ONE AFTER THE OTHER (never side by side: seven game windows once nearly crashed the owner's PC), without
# a window, and waits before each one until the PC has room (memory free, processor not busy).
# test = mode[@tag][:timeout[:more arguments]][:WxH]   results: Tools/out/t_<mode><tag>/ (log.txt, run.log, shots), summary: Tools/out/seq.txt
source "$(dirname "$0")/env.sh"; T="$TOOLS_DIR/out"; : > "$T/seq.txt"
calm() {
  for i in $(seq 1 60); do
    if playing; then cpu="somebody is playing, ?"; sleep 20; continue; fi
    # a test of another copy of the project (they have no window): one at a time counts for all of them
    if [ "$(powershell -NoProfile -Command '@(Get-CimInstance Win32_Process | Where-Object { $_.Name -eq "TankFlippers.exe" -and $_.CommandLine -match "-batchmode" }).Count' | tr -d '\r')" != 0 ]; then
      cpu="another test is running, ?"; sleep 10; continue
    fi
    read -r cpu ram <<< "$(powershell -NoProfile -Command '$c=(Get-CimInstance Win32_Processor | Measure-Object LoadPercentage -Average).Average; $r=[int]((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB); "$([int]$c) $r"' | tr -d '\r')"
    [ "${cpu:-0}" -lt 75 ] && [ "${ram:-99}" -ge 8 ] && { echo "$cpu% CPU, $ram GB free"; return; }
    sleep 10
  done; echo "still busy: $cpu% CPU, $ram GB free"; return 1
}
for a in "$@"; do
  wh=""; if [[ "$a" =~ :([0-9]+x[0-9]+)$ ]]; then wh=${BASH_REMATCH[1]}; a=${a%:$wh}; fi
  IFS=: read -r mt t x <<< "$a"; m=${mt%%@*}; g=${mt#$m}; g=${g#@}; d="$T/t_$m$g"
  c=$(calm) || { echo "== $m$g SKIPPED ($c)" >> "$T/seq.txt"; continue; }
  rm -rf "$d"; mkdir -p "$d"; s=$(date +%s)
  TF_W=${wh%x*} TF_H=${wh#*x} TF_OUT="$d" TF_LINES=${TF_LINES:-600} TF_TIMEOUT=${t:-240} "$TOOLS_DIR/run.sh" -tf_test $m $x > "$d/log.txt" 2>&1
  { echo "== $m$g ($(( $(date +%s)-s )) s; before: $c)"; grep -v "\.png$" "$d/log.txt" | grep -E "OK|FAIL|DIFF|Exception|rror|EXIT|doubtful|MATCH" | cut -c1-200 | awk '{ l[NR] = $0 } END { for (i = 1; i <= NR; i++) if (i > NR - 14 || l[i] ~ /FAIL|DIFF|xception|EXIT/) print l[i] }'; } >> "$T/seq.txt"
done; echo DONE >> "$T/seq.txt"
