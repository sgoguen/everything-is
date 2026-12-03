# Editing the article

Edit [article.md](article.md) to change the title, photograph, prose, links, and code examples displayed above the interactive explorer.

- Use ordinary Markdown headings, paragraphs, links, images, lists, and tables.
- Use fenced code blocks with `fsharp` or `lean` as the language for syntax highlighting (`fs`, `f#`, and `lean4` also work). These display code; they do not execute it. Unrecognized languages display as plain code.
- Blockquotes (`>`) appear as shaded asides.
- Put `<!-- widget: bits -->` or `<!-- widget: union -->` on its own line to drop an interactive widget into the prose. Widgets live in `src/Widgets.fs`; add new names in its `render` function.
- Keep `<a id="iso"></a>` above the interface section so the navigation link continues to work.

With `npm run dev` running from `web`, saving the Markdown updates the local page through Vite. No F# edits are needed for article changes.

`npm run build` bundles the Markdown and its HTML renderer into `dist`, alongside the compiled F# explorer. The existing GitHub Pages deployment remains unchanged. There is no runtime Markdown fetch or backend. Remote images still load from their original URLs.

The renderer accepts HTML from this repository-owned article (including its anchor). It is intended for trusted author content, not user-submitted Markdown.

The interactive explorer and its explanatory labels remain in `src/App.fs` and `src/Iso.fs`; its diagrams remain in `src/Visuals.fs`.
