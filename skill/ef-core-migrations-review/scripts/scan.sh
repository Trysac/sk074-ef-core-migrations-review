#!/bin/sh
# Lite EF Core review: SK074-R01, SK074-R04, SK074-R06. Static, offline.
# Usage: scan.sh PATH. Prints file:line: RULE message. Exit 0 none, 1 findings, 2 usage.
if [ "$#" -ne 1 ] || [ ! -e "$1" ]; then
  echo "usage: scan.sh PATH" >&2
  exit 2
fi
out=$(find "$1" -type f -name '*.cs' ! -path '*/bin/*' ! -path '*/obj/*' -exec awk '
function flush(    i) {
  if (ismig && hasup) {
    if (!hasdown) print name ":" upline ": SK074-R06 Migration has no Down method"
    else if (!downbody) print name ":" downline ": SK074-R06 Down method is empty"
    if (!backup) for (i = 1; i <= nd; i++) print name ":" dl[i] ": SK074-R01 Up drops a table or column with no backup step"
  }
}
FNR == 1 { if (NR > 1) flush(); name = FILENAME; state = ""; depth = 0; started = 0; hasup = 0; hasdown = 0; ismig = 0; downbody = 0; backup = 0; nd = 0; upline = 0; downline = 0 }
/^[[:space:]]*\/\// { next }
/[.](ToList|ToArray|AsEnumerable|ToListAsync)[(][)][)]?[[:space:]]*[.]Where[[:space:]]*[(]/ { print FILENAME ":" FNR ": SK074-R04 ToList before Where evaluates the filter on the client" }
/MigrationBuilder/ { ismig = 1 }
{
  if ($0 ~ /void[[:space:]]+Up[[:space:]]*[(]/) { hasup = 1; upline = FNR; state = "up"; depth = 0; started = 0 }
  else if ($0 ~ /void[[:space:]]+Down[[:space:]]*[(]/) { hasdown = 1; downline = FNR; state = "down"; depth = 0; started = 0 }
  else if (state == "up" && started) {
    if ($0 ~ /[.]Drop(Table|Column)[[:space:]]*[(]/) { nd++; dl[nd] = FNR }
    if (tolower($0) ~ /backup|archive/) backup = 1
  }
  else if (state == "down" && started && $0 ~ /[^[:space:]{}]/) downbody = 1
  if (state != "") {
    tmp = $0; o = gsub(/\{/, "{", tmp)
    tmp = $0; c = gsub(/\}/, "}", tmp)
    if (o > 0) started = 1
    depth += o - c
    if (started && depth <= 0) state = ""
  }
}
END { flush() }
' {} + | sort -t: -k1,1 -k2,2n)
if [ -n "$out" ]; then
  printf '%s\n' "$out"
  exit 1
fi
exit 0
