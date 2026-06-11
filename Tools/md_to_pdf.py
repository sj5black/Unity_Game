"""Convert 게임소개.md to PDF with Korean font support (Chrome/Edge headless)."""
from __future__ import annotations

import subprocess
import sys
import tempfile
from pathlib import Path

import markdown

ROOT = Path(__file__).resolve().parents[1]
DEFAULT_MD = ROOT / "게임소개.md"
DEFAULT_PDF = ROOT / "게임소개.pdf"

BROWSER_CANDIDATES = [
    Path(r"C:\Program Files\Google\Chrome\Application\chrome.exe"),
    Path(r"C:\Program Files (x86)\Google\Chrome\Application\chrome.exe"),
    Path(r"C:\Program Files\Microsoft\Edge\Application\msedge.exe"),
    Path(r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"),
]

CSS = """
@page {
    size: A4;
    margin: 2cm 1.8cm;
}
* {
    box-sizing: border-box;
}
body {
    font-family: "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans KR", sans-serif;
    font-size: 10.5pt;
    line-height: 1.6;
    color: #1a1a1a;
    max-width: 100%;
}
h1 {
    font-size: 22pt;
    color: #1e3a5f;
    border-bottom: 2px solid #2a5ea8;
    padding-bottom: 0.3em;
    margin-top: 0;
    page-break-after: avoid;
}
h2 {
    font-size: 15pt;
    color: #2c5282;
    margin-top: 1.4em;
    border-bottom: 1px solid #c8d6e5;
    padding-bottom: 0.2em;
    page-break-after: avoid;
}
h3 {
    font-size: 12pt;
    color: #334155;
    margin-top: 1.1em;
    page-break-after: avoid;
}
h4 {
    font-size: 11pt;
    color: #475569;
}
p, li {
    margin: 0.35em 0;
}
ul, ol {
    padding-left: 1.4em;
}
code {
    font-family: Consolas, "Courier New", monospace;
    background: #f1f5f9;
    padding: 0.1em 0.35em;
    border-radius: 3px;
    font-size: 9pt;
}
pre {
    background: #f8fafc;
    border: 1px solid #e2e8f0;
    border-radius: 6px;
    padding: 0.8em 1em;
    overflow-x: auto;
    font-size: 8.5pt;
    line-height: 1.45;
    white-space: pre-wrap;
    word-break: break-all;
    page-break-inside: avoid;
}
pre code {
    background: none;
    padding: 0;
}
table {
    border-collapse: collapse;
    width: 100%;
    margin: 0.8em 0;
    font-size: 9.5pt;
    page-break-inside: avoid;
}
th, td {
    border: 1px solid #cbd5e1;
    padding: 0.45em 0.6em;
    text-align: left;
    vertical-align: top;
}
th {
    background: #e8f0f8;
    font-weight: bold;
}
tr:nth-child(even) td {
    background: #f8fafc;
}
hr {
    border: none;
    border-top: 1px solid #d1d9e0;
    margin: 1.2em 0;
}
blockquote {
    border-left: 3px solid #2a5ea8;
    margin: 0.8em 0;
    padding: 0.3em 0 0.3em 1em;
    color: #334155;
    background: #f8fafc;
}
strong {
    color: #0f172a;
}
"""


def find_browser() -> Path:
    for candidate in BROWSER_CANDIDATES:
        if candidate.exists():
            return candidate
    raise FileNotFoundError(
        "Chrome 또는 Edge를 찾을 수 없습니다. PDF 생성에 브라우저가 필요합니다."
    )


def build_html(md_path: Path) -> str:
    text = md_path.read_text(encoding="utf-8")
    body = markdown.markdown(
        text,
        extensions=["tables", "fenced_code", "nl2br", "sane_lists"],
    )
    return (
        "<!DOCTYPE html>\n"
        "<html lang='ko'>\n"
        "<head>\n"
        "  <meta charset='utf-8'/>\n"
        f"  <style>{CSS}</style>\n"
        "</head>\n"
        f"<body>{body}</body>\n"
        "</html>"
    )


def convert_with_browser(md_path: Path, pdf_path: Path) -> None:
    browser = find_browser()
    html = build_html(md_path)

    with tempfile.TemporaryDirectory() as tmp:
        html_path = Path(tmp) / "document.html"
        html_path.write_text(html, encoding="utf-8")
        html_uri = html_path.as_uri()

        cmd = [
            str(browser),
            "--headless=new",
            "--disable-gpu",
            "--no-first-run",
            "--no-default-browser-check",
            f"--print-to-pdf={pdf_path.resolve()}",
            "--no-pdf-header-footer",
            html_uri,
        ]

        result = subprocess.run(
            cmd,
            capture_output=True,
            text=True,
            encoding="utf-8",
            errors="replace",
            timeout=120,
        )

        if result.returncode != 0 or not pdf_path.exists():
            raise RuntimeError(
                "브라우저 PDF 변환 실패\n"
                f"exit={result.returncode}\n"
                f"stdout={result.stdout}\n"
                f"stderr={result.stderr}"
            )

    print(f"Wrote {pdf_path} ({pdf_path.stat().st_size / 1024:.1f} KB)")


def main() -> None:
    md_path = Path(sys.argv[1]) if len(sys.argv) > 1 else DEFAULT_MD
    pdf_path = Path(sys.argv[2]) if len(sys.argv) > 2 else DEFAULT_PDF
    if not md_path.exists():
        raise SystemExit(f"Markdown not found: {md_path}")
    convert_with_browser(md_path, pdf_path)


if __name__ == "__main__":
    main()
