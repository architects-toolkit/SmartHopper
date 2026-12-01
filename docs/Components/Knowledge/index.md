# Forums & Documents Components (`E. Forums` & `F. Documents`)

Components in `src/SmartHopper.Components/Knowledge/` for searching, reading, opening, deconstructing, and summarizing Discourse forum threads (`E. Forums`) and converting local files or web pages to Markdown (`F. Documents`).

---

## Metadata

| Property | Value |
| --- | --- |
| **Source Code** | `src/SmartHopper.Components/Knowledge/` |
| **Since Version** | 0.1.0 |
| **Last Updated** | 2026-12-01 |
| **Documentation Maintainer** | SmartHopper Community |

---

## Why Read This?

These components bring forum threads and document content into Grasshopper in forms that can be inspected or wired into AI workflows. Read this page when choosing a forum or document component, checking component output contracts, or maintaining the Knowledge component category.

**You should read this if you:**

- Need to search or read Discourse, McNeel, or Ladybug forum content
- Need local file or web-page conversion to Markdown without a provider call
- Are implementing or reviewing a component under `src/SmartHopper.Components/Knowledge/`

---

## End-User Guide

### `E. Forums` panel (`SmartHopper → E. Forums`)

| Component | Display Name | Nickname | Purpose |
| --- | --- | --- | --- |
| `DiscourseSearchComponent` | Discourse Search | `DiscourseSearch` | Searches any Discourse forum (`Base URL`, `Query`) and outputs matching post JSON objects |
| `DiscoursePostGetComponent` | Discourse Post Get | `DiscoursePostGet` | Fetches a full Discourse post by `Base URL` and numeric `Id` |
| `DiscoursePostOpenComponent` | Discourse Post Open | `DiscoursePostOpen` | Opens a Discourse post JSON object in the default web browser |
| `DiscoursePostDeconstructComponent` | Deconstruct Discourse Post | `DeconstructDiscoursePost` | Splits post JSON into `Id`, `Username`, `Topic Id`, `Topic Title`, `Post URL`, `Date`, `Content`, `Reads`, and `Likes` |
| `AIDiscoursePostSummarizeComponent` | AI Discourse Post Summarize | `AIDiscoursePostSumm` | Generates an AI summary of one or more Discourse posts by `Post Id` |
| `AIDiscourseTopicSummarizeComponent` | AI Discourse Topic Summarize | `AIDiscourseTopicSumm` | Generates an AI summary of a Discourse topic by `Topic Id` |
| `McNeelForumSearchComponent` | McNeel Forum Search | `McNeelSearch` | Searches `discourse.mcneel.com` by `Query` |
| `McNeelForumPostGetComponent` | McNeel Forum Post Get | `McNeelPostGet` | Fetches a full post from `discourse.mcneel.com` by numeric `Id` |
| `McNeelForumPostOpenComponent` | McNeel Forum Post Open | `McNeelPostOpen` | Opens a McNeel forum post JSON object in the default web browser |
| `AIMcNeelForumPostSummarizeComponent` | AI McNeel Forum Post Summarize | `AIMcNeelPostSumm` | Generates an AI summary of one or more McNeel forum posts by `Post Id` |
| `AIMcNeelForumTopicSummarizeComponent` | AI McNeel Forum Topic Summarize | `AIMcNeelTopicSumm` | Generates an AI summary of a McNeel forum topic by `Topic Id` |
| `LadybugForumSearchComponent` | Ladybug Forum Search | `LadybugSearch` | Searches `discourse.ladybug.tools` by `Query` |
| `LadybugForumPostGetComponent` | Ladybug Forum Post Get | `LadybugPostGet` | Fetches a full post from `discourse.ladybug.tools` by numeric `Id` |
| `LadybugForumPostOpenComponent` | Ladybug Forum Post Open | `LadybugPostOpen` | Opens a Ladybug Tools forum post JSON object in the default web browser |
| `AILadybugForumPostSummarizeComponent` | AI Ladybug Forum Post Summarize | `AILadybugPostSumm` | Generates an AI summary of one or more Ladybug Tools forum posts by `Post Id` |
| `AILadybugForumTopicSummarizeComponent` | AI Ladybug Forum Topic Summarize | `AILadybugTopicSumm` | Generates an AI summary of a Ladybug Tools forum topic by `Topic Id` |

### `F. Documents` panel (`SmartHopper → F. Documents`)

| Component | Display Name | Nickname | Purpose |
| --- | --- | --- | --- |
| `File2MdComponent` | File To Markdown | `File2Md` | Converts local files (PDF, DOCX, XLSX, PPTX, HTML, CSV, JSON, XML, TXT, EML, EPUB, RTF…) locally (no AI required) to `Markdown`, `Rendered Pages`, `Images`, `Format` — each embedded asset is marked in the Markdown by a `[Image N]` placeholder matching its 1-based position in `Images`; optional `Pages`/`Region` inputs; shares `FileToMarkdownComponentBase` with File to AI |
| `Web2MdComponent` | Web To Markdown | `Web2Md` | Fetches a web page `URL` and converts it to `Markdown` locally (no AI required) |

---

## Developer Reference

### Base classes

Forum components use the appropriate synchronous or stateful component base for their network work. `File2MdComponent` derives from `FileToMarkdownComponentBase`, sharing the conversion pipeline, output ordering, and image-placeholder post-processing contract with `File2AIComponent` in the Input category.

### Extension points

Add category components under `src/SmartHopper.Components/Knowledge/` and keep document-conversion behavior in the shared converter/base layer rather than duplicating extraction logic in individual components.

---

## Architecture & Design

### Data flow

```text
Forum API or local/web document → Knowledge component → JSON/Markdown plus extracted media outputs → downstream Grasshopper or AI components
```

Document conversion is local-first: file and web Markdown components do not require an AI provider. AI enrichment is composed downstream by wiring extracted images or text into AI-capable components.

### Related documentation

- [File To Markdown usage](../../Usage/file-to-markdown.md)
- [Input Components](../Input/index.md)
- [ComponentBase](../ComponentBase/index.md)
