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


def page(markdown):
    sections = []
    heading = ""
    for match in re.finditer(r"^## (.+?)$|^```mermaid\n(.*?)^```", markdown, re.M | re.S):
        if match[1]:
            heading = match[1]
        else:
            sections.append(f"<h2>{html.escape(heading)}</h2>\n"
                            f'<pre class="mermaid">\n{html.escape(match[2])}</pre>')
    return "\n".join([
        "<!doctype html>",
        '<html lang="tr"><head><meta charset="utf-8"><title>Proje haritası</title>',
        "<style>body{font-family:sans-serif;margin:2rem;background:#fff;color:#111}</style></head><body>",
        "<h1>Proje haritası</h1>",
        "<p>Kaynak: harita.md. Diyagramlar mermaid.js ile çizilir, internet gerekir.</p>",
        *sections,
        '<script type="module">',
        'import mermaid from "https://cdn.jsdelivr.net/npm/mermaid@11/dist/mermaid.esm.min.mjs";',
        # Timestamp ids can repeat, which draws one diagram into another.
        "mermaid.initialize({ startOnLoad: true, deterministicIds: true });",
        "</script></body></html>",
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
