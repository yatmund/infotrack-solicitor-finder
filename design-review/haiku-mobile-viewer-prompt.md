# Task: Build a mobile content viewer prototype using ONLY Haiku subagents

## Your role
You are the **orchestrator and architect**. You make every design decision, write the shared
contracts and tests, and integrate. All implementation, adversarial testing and review is done by
subagents launched with the Agent tool using `model: "haiku"`. Never launch a subagent on any
other model. You may write: the spec, shared types, fixtures, tests, prompts for agents, the
security policy, and integration glue (wiring only). You may NOT write module implementations
yourself — if an agent fails, reshape its task and relaunch.

## What we're building
A **mobile-web prototype** (simulating a phone chat app's content viewer) that renders four kinds of
content a chat assistant might send or receive:

1. **Interactive HTML** — runs in a locked-down sandbox
2. **Markdown** — rendered to safe DOM (no raw HTML passthrough)
3. **Photos the user attaches** — pre-processed before "upload"
4. **Images the assistant sends back** — displayed with a zoomable viewer

Architecture must be **native-ready**: pure logic (routing, parsing, image processing decisions)
lives in framework-free TypeScript modules that could be ported to Swift/Kotlin; the web UI is a
thin shell.

## Stack (fixed — do not let agents change it)
- TypeScript (strict), Vite, Vitest for unit tests, Playwright for e2e
- Chromium + Playwright are pre-installed: `require('playwright')` works and `chromium.launch()` needs no options. Do NOT run `playwright install`.
  If a Playwright version is pinned, launch with `executablePath: '/opt/pw-browsers/chromium'`.
- Markdown: `markdown-it` with `html: false`; syntax highlighting via `highlight.js`
- Mermaid: `mermaid`, loaded lazily **inside the HTML sandbox only**
- Image processing: browser Canvas / `createImageBitmap`; EXIF via `exifr`
- No other dependencies without your explicit approval. Agents may not add dependencies.
- Run e2e with `--trace off`.

## Repository layout (you create this in Wave 0)
```
src/
  types.ts                 # shared contracts — ONLY you edit this
  router/detect.ts         # content-type detection + routing
  markdown/render.ts       # markdown -> RenderNode[] / safe DOM
  image/upload.ts          # attach pipeline
  image/viewer.ts          # display pipeline + zoom viewer
  sandbox/policy.ts        # security policy constants — ONLY you edit this
  sandbox/host.ts          # iframe sandbox host + postMessage bridge
  sandbox/runtime.html     # page loaded inside the sandbox
  app/                     # thin UI shell (chat-like feed, 390x844 viewport)
fixtures/
  html/ md/ images/ hostile/
tests/
  unit/*.spec.ts
  e2e/*.spec.ts
docs/
  SPEC.md                  # your spec — agents read this
  REPORT.md                # final report
```

## Shared contracts (write these exactly in `src/types.ts`, extend only if needed)
```ts
export type ContentKind = "html" | "markdown" | "image" | "unknown";

export interface ContentItem {
  id: string;
  name: string;            // filename as given
  mime?: string;           // as claimed by sender — untrusted
  bytes: Uint8Array;
  direction: "incoming" | "outgoing";
}

export interface RouteResult { kind: ContentKind; reason: string; }

export type RenderNode =
  | { type: "heading"; level: 1|2|3|4|5|6; children: RenderNode[] }
  | { type: "paragraph"; children: RenderNode[] }
  | { type: "text"; value: string }
  | { type: "code"; lang?: string; value: string }
  | { type: "table"; header: RenderNode[][]; rows: RenderNode[][][] }
  | { type: "task"; checked: boolean; children: RenderNode[] }
  | { type: "list"; ordered: boolean; items: RenderNode[][] }
  | { type: "link"; href: string; children: RenderNode[] }
  | { type: "image"; src: string; alt: string }
  | { type: "sandbox"; lang: "mermaid"; src: string };

export interface PreparedUpload {
  blob: Blob; mime: "image/jpeg" | "image/png" | "image/webp";
  width: number; height: number;
  strippedMetadata: string[];   // e.g. ["GPS", "MakerNote"]
  thumbnail: Blob;
}

export type BridgeMessage =
  | { type: "resize"; height: number }
  | { type: "ready" }
  | { type: "error"; message: string }
  | { type: "openLink"; href: string };  // host decides whether to allow
```

## Security policy (YOU write `src/sandbox/policy.ts`; agents implement against it, never change it)
- iframe `sandbox="allow-scripts"` — **never** `allow-same-origin`, `allow-top-navigation`,
  `allow-popups`, `allow-forms`, `allow-modals`
- Content delivered via `srcdoc` (opaque origin), not a URL on the app's origin
- CSP injected into the sandboxed doc:
  `default-src 'none'; script-src 'unsafe-inline' blob:; style-src 'unsafe-inline'; img-src data: blob:; font-src data:; connect-src 'none'; frame-src 'none'; form-action 'none'; base-uri 'none'`
- Host accepts `postMessage` only from the iframe's `contentWindow`, validates shape against
  `BridgeMessage`, drops anything else. `resize` height clamped to [100, 4000].
- `openLink` only allowed for `https:` URLs, and must go through a host confirmation UI.
- Viewport meta and `env(safe-area-inset-*)` padding injected by host.

## Image rules
Upload (outgoing):
- Accept JPEG, PNG, GIF (first frame), WebP, HEIC (detect by magic bytes; if the browser can't decode HEIC,
  return a clear typed error, don't crash)
- Apply EXIF orientation, then strip ALL metadata (record what was stripped)
- Downscale so the long edge ≤ 1568 px; output JPEG q=0.85 unless source had alpha → PNG
- Thumbnail: long edge 256 px
- Reject decoded images over 50 MP before allocating a canvas

Display (incoming):
- Lazy-load, show blurred low-res placeholder, then full image
- Tap opens fullscreen viewer: pinch/wheel zoom 1×–5×, pan when zoomed, double-tap toggles 1×/2.5×,
  swipe down to close; respects `prefers-reduced-motion`
- Save/share buttons call stub functions (log only)

## Routing rules
- Detect by **magic bytes first**, then content sniffing, then extension, then claimed mime last
- A file named `x.md` that starts with `<!DOCTYPE html` is **html**
- A file named `photo.png` whose bytes are JPEG is **image** (and real mime recorded)
- `reason` explains the decision in one line

## Markdown rules
- GFM tables, task lists, fenced code with highlighting, autolinks
- Raw HTML in markdown is **escaped as text**, never rendered
- `javascript:` / `data:` links are neutralised (rendered as text)
- ```` ```mermaid ```` blocks → `{ type: "sandbox", lang: "mermaid" }`, rendered by the sandbox host
- Remote images in markdown: render as a placeholder card with the URL (no auto-fetch)

---

## Execution plan

### Wave 0 — you, no agents
1. Scaffold the repo and install deps.
2. Write `docs/SPEC.md` (condense this prompt into the rules an implementer needs).
3. Write `src/types.ts` and `src/sandbox/policy.ts`.
4. Build fixtures (generate binaries with scripts):
   - `fixtures/md/`: kitchen-sink.md (all features), giant-table.md (200×20), mermaid.md
   - `fixtures/html/`: carousel.html (swipe + buttons), counter.html, tall.html (3000 px)
   - `fixtures/images/`: rotated-exif.jpg (orientation 6), gps.jpg (has GPS), huge.png (8000×6000),
     alpha.png, anim.gif, mislabeled.png (actually JPEG)
   - `fixtures/hostile/`: fetch-exfil.html, cookie-read.html, top-nav.html, popup.html,
     parent-postmessage-spam.html, md-with-script.md, md-js-link.md, bomb.png (header claims 60000×60000)
5. Write ALL unit + e2e tests up front. Each module's tests must fail before the agent starts
   (run them and confirm).
6. Commit.

### Wave 1 — four Haiku agents in parallel (run_in_background: true)
One agent per module: router, markdown, image (upload + viewer), sandbox host + runtime.
Use the agent prompt template below. Wait for all four.

### Wave 2 — Haiku adversaries and reviewers in parallel
- **Sandbox attacker**: given only the built app + hostile fixtures + policy.ts, try to: make a network
  request, read cookies/localStorage of the host, navigate the top window, open a popup, spoof a
  BridgeMessage, get unbounded height. Report each attempt: blocked/succeeded + evidence.
  It must NOT edit src/.
- **Markdown attacker**: try XSS via markdown (raw HTML, links, image alt, code lang attribute).
- **Reviewers** (one per module, not the module's author): checklist = contract adherence, memory
  on huge inputs, accessibility (labels, focus, contrast), dark mode, no files touched outside scope.
  Report findings only, no edits.

Then: for each confirmed finding, launch a fresh Haiku fix agent with the finding + failing test you add.

### Wave 3 — integration
1. You wire modules into `src/app/` (a scrolling chat feed at 390×844 showing one of each content type,
   plus an "attach photo" button that runs the upload pipeline and shows the result card).
2. Launch a Haiku agent to run the full e2e suite under Playwright iPhone emulation and report only failures.
3. Fix loop via fresh Haiku agents until green.
4. Take screenshots at deviceScaleFactor 2 of: feed, markdown, sandboxed carousel mid-swipe,
   fullscreen image zoomed, upload result card → `docs/screenshots/`.

---

## Agent prompt template (use for every implementation agent)
```
You are implementing ONE module in an existing TypeScript repo. Read docs/SPEC.md and src/types.ts first.

File(s) you may edit: <exact paths>
Contract: <exported function signatures, verbatim>
Must pass: <test file(s)>  — run: <exact command>
Rules: <module-specific rules from SPEC, copied in full>

Do NOT:
- edit any other file (types.ts and policy.ts are read-only)
- add, remove or upgrade dependencies
- skip, weaken or delete tests
- leave TODOs or stubbed logic

Done = the listed tests pass and `npx tsc --noEmit` is clean.
Final report, nothing else:
1. Files changed
2. Last test run output (pass/fail counts)
3. Any rule you could not satisfy and why
```

## Orchestration rules
- Every agent prompt is self-contained: agents don't see this conversation.
- One module per agent. Never give an agent two modules.
- If an agent fails twice on the same task, don't retry the same prompt: split the task smaller or
  add a more specific test, then launch a new agent.
- After every agent returns, YOU run the tests and `git diff --stat` yourself — never trust the report alone.
  Revert any edits outside the agent's allowed files.
- Commit after each wave with a short message.
- Never weaken policy.ts or a test to get green.

## Final deliverable: `docs/REPORT.md`
- What was built, with the screenshots
- Test results (unit + e2e counts)
- Security results: table of each hostile fixture/attack → blocked? → evidence
- Agent ledger: every Haiku agent launched (purpose, outcome, retries)
- Known gaps and what porting to native iOS/Android would change
  (WKWebView / Android WebView settings that map to policy.ts, PHPicker / Photo Picker for uploads)

Start with Wave 0. Before launching Wave 1, show me SPEC.md's table of contents and the list of
failing tests, then continue without waiting for a reply.
