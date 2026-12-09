#!/bin/zsh
# Captures the store / video screenshots (TestCategory=Store), one device at a time.
#
# Usage:
#   ./capture-store.sh                           # pick from a numbered list of simulators and emulators
#   ./capture-store.sh --device "iPhone 17 Pro Max" --device "iPad Pro 13-inch (M5)" --avd Medium_Phone_API_36.1
#   ./capture-store.sh --no-build                # skip the iOS build for the first iOS device too
#
# At the prompt enter one number, several ("1,3,5") or "all". Targets run strictly in sequence.
# Output lands where make_store_images.py reads it: Resources/Images/Screenshots/Captures/<folder>.
# Folder: iPhone -> ios-iphone-6.9, iPad -> ios-ipad-13, Android phone -> android-phone,
#         AVD name containing "tablet" -> android-tablet-10.

SCRIPT_DIR="${0:A:h}"
cd "$SCRIPT_DIR" || exit 1
CAPS="$SCRIPT_DIR/../../../Resources/Images/Screenshots/Captures"
EMU="$HOME/Library/Android/sdk/emulator/emulator"

TARGETS=()   # "ios|<device name>" or "android|<avd name>"
NOBUILD=0
while [ $# -gt 0 ]; do
  case "$1" in
    --device)   TARGETS+=("ios|$2"); shift ;;
    --avd)      TARGETS+=("android|$2"); shift ;;
    --no-build) NOBUILD=1 ;;
    -h|--help)  sed -n '2,12p' "$0"; exit 0 ;;
    *) echo "Unknown option: $1" >&2; exit 1 ;;
  esac
  shift
done

if [ ${#TARGETS} -eq 0 ]; then
  # Newest runtime wins for duplicate names, as in run-uitests.sh.
  IOS=("${(@f)$(xcrun simctl list devices available | awk '
    /^-- iOS / { split($3, v, "."); cur = v[1]*1000+v[2]; next } /^-- / { cur = -1; next }
    cur >= 0 && /(iPhone|iPad)/ { n = $0; sub(/^ +/, "", n); sub(/ \([0-9A-F-]{36}\).*/, "", n)
      if (!(n in best) || cur >= best[n]) best[n] = cur }
    END { for (n in best) print n }' | sort)}")
  IOS=(${IOS:#})
  AVDS=("${(@f)$([ -x "$EMU" ] && "$EMU" -list-avds 2>/dev/null)}")
  AVDS=(${AVDS:#})

  ALL=()
  for d in $IOS;  do ALL+=("ios|$d"); done
  for a in $AVDS; do ALL+=("android|$a"); done
  [ ${#ALL} -eq 0 ] && { echo "No simulators or emulators found"; exit 1; }

  echo "Capture store screenshots on which device(s)?"
  for i in {1..${#ALL}}; do
    printf "  %d. %s (%s)\n" $i "${ALL[$i]#*|}" "${ALL[$i]%%|*}"
  done
  printf "Choose [e.g. 1 or 1,3 or all]: "
  read -r CHOICE
  if [ "$CHOICE" = "all" ]; then
    TARGETS=("${ALL[@]}")
  else
    for n in ${(s:,:)CHOICE}; do
      { [[ "$n" =~ '^[0-9]+$' ]] && [ "$n" -ge 1 ] && [ "$n" -le ${#ALL} ]; } || { echo "Invalid choice: $n"; exit 1; }
      TARGETS+=("${ALL[$n]}")
    done
  fi
fi

folder_for() {  # $1 = platform, $2 = name
  local lower="${2:l}"
  if [ "$1" = ios ]; then
    [[ "$lower" == *ipad* ]] && echo "ios-ipad-13" || echo "ios-iphone-6.9"
  else
    [[ "$lower" == *tablet* ]] && echo "android-tablet-10" || echo "android-phone"
  fi
}

BUILT=$NOBUILD
FAILED=()
for t in $TARGETS; do
  platform="${t%%|*}"; name="${t#*|}"
  out="$CAPS/$(folder_for $platform $name)"
  mkdir -p "$out"
  echo ""
  echo "==> [$platform] $name  ->  $out"

  args=(--filter "TestCategory=Store")
  if [ "$platform" = ios ]; then
    args=(--ios --device "$name" "${args[@]}")
    [ "$BUILT" = 1 ] && args+=(--no-build)
    BUILT=1   # the first iOS device builds; the rest reuse it
  else
    args=(--android --avd "$name" "${args[@]}")
  fi

  UITEST_ARTIFACTS="$out" ./run-uitests.sh "${args[@]}" || FAILED+=("$name")
  [ -f "$out/store-report.txt" ] && grep -E "captured [0-9]+, missed [0-9]+" "$out/store-report.txt"
done

echo ""
[ ${#FAILED} -eq 0 ] && echo "Done. All targets finished." || echo "Done. Failed runs: ${FAILED[*]}"
