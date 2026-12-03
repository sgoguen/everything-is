import { Marked } from 'marked'
import Prism from 'prismjs/components/prism-core.js'
import 'prismjs/components/prism-clike.js' // prism-fsharp extends clike
import 'prismjs/components/prism-fsharp.js'

// Render highlighted HTML before React mounts it; never rewrite React's DOM.
Prism.manual = true

// A small lexical grammar for the Lean declarations and proofs in this article.
Prism.languages.lean = {
  comment: [
    { pattern: /\/-[\s\S]*?-\//, greedy: true },
    { pattern: /--.*/, greedy: true },
  ],
  string: { pattern: /"(?:\\.|[^"\\])*"/, greedy: true },
  keyword: /\b(?:structure|where|def|theorem|lemma|example|abbrev|inductive|class|instance|namespace|end|open|import|variable|universe|fun|let|in|if|then|else|match|with|by|cases|rfl|simp|exact|apply|intro|constructor|have|show|from|forall|exists|sorry)\b/,
  'class-name': /\b(?:Type|Sort|Prop|Nat|Int|Bool|String|Unit|Sum|List|Option|ISO)\b/,
  boolean: /\b(?:true|false)\b/,
  number: /\b\d+(?:\.\d+)?\b/,
  operator: /:=|=>|->|[∀∃→↔λ⟨⟩=+*\/<|>-]/,
  punctuation: /[()[\]{},:;.]/,
}

const aliases = { fs: 'fsharp', 'f#': 'fsharp', lean4: 'lean' }
const escapeHtml = text => text.replace(/[&<>"']/g, char => ({
  '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;',
})[char])

function highlight(text, language) {
  const grammar = Prism.languages[language]
  return grammar ? Prism.highlight(text, grammar, language) : escapeHtml(text)
}

const markdown = new Marked({
  renderer: {
    code({ text, lang }) {
      const name = (lang || '').trim().split(/\s+/)[0].toLowerCase()
      const language = aliases[name] || name
      return `<pre><code class="language-${escapeHtml(language || 'text')}">${highlight(text, language)}</code></pre>\n`
    },
  },
})

export const renderMarkdown = text => markdown.parse(text, { async: false })
export const highlightFSharp = text => highlight(text, 'fsharp')
