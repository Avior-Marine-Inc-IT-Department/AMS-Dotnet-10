#!/usr/bin/env bash
set -euo pipefail
REPO="${1:?Usage: scripts/create-labels.sh ORG/REPO}"
gh label create "bug"           --repo "$REPO" --color d73a4a --force
gh label create "feature"       --repo "$REPO" --color 0e8a16 --force
gh label create "chore"         --repo "$REPO" --color c5def5 --force
gh label create "priority:high" --repo "$REPO" --color b60205 --force
gh label create "priority:low"  --repo "$REPO" --color fbca04 --force
gh label create "blocked"       --repo "$REPO" --color 000000 --force
gh label create "needs-review"  --repo "$REPO" --color 1d76db --force
