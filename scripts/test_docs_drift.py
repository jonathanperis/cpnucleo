"""Regression proof for the Pages-base and generated-link audit; no browser required."""
import json
import os
from pathlib import Path
from runpy import run_path
import tempfile
import unittest
from unittest.mock import patch

checker = run_path(str(Path(__file__).with_name("check-docs-drift.py")))
check_built_site = checker["check_built_site"]
check_astro_site = checker["check_astro_site"]
check_astro_output = checker["check_astro_output"]
main = checker["main"]


class GeneratedLinksTests(unittest.TestCase):
    def test_pages_base_relative_links_assets_and_fragments(self):
        # Fixtures are task-owned and stay inside the repository workspace.
        with tempfile.TemporaryDirectory(dir=Path(__file__).parent) as directory:
            root = Path(directory)
            article = root / "docs" / "article"
            article.mkdir(parents=True)
            (root / "asset.css").write_text("body {}")
            (root / "social-preview.png").write_bytes(b"png")
            (root / "index.html").write_text(
                '<meta property="og:image" content="https://example.test/social-preview.png">'
                '<meta name="twitter:image" content="https://example.test/social-preview.png">'
                '<a href="/docs/article/#section">Read</a>'
            )
            article_file = article / "index.html"
            valid = '<h1 id="section">Title</h1><a href="../../">Home</a><a href="/">Base</a><link href="../../asset.css"><a href="https://example.org/">External</a>'
            article_file.write_text(valid)
            # Root-served fixture; the production default carries the /cpnucleo/ base.
            root_site = "https://example.test/"
            check_built_site(root, root_site)
            for link, message in [
                ("../missing/", "missing local target"),
                ("#absent", "missing fragment"),
                ("../../missing.png", "missing local target"),
            ]:
                with self.subTest(link=link):
                    article_file.write_text(valid + f'<a href="{link}">Broken</a>')
                    with self.assertRaisesRegex(SystemExit, message):
                        check_built_site(root, root_site)
            # A site that still has a path prefix rejects links that leave it.
            prefixed = root / "prefixed.html"
            prefixed.write_text('<a href="/elsewhere/">Broken</a>')
            with self.assertRaisesRegex(SystemExit, "escapes the Pages base"):
                check_built_site(root, "https://example.test/cpnucleo/")

    def test_og_image_and_twitter_image_resolution(self):
        with tempfile.TemporaryDirectory(dir=Path(__file__).parent) as directory:
            root = Path(directory)
            (root / "social-preview.png").write_bytes(b"png")
            index = root / "index.html"
            base = "https://example.test/cpnucleo/"
            index.write_text(
                '<meta property="og:image" content="https://example.test/cpnucleo/social-preview.png">'
                '<meta name="twitter:image" content="https://example.test/cpnucleo/social-preview.png">'
            )
            check_built_site(root, base)

            cases = [
                (
                    '<meta property="og:image" content="https://example.test/cpnucleo/missing-preview.png">',
                    "missing local target",
                ),
                (
                    '<meta name="twitter:image" content="https://other.example/cpnucleo/social-preview.png">',
                    "social meta image must resolve to built site",
                ),
                (
                    '<meta property="og:image" content="https://example.test/outside/social-preview.png">',
                    "social meta image escapes the Pages base",
                ),
            ]
            for html, message in cases:
                with self.subTest(message=message):
                    index.write_text(html)
                    with self.assertRaisesRegex(SystemExit, message):
                        check_built_site(root, base)


def make_astro_site(root):
    (root / "src" / "pages" / "docs").mkdir(parents=True)
    (root / "public").mkdir()
    (root / "src" / "pages" / "index.astro").write_text("---\n---\n<html></html>")
    (root / "src" / "pages" / "docs" / "[...slug].astro").write_text("---\n---\n<html></html>")
    (root / "public" / "robots.txt").write_text("User-agent: *")
    (root / "package.json").write_text(json.dumps({"dependencies": {"astro": "^7"}}))
    (root / "astro.config.mjs").write_text("import sitemap from '@astrojs/sitemap';")


