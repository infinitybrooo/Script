"""Build the offline review artifact, without a server or external packages."""
import argparse
import base64
from pathlib import Path

parser = argparse.ArgumentParser()
parser.add_argument("output", type=Path, help="Destination HTML path")
args = parser.parse_args()
source = Path(__file__).resolve().parent
html = (source / "index.html").read_text(encoding="utf-8")
css = (source / "prototype.css").read_text(encoding="utf-8")
js = (source / "prototype.js").read_text(encoding="utf-8")
logo = base64.b64encode((source / "assets/infinity-mark.png").read_bytes()).decode("ascii")
html = html.replace('<link rel="stylesheet" href="prototype.css">', "<style>" + css + "</style>")
html = html.replace('src="assets/infinity-mark.png"', 'src="data:image/png;base64,' + logo + '"')
html = html.replace('<script src="prototype.js"></script>', "<script>" + js + "</script>")
args.output.parent.mkdir(parents=True, exist_ok=True)
args.output.write_text(html, encoding="utf-8")
print(str(args.output))
