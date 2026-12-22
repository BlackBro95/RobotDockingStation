(
set -e

cd ~/Projetos/RDS_GitHub

git switch develop
git pull --ff-only origin develop

python3 - <<'PY'
from pathlib import Path

p = Path("README.md")
text = p.read_text()

text = text.replace(
    "Oxygen Not Included — Version 1.0.0",
    "Oxygen Not Included — Version 1.0.1"
)

section = """## What's New in Version 1.0.1

- Improved fleet management performance and responsiveness.
- Automatic game pause when opening fleet management.
- Faster skill and cartridge management.
- Installed cartridge icons in the Flydo list.
- Cartridge-based sorting.
- Automatic camera following when locating Flydos.
- Improved memory lifecycle management.
- Reduced routine logging.
- Optional performance, memory and save-integrity diagnostics.

Existing gameplay mechanics, balance and save data format remain unchanged.

"""

if "## What's New in Version 1.0.1" not in text:
    text = text.replace(
        "## Requirements",
        section + "## Requirements"
    )

p.write_text(text)
PY

git add README.md
git commit -m "Update README for version 1.0.1"

git switch main
git pull --ff-only origin main
git merge --ff-only develop

git push --atomic origin main develop

git log -3 --oneline

)
