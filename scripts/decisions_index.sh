#!/usr/bin/env sh
# Regenerate the decisions INDEX from the ledger headings.
# Run after you append a decision: sh scripts/decisions_index.sh
# Heading format in the ledger: "## D-<nnn> - <title>"
set -e
cd "$(dirname "$0")/.."
ledger=.claude/decisions/ledger.md
index=.claude/decisions/INDEX.md
{
  echo "# Decisions index (generated)"
  echo
  echo "One line per decision: line number in the ledger and title. Read only the lines you need: \`sed -n '<line>,+40p' $ledger\`. Regenerate with \`sh scripts/decisions_index.sh\`."
  echo
  grep -n '^## D-' "$ledger" | sed -E 's/^([0-9]+):## (D-[0-9]+) (—|-) (.*)$/- \2 (L\1): \4/'
} > "$index"