class AstroOnlyPagesTests(unittest.TestCase):
    def test_accepts_astro_pages_and_static_assets(self):
        with tempfile.TemporaryDirectory(dir=Path(__file__).parent) as directory:
            root = Path(directory)
            make_astro_site(root)
            self.assertEqual(check_astro_site(root, "fixture"), 2)

    def test_rejects_non_astro_pages_framework_dependencies_and_public_html(self):
        cases = [
            (lambda root: (root / "src" / "pages" / "about.md").write_text("# About"), "non-Astro page src/pages/about.md"),
            (lambda root: (root / "src" / "pages" / "feed.ts").write_text("export const GET = () => {}"), "non-Astro page src/pages/feed.ts"),
            (lambda root: (root / "src" / "pages" / "old.html").write_text("<html></html>"), "non-Astro page src/pages/old.html"),
            (lambda root: (root / "public" / "legacy.html").write_text("<html></html>"), "hand-written HTML page"),
            (lambda root: (root / "package.json").write_text(json.dumps({"devDependencies": {"react": "^19"}})), "client UI framework dependency"),
            (
                lambda root: (root / "package.json").write_text(json.dumps({"dependencies": {"ui": "npm:react@19.0.0"}})),
                "client UI framework dependency",
            ),
            (
                lambda root: (root / "package.json").write_text(json.dumps({"dependencies": {"ui": "npm:@astrojs/vue@5.0.0"}})),
                "client UI framework dependency",
            ),
            (lambda root: (root / "bun.lock").write_text('{"packages":{"react":["react@19.0.0"]}}'), "client UI framework installed transitively"),
            (lambda root: (root / "astro.config.mjs").write_text("import vue from '@astrojs/vue';"), "client UI framework integration"),
        ]
        for mutate, message in cases:
            with self.subTest(message=message), tempfile.TemporaryDirectory(dir=Path(__file__).parent) as directory:
                root = Path(directory)
                make_astro_site(root)
                mutate(root)
                with self.assertRaisesRegex(SystemExit, message):
                    check_astro_site(root, "fixture")

    def test_requires_astro_generated_build_output(self):
        with tempfile.TemporaryDirectory(dir=Path(__file__).parent) as directory:
            output = Path(directory)
            (output / "docs").mkdir()
            astro = '<html><head><meta name="generator" content="Astro v7.3.6"></head></html>'
            (output / "index.html").write_text(astro)
            (output / "docs" / "index.html").write_text(astro)
            self.assertEqual(check_astro_output(output, "fixture"), 2)
            (output / "docs" / "index.html").write_text("<html><head><title>Hand-written</title></head></html>")
            with self.assertRaisesRegex(SystemExit, "docs/index.html was not generated by an Astro page"):
                check_astro_output(output, "fixture")
            with self.assertRaisesRegex(SystemExit, "has no HTML pages"):
                check_astro_output(output / "missing", "fixture")

    def test_rejects_islands_foreign_scripts_and_inline_module_imports(self):
        with tempfile.TemporaryDirectory(dir=Path(__file__).parent) as directory:
            output = Path(directory)
            page = output / "index.html"
            head = '<meta name="generator" content="Astro v7.4.13">'

            # Anchored Astro asset paths pass
            page.write_text(f'<html><head>{head}<script type="module" src="/_astro/app.js"></script><script type="module" src="/cpnucleo/_astro/docs.js"></script></head></html>')
            self.assertEqual(check_astro_output(output, "WebClient"), 1)

            cases = [
                (f'<html><head>{head}</head><body><astro-island></astro-island></body></html>', "hydrates a client component island"),
                (f'<html><head>{head}<script src="https://evil.example/app.js"></script></head></html>', "loads scripts Astro did not bundle"),
                (f'<html><head>{head}<script src="https://evil.example/_astro/spoof.js"></script></head></html>', "loads scripts Astro did not bundle"),
                (f'<html><head>{head}<script src="/other/_astro/spoof.js"></script></head></html>', "loads scripts Astro did not bundle"),
                (f'<html><head>{head}<script type="module">import x from "https://evil.example/x.js";</script></head></html>', "inline module script imports"),
            ]
            for html, message in cases:
                with self.subTest(message=message):
                    page.write_text(html)
                    with self.assertRaisesRegex(SystemExit, message):
                        check_astro_output(output, "WebClient")

    def test_ga_allowlist_only_applies_to_docs_when_configured(self):
        with tempfile.TemporaryDirectory(dir=Path(__file__).parent) as directory:
            output = Path(directory)
            head = '<meta name="generator" content="Astro v7.4.13">'
            ga_tag = '<script async src="https://www.googletagmanager.com/gtag/js?id=G-TEST123456"></script>'
            (output / "index.html").write_text(f"<html><head>{head}{ga_tag}</head></html>")

            with patch.dict(os.environ, {"PUBLIC_GA_ID": "G-TEST123456"}):
                self.assertEqual(check_astro_output(output, "docs"), 1)
                with self.assertRaisesRegex(SystemExit, "loads scripts Astro did not bundle"):
                    check_astro_output(output, "WebClient")
                with self.assertRaisesRegex(SystemExit, "loads scripts Astro did not bundle"):
                    check_astro_output(output, "docs", public_ga_id="G-OTHER999")

            with patch.dict(os.environ, {"PUBLIC_GA_ID": ""}):
                with self.assertRaisesRegex(SystemExit, "loads scripts Astro did not bundle"):
                    check_astro_output(output, "docs")


class MainContractTests(unittest.TestCase):
    def test_main_passes_repository_source_contracts(self):
        main(built_site=False)


if __name__ == "__main__":
    unittest.main()
