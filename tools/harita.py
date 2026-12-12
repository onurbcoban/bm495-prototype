"""Fill the generated section of docs/harita.md and build docs/harita.html.

Usage: python tools/harita.py [--check]
"""
import html
import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
ASSETS = ROOT / "unity" / "CreatureEvo" / "Assets"
MAP = ROOT / "docs" / "harita.md"
PAGE = ROOT / "docs" / "harita.html"
BEGIN, END = "<!-- auto:begin -->", "<!-- auto:end -->"

NAMESPACE = re.compile(r"^\s*namespace\s+([\w.]+)", re.M)
PUBLIC_TYPE = re.compile(
    r"^\s*public\s+(?:(?:static|sealed|abstract|readonly|partial)\s+)*"
    r"(?:class|struct|enum|interface)\s+(\w+)", re.M)


def read(path):
    return path.read_text(encoding="utf-8-sig")


def scan():
    """Return [(assembly, references, {namespace: [type]})], in path order."""
    assemblies = []
    for asmdef in sorted((ASSETS / "Scripts").glob("*/*.asmdef")):
        data = json.loads(read(asmdef))
        namespaces = {}
        for source in sorted(asmdef.parent.rglob("*.cs")):
            code = read(source)
            found = NAMESPACE.search(code)
            names = PUBLIC_TYPE.findall(code)
            if names:
                namespaces.setdefault(found[1] if found else "(global)", []).extend(names)
        assemblies.append((data["name"], data.get("references", []), namespaces))
    return assemblies


def node_id(name):
    return "n_" + re.sub(r"\W", "_", name)


def generate(assemblies):
    lines = ["```mermaid", "flowchart LR"]
    for name, _, namespaces in assemblies:
        lines.append(f'    subgraph {node_id(name)}["{name}"]')
        for namespace, types in sorted(namespaces.items()):
            label = "<br/>".join([f"<b>{namespace}</b>", *types])
            lines.append(f'        {node_id(name + namespace)}["{label}"]')
        if not namespaces:
            lines.append(f'        {node_id(name)}_empty["henüz tip yok"]')
        lines.append("    end")

    own = {name for name, _, _ in assemblies}
    for name, references, _ in assemblies:
        lines += [f"    {node_id(name)} --> {node_id(ref)}" for ref in references if ref in own]
    lines += ["```", "", "| Assembly | Public tip |", "|---|---|"]
    lines += [f"| {name} | {sum(map(len, ns.values()))} |" for name, _, ns in assemblies]

    lines += ["", "| Test assembly | Test dosyası |", "|---|---|"]
    for asmdef in sorted((ASSETS / "Tests").glob("*/*.asmdef")):
        count = len(list(asmdef.parent.rglob("*.cs")))
        lines.append(f"| {json.loads(read(asmdef))['name']} | {count} |")
    return "\n".join(lines)


def replace_section(text, body):
    head, begin, rest = text.partition(BEGIN)
    _, end, tail = rest.partition(END)
    if not begin or not end:
        sys.exit(f"{MAP}: markers {BEGIN} / {END} not found")
    return f"{head}{BEGIN}\n{body}\n{END}{tail}"


STYLE = """
body{font-family:sans-serif;line-height:1.55;margin:2rem auto;max-width:1600px;padding:0 1rem;background:#fff;color:#1a1a1a}
section{display:grid;grid-template-columns:minmax(16rem,26rem) minmax(0,1fr);gap:2rem;align-items:start;border-top:1px solid #ddd;padding:1.5rem 0}
h1,h2,section>h3{grid-column:1/-1;margin:0}
.note{background:#f4f6fb;border-radius:8px;padding:0 1.1rem}
.body{overflow-x:auto}
table{border-collapse:collapse}
td,th{border:1px solid #ccc;padding:.35rem .6rem;text-align:left;vertical-align:top}
pre.mermaid{margin:0 0 1rem;text-align:center}
@media(max-width:900px){section{grid-template-columns:1fr}}
"""

SCRIPT = """
import { marked } from "https://cdn.jsdelivr.net/npm/marked@15/lib/marked.esm.js";
import mermaid from "https://cdn.jsdelivr.net/npm/mermaid@11/dist/mermaid.esm.min.mjs";
for (const el of document.querySelectorAll(".md")) el.innerHTML = marked.parse(el.textContent);
for (const code of document.querySelectorAll("code.language-mermaid")) {
  const pre = document.createElement("pre");
  pre.className = "mermaid";
  pre.textContent = code.textContent;
  code.parentElement.replaceWith(pre);
}
// Timestamp ids can repeat, which draws one diagram into another.
mermaid.initialize({ startOnLoad: false, deterministicIds: true });
await mermaid.run();
"""


def block(css, markdown):
    return f'<div class="md {css}">{html.escape(markdown)}</div>'


def page(markdown):
    """Put each section's quoted note beside the rest of that section."""
    sections = []
    for chunk in re.split(r"^(?=## )", markdown, flags=re.M):
        title, _, rest = chunk.partition("\n")
        note, body = [], []
        for line in rest.split("\n"):
            if line.startswith(">"):
                note.append(line[1:].removeprefix(" "))
            else:
                body.append(line)
        tag = "h1" if title.startswith("# ") else "h2"
        sections.append("\n".join([
            "<section>",
            f"<{tag}>{html.escape(title.lstrip('# '))}</{tag}>",
            block("note", "\n".join(note)),
            block("body", "\n".join(body)),
            "</section>",
        ]))
    return "\n".join([
        "<!doctype html>",
        '<html lang="tr"><head><meta charset="utf-8"><title>Proje haritası</title>',
        f"<style>{STYLE}</style></head><body>",
        *sections,
        f'<script type="module">{SCRIPT}</script></body></html>',
        "",
    ])


def main():
    assemblies = scan()
    # Guards against a broken pattern silently producing an empty map.
    assert any("Rng" in types for _, _, ns in assemblies for types in ns.values()), "Rng not found"

    current = read(MAP)
    updated = replace_section(current, generate(assemblies))
    if "--check" in sys.argv[1:]:
        if updated != current:
            sys.exit("docs/harita.md is stale, run: python tools/harita.py")
        return

    MAP.write_text(updated, encoding="utf-8", newline="\n")
    PAGE.write_text(page(updated), encoding="utf-8", newline="\n")
    print(f"wrote {MAP.relative_to(ROOT)} and {PAGE.relative_to(ROOT)}")


if __name__ == "__main__":
    main()
